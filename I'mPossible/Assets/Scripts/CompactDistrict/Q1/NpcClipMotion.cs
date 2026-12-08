using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.CompactDistrict.Q1
{
    /// <summary>
    /// Opt-in clip playback for NPCs driven by NpcInteractionAnimation, ConvenienceOwnerAnimation or
    /// LaundryOwnerAnimation. With this component and a Humanoid Animator controller on the NPC, those scripts keep
    /// their routes, timing, turns, gaze and props, while the Animator's idle and walk clips pose the body and the
    /// scripts add only hand IK on top. Without it they pose every bone procedurally, as before. The procedural hand
    /// targets are fractions of body height tuned for Synty proportions; on shorter-armed rigs they fall out of reach.
    /// Controller contract: float "MoveBlend" (0 idle .. 1 walk) and float "MoveRate" (walk playback speed).
    /// </summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(50)]
    public sealed class NpcClipMotion : MonoBehaviour
    {
        [Header("Walk clip")]
        [Tooltip("Ground speed of the walk clip at MoveBlend 1 and MoveRate 1, in metres per second per unit of Animator.humanScale.")]
        [Min(0.1f)] public float walkClipSpeed = 1.29f;
        [Tooltip("The procedural walk speeds look slow-motion on a clip; each script's walk speed is multiplied by this.")]
        [Range(1f, 2.5f)] public float walkSpeedScale = 1.6f;
        [Range(0.3f, 1.6f)] public float minimumWalkSpeed = 0.7f;
        [Range(0.3f, 1.6f)] public float maximumWalkSpeed = 1.2f;
        [Range(0.05f, 1f)] public float accelerationSeconds = 0.35f;
        [Range(0.05f, 1f)] public float decelerationSeconds = 0.5f;
        [Tooltip("MoveBlend while turning in place at 180 degrees per second, so the feet step round instead of sliding.")]
        [Range(0f, 1f)] public float turnStepBlend = 0.7f;

        [Header("Turning in place")]
        [Tooltip("Seconds for a half turn on the spot. The scripts' own turn rates look slow and mechanical on a clip.")]
        [Range(0.25f, 1.5f)] public float halfTurnSeconds = 0.43f;
        [Tooltip("Shorter turns take proportionally less time, but never less than this.")]
        [Range(0.1f, 0.6f)] public float minimumTurnSeconds = 0.18f;

        [Header("Hand IK")]
        [Tooltip("Hand targets are kept within this fraction of the arm's reach, leaving a bend in the elbow.")]
        [Range(0.6f, 0.98f)] public float maximumReach = 0.92f;
        [Tooltip("Conversation gesture (laundry owner): the hand from its shoulder, in arm lengths along the actor's outward side, up and forward.")]
        public Vector3 talkHandFromShoulder = new Vector3(0.05f, -0.55f, 0.6f);

        private static readonly int MoveBlendId = Animator.StringToHash("MoveBlend");
        private static readonly int MoveRateId = Animator.StringToHash("MoveRate");
        private const float ParameterDamping = 0.08f;

        private Animator animator;
        private RuntimeAnimatorController readController;
        private bool hasMoveBlend, hasMoveRate;
        private bool controlling, savedEnabled, savedRootMotion;
        private AnimatorCullingMode savedCulling;
        private Vector3 lastPosition;
        private Quaternion lastRotation;
        private bool tracking;
        private float cruise, planLength, planSeconds, planAcceleration, planDeceleration;
        private Transform[] overlayBones = Array.Empty<Transform>();
        private Quaternion[] clipPose = Array.Empty<Quaternion>(), overlaidPose = Array.Empty<Quaternion>();
        private bool overlaid;
        private readonly Dictionary<Transform, Vector3> elbowHinges = new Dictionary<Transform, Vector3>();
        private readonly Finger[] indexFingers = new Finger[2], middleFingers = new Finger[2];
        private readonly Transform[] hands = new Transform[2];

        /// <summary>The NPC's clip motion, or null when the interaction script should pose it procedurally.</summary>
        public static NpcClipMotion For(Component actor, Animator rig)
        {
            NpcClipMotion motion = actor != null ? actor.GetComponent<NpcClipMotion>() : null;
            if (motion == null || !motion.enabled) return null;
            if (rig == null || rig.runtimeAnimatorController == null || rig.avatar == null || !rig.avatar.isValid || !rig.avatar.isHuman)
            {
                Debug.LogWarning("NpcClipMotion needs a Humanoid Animator with a controller on this NPC; using procedural animation.", motion);
                return null;
            }
            motion.animator = rig;
            return motion;
        }

        /// <summary>An interaction script takes the NPC: the Animator keeps posing the body and the script owns the root.</summary>
        public void BeginControl()
        {
            if (animator == null) return;
            if (!controlling)
            {
                savedEnabled = animator.enabled;
                savedRootMotion = animator.applyRootMotion;
                savedCulling = animator.cullingMode;
                controlling = true;
            }
            animator.enabled = true;
            animator.applyRootMotion = false;
            // Hand IK reads the posed bones, also while the NPC is off screen.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            tracking = overlaid = false;
            cruise = 0f;
        }

        public void EndControl()
        {
            if (!controlling) return;
            controlling = false;
            tracking = overlaid = false;
            if (animator == null) return;
            animator.enabled = savedEnabled;
            animator.applyRootMotion = savedRootMotion;
            animator.cullingMode = savedCulling;
        }

        /// <summary>Plans a walk of <paramref name="length"/> metres for a script that asked for
        /// <paramref name="requestedSpeed"/> and returns its duration: ease in, cruise, ease out.</summary>
        public float PlanWalk(float length, float requestedSpeed)
        {
            planLength = Mathf.Max(0f, length);
            planAcceleration = accelerationSeconds;
            planDeceleration = decelerationSeconds;
            if (planLength < 0.01f)
            {
                // Nothing to walk; keep the default pace for any later steps.
                cruise = 0f;
                planSeconds = 0.05f;
                return planSeconds;
            }
            cruise = Mathf.Clamp(requestedSpeed * walkSpeedScale, minimumWalkSpeed, Mathf.Max(minimumWalkSpeed, maximumWalkSpeed));
            float ramps = (planAcceleration + planDeceleration) * 0.5f;
            // A route too short to reach the cruise speed peaks lower instead.
            if (planLength < cruise * ramps) cruise = Mathf.Max(0.05f, planLength / ramps);
            planSeconds = Mathf.Max(0.05f, planLength / cruise + ramps);
            return planSeconds;
        }

        /// <summary>Distance covered <paramref name="elapsed"/> seconds into the planned walk.</summary>
        public float WalkDistance(float elapsed)
        {
            float t = Mathf.Clamp(elapsed, 0f, planSeconds);
            if (t < planAcceleration) return 0.5f * cruise * t * t / planAcceleration;
            float left = planSeconds - t;
            if (left < planDeceleration) return Mathf.Max(0f, planLength - 0.5f * cruise * left * left / planDeceleration);
            return Mathf.Min(planLength, 0.5f * cruise * planAcceleration + cruise * (t - planAcceleration));
        }

        /// <summary>Seconds for a turn on the spot of <paramref name="degrees"/>.</summary>
        public float TurnSeconds(float degrees) =>
            degrees < 1f ? 0.05f : Mathf.Max(minimumTurnSeconds, halfTurnSeconds * Mathf.Min(degrees, 180f) / 180f);

        /// <summary>Turn rate for facing someone, matching <see cref="TurnSeconds"/> for a half turn.</summary>
        public float TurnDegreesPerSecond => 180f / Mathf.Max(0.1f, halfTurnSeconds);

        /// <summary>Curls the index finger of one hand (<paramref name="left"/> or right) the way the clip curls the
        /// middle finger, by <paramref name="weight"/>. The idle clips leave the index finger straighter than the others,
        /// which looks like pointing once a hand holds something. Call after the Animator has posed the hand.</summary>
        public void AlignIndexToMiddle(bool left, float weight)
        {
            int side = left ? 0 : 1;
            Transform hand = hands[side];
            if (weight <= 0f || hand == null || !indexFingers[side].Valid || !middleFingers[side].Valid) return;
            weight = Mathf.Clamp01(weight);
            Quaternion handRotation = hand.rotation;
            Transform[] index = indexFingers[side].Bones, middle = middleFingers[side].Bones;
            var clip = new Quaternion[Finger.Joints];
            var aligned = new Quaternion[Finger.Joints];
            for (int i = 0; i < Finger.Joints; i++)
            {
                clip[i] = index[i].rotation;
                // The middle joint's turn from its bind pose, in hand space, applied to the index joint's bind pose
                // curls the index the same way and keeps its own twist.
                Quaternion turn = Quaternion.Inverse(handRotation) * middle[i].rotation * Quaternion.Inverse(middleFingers[side].BindInHand[i]);
                index[i].rotation = handRotation * turn * indexFingers[side].BindInHand[i];
                // The bind pose spreads the index away from the middle finger; point each segment along the middle's.
                if (i + 1 < Finger.Joints)
                {
                    Vector3 from = index[i + 1].position - index[i].position, to = middle[i + 1].position - middle[i].position;
                    if (from.sqrMagnitude > 1e-10f && to.sqrMagnitude > 1e-10f)
                        index[i].rotation = Quaternion.FromToRotation(from, to) * index[i].rotation;
                }
                aligned[i] = index[i].rotation;
            }
            if (weight >= 1f) return;
            for (int i = 0; i < Finger.Joints; i++) index[i].rotation = Quaternion.Slerp(clip[i], aligned[i], weight);
        }

        /// <summary>A hand target kept within reach of its shoulder.</summary>
        public Vector3 Reachable(Vector3 shoulder, Vector3 target, float reach) =>
            shoulder + Vector3.ClampMagnitude(target - shoulder, reach * maximumReach);

        /// <summary>The conversation hand position for an arm on <paramref name="side"/> (1 right, -1 left).</summary>
        public Vector3 TalkHand(Transform actor, Vector3 shoulder, float reach, float side) =>
            Reachable(shoulder, shoulder + actor.rotation * Vector3.Scale(talkHandFromShoulder, new Vector3(side, 1f, 1f)) * reach, reach);

        /// <summary>Bones the script rotates on top of the clip pose every frame.</summary>
        public void SetOverlayBones(params Transform[] bones)
        {
            overlayBones = bones ?? Array.Empty<Transform>();
            clipPose = new Quaternion[overlayBones.Length];
            overlaidPose = new Quaternion[overlayBones.Length];
            overlaid = false;
        }

        /// <summary>Call before rotating the overlay bones. When the Animator has not written them again since the last
        /// overlay (a paused or skipped frame), their clip pose is put back first, so overlays never pile up.</summary>
        public void BeginOverlay()
        {
            bool unwritten = overlaid;
            for (int i = 0; unwritten && i < overlayBones.Length; i++)
                if (overlayBones[i] != null && !Same(overlayBones[i].localRotation, overlaidPose[i])) unwritten = false;
            for (int i = 0; i < overlayBones.Length; i++)
            {
                if (overlayBones[i] == null) continue;
                if (unwritten) overlayBones[i].localRotation = clipPose[i];
                else clipPose[i] = overlayBones[i].localRotation;
            }
        }

        public void EndOverlay()
        {
            for (int i = 0; i < overlayBones.Length; i++)
                if (overlayBones[i] != null) overlaidPose[i] = overlayBones[i].localRotation;
            overlaid = true;
        }

        // Exact comparison: the tolerance of Quaternion == would hide a slow clip's frame-to-frame motion.
        private static bool Same(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        /// <summary>Puts the skeleton in its skinned bind pose, where the interaction scripts measure the rig, and returns
        /// the pose to put back. A clip-driven NPC may be mid-animation when it is configured.</summary>
        public SavedPose EnterBindPose()
        {
            var bind = new Dictionary<Transform, Matrix4x4>();
            foreach (SkinnedMeshRenderer skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = skin.sharedMesh;
                if (mesh == null) continue;
                Matrix4x4[] poses = mesh.bindposes;
                Transform[] joints = skin.bones;
                for (int i = 0; i < joints.Length && i < poses.Length; i++)
                    if (joints[i] != null && joints[i] != transform && joints[i].IsChildOf(transform) && !bind.ContainsKey(joints[i]))
                        bind.Add(joints[i], skin.transform.localToWorldMatrix * poses[i].inverse);
            }
            var ordered = new List<Transform>(bind.Keys);
            ordered.Sort((a, b) => Depth(a).CompareTo(Depth(b)));
            var saved = new SavedPose(ordered);
            foreach (Transform joint in ordered)
            {
                Matrix4x4 world = bind[joint];
                Vector3 forward = world.GetColumn(2), up = world.GetColumn(1);
                if (forward.sqrMagnitude < 1e-12f || up.sqrMagnitude < 1e-12f) continue;
                // Top joints (the hips) also take their bind position; the others follow their parents.
                if (joint.parent == null || !bind.ContainsKey(joint.parent)) joint.position = world.GetColumn(3);
                joint.rotation = Quaternion.LookRotation(forward, up);
            }
            CaptureFingers();
            MeasureElbowHinges();
            return saved;
        }

        /// <summary>The axis, in <paramref name="lowerArm"/>'s local frame, about which the Avatar flexes that elbow, or zero
        /// when it is unknown. Measured by <see cref="EnterBindPose"/>. The interaction scripts' arm IK bends about it so the
        /// elbows bend the way the clips bend them; the bind pose's own slight elbow bend can point another way.</summary>
        public Vector3 ElbowHinge(Transform lowerArm) =>
            lowerArm != null && elbowHinges.TryGetValue(lowerArm, out Vector3 axis) ? axis : Vector3.zero;

        // Flexes each forearm muscle from the bind pose and keeps the axis the forearm turned about, then puts the bones back.
        private void MeasureElbowHinges()
        {
            elbowHinges.Clear();
            Avatar avatar = animator != null ? animator.avatar : null;
            if (avatar == null || !avatar.isValid || !avatar.isHuman) return;
            var humanBones = new List<Transform>();
            for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
            {
                Transform bone = animator.GetBoneTransform((HumanBodyBones)i);
                if (bone != null) humanBones.Add(bone);
            }
            var before = new SavedPose(humanBones);
            Transform root = animator.transform;
            root.GetPositionAndRotation(out Vector3 rootPosition, out Quaternion rootRotation);
            using (var handler = new HumanPoseHandler(avatar, root))
            {
                var pose = new HumanPose();
                handler.GetHumanPose(ref pose);
                float[] muscles = pose.muscles;
                MeasureElbow(handler, pose, muscles, "Left Forearm Stretch", HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
                MeasureElbow(handler, pose, muscles, "Right Forearm Stretch", HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            }
            before.Restore();
            root.SetPositionAndRotation(rootPosition, rootRotation);
        }

        private void MeasureElbow(HumanPoseHandler handler, HumanPose pose, float[] muscles, string muscleName,
            HumanBodyBones lowerId, HumanBodyBones handId)
        {
            int muscle = Array.IndexOf(HumanTrait.MuscleName, muscleName);
            Transform lower = animator.GetBoneTransform(lowerId), hand = animator.GetBoneTransform(handId);
            if (muscle < 0 || lower == null || hand == null) return;
            pose.muscles = (float[])muscles.Clone();
            handler.SetHumanPose(ref pose);
            Vector3 straight = hand.position - lower.position;
            Quaternion frame = lower.rotation;
            // Lowering the stretch muscle flexes the elbow (by about 40 degrees for 0.5).
            pose.muscles[muscle] = muscles[muscle] - 0.5f;
            handler.SetHumanPose(ref pose);
            Vector3 hinge = Vector3.Cross(straight, hand.position - lower.position);
            if (hinge.sqrMagnitude > 1e-10f) elbowHinges[lower] = Quaternion.Inverse(frame) * hinge.normalized;
        }

        // In the bind pose: each hand's index and middle finger joints, relative to the hand.
        private void CaptureFingers()
        {
            if (animator == null || !animator.isHuman) return;
            hands[0] = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            hands[1] = animator.GetBoneTransform(HumanBodyBones.RightHand);
            indexFingers[0] = new Finger(animator, hands[0], HumanBodyBones.LeftIndexProximal);
            indexFingers[1] = new Finger(animator, hands[1], HumanBodyBones.RightIndexProximal);
            middleFingers[0] = new Finger(animator, hands[0], HumanBodyBones.LeftMiddleProximal);
            middleFingers[1] = new Finger(animator, hands[1], HumanBodyBones.RightMiddleProximal);
        }

        private struct Finger
        {
            public const int Joints = 3;
            public readonly Transform[] Bones;
            public readonly Quaternion[] BindInHand;
            public bool Valid => Bones != null;

            // HumanBodyBones lists each finger's proximal, intermediate and distal joints in a row.
            public Finger(Animator animator, Transform hand, HumanBodyBones proximal)
            {
                Bones = null;
                BindInHand = null;
                if (hand == null) return;
                var bones = new Transform[Joints];
                var bind = new Quaternion[Joints];
                for (int i = 0; i < Joints; i++)
                {
                    bones[i] = animator.GetBoneTransform(proximal + i);
                    if (bones[i] == null) return;
                    bind[i] = Quaternion.Inverse(hand.rotation) * bones[i].rotation;
                }
                Bones = bones;
                BindInHand = bind;
            }
        }

        private static int Depth(Transform joint)
        {
            int depth = 0;
            for (Transform current = joint; current != null; current = current.parent) depth++;
            return depth;
        }

        private void OnEnable() => tracking = overlaid = false;

        // Runs after the interaction scripts have moved the root this frame (they use the default order)
        // and before CharacterGrounding (order 100) lifts the hips.
        private void LateUpdate()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null || !animator.isInitialized)
            {
                tracking = false;
                return;
            }
            ReadParameters();
            Vector3 position = transform.position;
            Quaternion rotation = transform.rotation;
            float delta = Time.deltaTime;
            float speed = 0f, turn = 0f;
            if (tracking && delta > 0f)
            {
                Vector3 moved = Vector3.ProjectOnPlane(position - lastPosition, Vector3.up);
                float angle = Quaternion.Angle(rotation, lastRotation);
                // A placement jump is not a step.
                if (moved.sqrMagnitude < 0.25f && angle < 45f)
                {
                    speed = moved.magnitude / delta;
                    turn = angle / delta;
                }
            }
            lastPosition = position;
            lastRotation = rotation;
            tracking = true;
            if (delta <= 0f) return;
            float pace = cruise > 0.01f ? cruise : maximumWalkSpeed;
            float walk = Mathf.Clamp01(speed / pace);
            float blend = Mathf.Max(walk, Mathf.Clamp01(turn / 180f) * turnStepBlend);
            float natural = walkClipSpeed * Mathf.Max(0.01f, animator.humanScale);
            // Match the stride to the ground speed while walking; the idle plays at its own speed.
            float rate = Mathf.Lerp(1f, Mathf.Clamp(pace / natural, 0.5f, 1.3f), walk);
            if (hasMoveBlend) animator.SetFloat(MoveBlendId, blend, ParameterDamping, delta);
            if (hasMoveRate) animator.SetFloat(MoveRateId, rate, ParameterDamping, delta);
        }

        private void ReadParameters()
        {
            if (readController == animator.runtimeAnimatorController) return;
            readController = animator.runtimeAnimatorController;
            hasMoveBlend = hasMoveRate = false;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.type != AnimatorControllerParameterType.Float) continue;
                if (parameter.nameHash == MoveBlendId) hasMoveBlend = true;
                else if (parameter.nameHash == MoveRateId) hasMoveRate = true;
            }
            if (!hasMoveBlend)
                Debug.LogWarning("NpcClipMotion: the Animator controller has no float MoveBlend, so this NPC cannot walk its clip.", this);
        }

        /// <summary>A chain's local rotations as the Animator posed them, so an IK overlay can be faded in from the clip.</summary>
        public readonly struct ChainPose
        {
            private readonly Transform upper, lower, end;
            private readonly Quaternion upperRotation, lowerRotation, endRotation;

            public ChainPose(Transform upper, Transform lower, Transform end)
            {
                this.upper = upper; this.lower = lower; this.end = end;
                upperRotation = upper.localRotation;
                lowerRotation = lower.localRotation;
                endRotation = end.localRotation;
            }

            /// <summary>Keeps <paramref name="weight"/> of the pose solved since the capture and the rest of the clip pose.</summary>
            public void Blend(float weight)
            {
                if (upper == null || lower == null || end == null || weight >= 1f) return;
                weight = Mathf.Clamp01(weight);
                upper.localRotation = Quaternion.Slerp(upperRotation, upper.localRotation, weight);
                lower.localRotation = Quaternion.Slerp(lowerRotation, lower.localRotation, weight);
                end.localRotation = Quaternion.Slerp(endRotation, end.localRotation, weight);
            }
        }

        /// <summary>A skeleton pose to put back after measuring the rig.</summary>
        public sealed class SavedPose
        {
            private readonly Transform[] joints;
            private readonly Vector3[] positions;
            private readonly Quaternion[] rotations;

            internal SavedPose(List<Transform> bones)
            {
                joints = bones.ToArray();
                positions = new Vector3[joints.Length];
                rotations = new Quaternion[joints.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    positions[i] = joints[i].localPosition;
                    rotations[i] = joints[i].localRotation;
                }
            }

            public void Restore()
            {
                for (int i = 0; i < joints.Length; i++)
                    if (joints[i] != null) joints[i].SetLocalPositionAndRotation(positions[i], rotations[i]);
            }
        }
    }
}
