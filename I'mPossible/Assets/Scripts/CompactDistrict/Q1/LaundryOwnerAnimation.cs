using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.CompactDistrict.Q1
{
    /// <summary>Owns only the explicitly bound laundry actor's runtime pose.</summary>
    [DisallowMultipleComponent]
    public sealed class LaundryOwnerAnimation : MonoBehaviour
    {
        [Serializable]
        public sealed class Settings
        {
            [Min(0.05f)] public float enterSeconds = 0.6f;
            [Min(0.05f)] public float returnSeconds = 0.7f;
            [Range(15f, 360f)] public float turnDegreesPerSecond = 150f;
            [Range(0f, 20f)] public float relaxedKneeDegrees = 12f;
            [Range(0f, 3f)] public float bodySwayDegrees = 1.2f;
            [Range(0f, 3f)] public float headSwayDegrees = 0.7f;
            [Range(0f, 5f)] public float handSwayDegrees = 1.5f;
            [Range(2f, 10f)] public float swayPeriodSeconds = 4.8f;

            // New field names deliberately replace saved crossed-arm / two-hand hip targets.
            [Header("Left hand on hip: targets relative to pelvis, in fractions of body height")]
            public Vector3 idleLeftHipHand = new Vector3(-0.105f, 0.085f, 0.025f);
            public Vector3 talkingLeftHipHand = new Vector3(-0.105f, 0.085f, 0.025f);
            [Header("Idle: relaxed right hand target relative to pelvis, in fractions of body height")]
            public Vector3 idleRightRestHand = new Vector3(0.145f, -0.05f, 0.035f);
            [Header("Conversation: right hand target relative to chest, in fractions of body height")]
            public Vector3 talkingRightHand = new Vector3(0.13f, -0.12f, 0.30f);
            [Header("Wrist adjustment in the hand's local axes")]
            public Vector3 leftWristEuler;
            public Vector3 rightWristEuler;
        }

        public enum PoseState { Idle, Entering, Talking, Returning }
        public PoseState State { get; private set; }
        public bool IsReady => configured && controlling && isActiveAndEnabled;

        private Behaviour owner;
        private Transform standingPoint, player;
        private Animator animator;
        // Set when the NPC has an NpcClipMotion and an Animator controller: the Animator's idle clip (left hand on the
        // hip) then poses the body and this script keeps the standing point, turns and the conversation gesture.
        private NpcClipMotion clipMotion;
        private NpcBoneBindings boneBindings = new NpcBoneBindings();
        private Settings settings;
        private Transform hips, spine, chest, head, leftShoulder, rightShoulder;
        private Limb leftArm, rightArm, leftLeg, rightLeg;
        private readonly List<BonePose> originalBones = new List<BonePose>();
        private Vector3 hipsLocalPosition, lastHipsLocalPosition, originalPosition;
        private Quaternion originalRotation;
        private bool configured, controlling, animatorWasEnabled;
        private float bodyHeight, clock, talkWeight, fromWeight, targetWeight, blendElapsed;
        private float yaw, returnStartYaw;

        public bool Configure(Behaviour requestOwner, Transform anchor, Transform lookTarget, Settings options,
            NpcBoneBindings rigBindings = null)
        {
            Release();
            configured = false;
            originalBones.Clear();
            owner = requestOwner;
            standingPoint = anchor;
            player = lookTarget;
            settings = options ?? new Settings();
            boneBindings = rigBindings ?? new NpcBoneBindings();
            if (owner == null || standingPoint == null || player == null)
                return Reject("assign an owner, Laundry Standing Point and player");
            if (standingPoint.IsChildOf(transform))
                return Reject("Laundry Standing Point must be outside the NPC hierarchy");

            Animator[] animators = GetComponentsInChildren<Animator>(true);
            if (animators.Length > 1)
                return Reject("multiple Animators found under the laundry actor");
            animator = animators.Length == 1 ? animators[0] : null;
            clipMotion = NpcClipMotion.For(this, animator);
            if (clipMotion == null && animator != null && animator.runtimeAnimatorController != null)
                return Reject("the NPC already has an Animator controller; keep its authored animation, or add NpcClipMotion to play it under this script");
            if (GetComponentInChildren<Animation>(true) != null)
                return Reject("the NPC already has a legacy Animation component");
            // The rig is measured in its bind pose; a clip-driven NPC may be mid-animation here.
            NpcClipMotion.SavedPose clipPose = clipMotion != null ? clipMotion.EnterBindPose() : null;

            hips = Bone(HumanBodyBones.Hips, "pelvis");
            spine = Bone(HumanBodyBones.Spine, "spine_01");
            chest = Bone(HumanBodyBones.UpperChest, "spine_03") ?? Bone(HumanBodyBones.Chest, "spine_02");
            head = Bone(HumanBodyBones.Head, "head");
            leftShoulder = Bone(HumanBodyBones.LeftShoulder, "clavicle_l");
            rightShoulder = Bone(HumanBodyBones.RightShoulder, "clavicle_r");
            leftArm = CreateLimb(HumanBodyBones.LeftUpperArm, "upperarm_l", HumanBodyBones.LeftLowerArm,
                "lowerarm_l", HumanBodyBones.LeftHand, "hand_l", Vector3.down);
            rightArm = CreateLimb(HumanBodyBones.RightUpperArm, "upperarm_r", HumanBodyBones.RightLowerArm,
                "lowerarm_r", HumanBodyBones.RightHand, "hand_r", Vector3.down);
            leftLeg = CreateLimb(HumanBodyBones.LeftUpperLeg, "thigh_l", HumanBodyBones.LeftLowerLeg,
                "calf_l", HumanBodyBones.LeftFoot, "foot_l", Vector3.forward);
            rightLeg = CreateLimb(HumanBodyBones.RightUpperLeg, "thigh_r", HumanBodyBones.RightLowerLeg,
                "calf_r", HumanBodyBones.RightFoot, "foot_r", Vector3.forward);

            var missing = new List<string>();
            if (hips == null) missing.Add("pelvis/Hips");
            if (spine == null) missing.Add("spine_01/Spine");
            if (chest == null) missing.Add("spine_03/Chest");
            if (head == null) missing.Add("head/Head");
            if (leftShoulder == null) missing.Add("clavicle_l/LeftShoulder");
            if (rightShoulder == null) missing.Add("clavicle_r/RightShoulder");
            if (leftArm == null) missing.Add("upperarm_l -> lowerarm_l -> hand_l");
            if (rightArm == null) missing.Add("upperarm_r -> lowerarm_r -> hand_r");
            if (leftLeg == null) missing.Add("thigh_l -> calf_l -> foot_l");
            if (rightLeg == null) missing.Add("thigh_r -> calf_r -> foot_r");
            if (missing.Count != 0) return Reject("missing or invalid bones: " + string.Join(", ", missing) +
                ". Configure a Humanoid Avatar or assign Laundry Bones on the Q1 controller");

            bodyHeight = Vector3.Dot(head.position - (leftLeg.End.position + rightLeg.End.position) * 0.5f, transform.up);
            if (bodyHeight < 0.1f || !UniformScale(transform))
                return Reject("the rig needs a positive upright height and uniform world scale");
            Transform[] driven = { hips, spine, chest, head, leftShoulder, rightShoulder,
                leftArm.Upper, leftArm.Lower, leftArm.End, rightArm.Upper, rightArm.Lower, rightArm.End,
                leftLeg.Upper, leftLeg.Lower, leftLeg.End, rightLeg.Upper, rightLeg.Lower, rightLeg.End };
            if (new HashSet<Transform>(driven).Count != driven.Length)
                return Reject("multiple body parts resolve to the same bone; check Laundry Bones");
            foreach (Transform bone in driven)
            {
                if (!UniformScale(bone)) return Reject("nonuniform bone scale: " + bone.name);
                originalBones.Add(new BonePose(bone));
            }
            hipsLocalPosition = hips.localPosition;
            originalPosition = transform.position;
            originalRotation = transform.rotation;
            leftArm.CaptureHandFrame(transform, Bone(HumanBodyBones.LeftIndexDistal, "index_03_l"));
            rightArm.CaptureHandFrame(transform, Bone(HumanBodyBones.RightIndexDistal, "index_03_r"));
            leftLeg.CaptureFootFrame(transform, Bone(HumanBodyBones.LeftToes, "toes_l"));
            rightLeg.CaptureFootFrame(transform, Bone(HumanBodyBones.RightToes, "toes_r"));
            if (clipMotion != null)
            {
                // Bend the talking arm about the Avatar's elbow axis, as the clips do, not about the bind pose's slight bend.
                rightArm.SetHinge(clipMotion.ElbowHinge(rightArm.Lower));
                clipPose.Restore();
                clipMotion.SetOverlayBones(rightShoulder, rightArm.Upper, rightArm.Lower, rightArm.End);
            }
            configured = true;
            return ResetIdle();
        }

        public bool ResetIdle()
        {
            if (!configured || owner == null || !owner.isActiveAndEnabled || !isActiveAndEnabled) return false;
            if (standingPoint == null || player == null || !RigAlive()) { Release(); return false; }
            if (!controlling)
            {
                if (clipMotion == null && animator != null && animator.runtimeAnimatorController != null)
                {
                    Reject("Animator controller changed; laundry pose control was released");
                    return false;
                }
                animatorWasEnabled = animator != null && animator.enabled;
                if (clipMotion != null) clipMotion.BeginControl();
                else if (animator != null) animator.enabled = false;
                controlling = true;
            }
            State = PoseState.Idle;
            clock = talkWeight = fromWeight = targetWeight = blendElapsed = yaw = returnStartYaw = 0f;
            ApplyPose();
            return true;
        }

        public void BeginConversation()
        {
            if (!IsReady || State == PoseState.Entering || State == PoseState.Talking) return;
            StartBlend(PoseState.Entering, 1f);
        }

        public void EndConversation()
        {
            if (!IsReady || State == PoseState.Idle || State == PoseState.Returning) return;
            returnStartYaw = yaw;
            StartBlend(PoseState.Returning, 0f);
        }

        private void StartBlend(PoseState next, float weight)
        {
            State = next;
            fromWeight = talkWeight;
            targetWeight = weight;
            blendElapsed = 0f;
        }

        private void LateUpdate()
        {
            if (CompactDistrictDemoController.PausedFor(this))
            {
                // The Animator still writes the clip pose while paused; keep the conversation gesture on top of it.
                if (clipMotion != null && controlling && standingPoint != null && RigAlive()) ApplyPose();
                return;
            }
            if (!controlling) return;
            if (owner == null || !owner.isActiveAndEnabled || standingPoint == null || player == null || !RigAlive())
            {
                Release();
                return;
            }
            // Procedural mode needs the Animator off and without a controller; clip mode needs it on with one.
            if (animator != null && (clipMotion == null ? animator.runtimeAnimatorController != null || animator.enabled
                : animator.runtimeAnimatorController == null || !animator.enabled))
            {
                Release();
                Reject(clipMotion == null ? "another Animator writer became active; laundry pose control was released"
                    : "the Animator was disabled or lost its controller; laundry pose control was released");
                return;
            }
            // In clip mode the Animator (and CharacterGrounding on the pelvis) rewrite the bones every frame.
            if (clipMotion == null)
            {
                foreach (BonePose pose in originalBones)
                {
                    if (Quaternion.Angle(pose.Bone.localRotation, pose.LastRotation) > 0.1f ||
                        (hips.localPosition - lastHipsLocalPosition).sqrMagnitude > 0.000001f)
                    {
                        Release();
                        Reject("another script changed the driven pose: " + pose.Bone.name);
                        return;
                    }
                }
            }
            float delta = Time.deltaTime;
            clock += delta;
            if (State == PoseState.Entering || State == PoseState.Returning)
            {
                blendElapsed += delta;
                float seconds = State == PoseState.Entering ? settings.enterSeconds : settings.returnSeconds;
                float progress = Mathf.Clamp01(blendElapsed / Mathf.Max(0.05f, seconds));
                float smooth = Mathf.SmoothStep(0f, 1f, progress);
                talkWeight = Mathf.Lerp(fromWeight, targetWeight, smooth);
                if (State == PoseState.Returning) yaw = Mathf.Lerp(returnStartYaw, 0f, smooth);
                if (progress >= 1f) State = targetWeight > 0f ? PoseState.Talking : PoseState.Idle;
            }
            if (State == PoseState.Entering || State == PoseState.Talking)
            {
                Vector3 direction = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
                Vector3 restForward = Vector3.ProjectOnPlane(standingPoint.forward, Vector3.up);
                if (direction.sqrMagnitude > 0.01f && restForward.sqrMagnitude > 0.001f)
                {
                    float desired = Vector3.SignedAngle(restForward, direction, Vector3.up);
                    // Clip mode turns at a natural pace; the procedural rate looks slow and mechanical on a clip.
                    float rate = clipMotion != null ? clipMotion.TurnDegreesPerSecond : Mathf.Clamp(settings.turnDegreesPerSecond, 15f, 360f);
                    yaw = Mathf.MoveTowardsAngle(yaw, desired, rate * delta);
                    yaw = Mathf.DeltaAngle(0f, yaw);
                }
            }
            ApplyPose();
        }

        private void ApplyPose()
        {
            if (clipMotion != null)
            {
                ApplyClipPose();
                return;
            }
            RestoreBones();
            transform.SetPositionAndRotation(standingPoint.position,
                Quaternion.AngleAxis(yaw, Vector3.up) * standingPoint.rotation);

            // Lower only the pelvis; foot targets are fixed in the actor's standing frame.
            float bend = Mathf.Clamp(settings.relaxedKneeDegrees, 0f, 20f) * Mathf.Deg2Rad;
            if (bend > 0f)
            {
                float drop = Mathf.Min(leftLeg.DropForBend(bend), rightLeg.DropForBend(bend));
                hips.position -= transform.up * drop;
                leftLeg.SolveFoot(transform);
                rightLeg.SolveFoot(transform);
            }

            float phase = clock * (Mathf.PI * 2f) / Mathf.Clamp(settings.swayPeriodSeconds, 2f, 10f);
            float breath = Mathf.Sin(phase);
            float sway = (Mathf.Sin(phase * 0.83f + 0.7f) + 0.35f * Mathf.Sin(phase * 1.37f)) / 1.35f;
            float bodyAmount = Mathf.Clamp(settings.bodySwayDegrees, 0f, 3f) * talkWeight;
            OffsetInActorAxes(spine, new Vector3(breath * bodyAmount * 0.25f, 0f, sway * bodyAmount));
            OffsetInActorAxes(chest, new Vector3(breath * bodyAmount * 0.2f, -sway * bodyAmount * 0.4f, 0f));
            float headAmount = Mathf.Clamp(settings.headSwayDegrees, 0f, 3f) * talkWeight;
            OffsetInActorAxes(head, new Vector3(Mathf.Sin(phase * 1.19f + 1.2f) * headAmount,
                Mathf.Sin(phase * 0.71f) * headAmount, 0f));
            OffsetInActorAxes(rightShoulder, new Vector3(0f, -2f * talkWeight, 0f));

            NpcBreathing.Apply(transform, spine, chest, head, clock, NpcBreathing.PhaseFromSeed(GetInstanceID()), weight: 1f - talkWeight);
            Vector3 leftTarget = HipPoint(Vector3.Lerp(settings.idleLeftHipHand, settings.talkingLeftHipHand, talkWeight));
            Vector3 rightTarget = Vector3.Lerp(HipPoint(settings.idleRightRestHand), ChestPoint(settings.talkingRightHand), talkWeight);
            float handAmount = Mathf.Clamp(settings.handSwayDegrees, 0f, 5f) * talkWeight;
            rightTarget += transform.rotation * (new Vector3(Mathf.Sin(phase * 1.13f) * 0.002f,
                Mathf.Sin(phase * 1.41f + 0.3f) * 0.004f, Mathf.Sin(phase * 0.93f) * 0.003f) * (handAmount * bodyHeight));

            Quaternion idleLeftWrist = leftArm.HandRotation(transform, new Vector3(0.65f, -0.65f, 0.35f), Vector3.right);
            Quaternion idleRightWrist = rightArm.HandRotation(transform, Vector3.down, Vector3.left);
            Quaternion talkingRightWrist = rightArm.HandRotation(transform, new Vector3(0f, 0.15f, 1f), Vector3.up);
            Vector3 leftElbow = HipPoint(new Vector3(-0.26f, 0.19f, -0.025f));
            Vector3 rightElbow = Vector3.Lerp(HipPoint(new Vector3(0.16f, 0.16f, -0.07f)),
                ChestPoint(new Vector3(0.22f, -0.27f, 0.14f)), talkWeight);
            leftArm.Solve(leftTarget, leftElbow, -transform.right);
            rightArm.Solve(rightTarget, rightElbow, transform.right);
            leftArm.PoseHand(idleLeftWrist * Quaternion.Euler(settings.leftWristEuler));
            rightArm.PoseHand(Quaternion.Slerp(idleRightWrist, talkingRightWrist, talkWeight) *
                Quaternion.Euler(settings.rightWristEuler + new Vector3(breath * handAmount, 0f, sway * handAmount * 0.5f)));
            foreach (BonePose pose in originalBones) pose.LastRotation = pose.Bone.localRotation;
            lastHipsLocalPosition = hips.localPosition;
        }

        // Clip mode: the Animator's idle (left hand on the hip) and its steps while turning pose the body. This script
        // places and turns the root and adds the right-hand conversation gesture on top, within the arm's reach.
        private void ApplyClipPose()
        {
            transform.SetPositionAndRotation(standingPoint.position,
                Quaternion.AngleAxis(yaw, Vector3.up) * standingPoint.rotation);
            clipMotion.BeginOverlay();
            if (talkWeight > 0f)
            {
                float phase = clock * (Mathf.PI * 2f) / Mathf.Clamp(settings.swayPeriodSeconds, 2f, 10f);
                float breath = Mathf.Sin(phase);
                float sway = (Mathf.Sin(phase * 0.83f + 0.7f) + 0.35f * Mathf.Sin(phase * 1.37f)) / 1.35f;
                float handAmount = Mathf.Clamp(settings.handSwayDegrees, 0f, 5f) * talkWeight;
                OffsetInActorAxes(rightShoulder, new Vector3(0f, -2f * talkWeight, 0f));
                var clipArm = new NpcClipMotion.ChainPose(rightArm.Upper, rightArm.Lower, rightArm.End);
                Vector3 target = clipMotion.TalkHand(transform, rightArm.Upper.position, rightArm.Reach, 1f) +
                    transform.rotation * (new Vector3(Mathf.Sin(phase * 1.13f) * 0.002f,
                        Mathf.Sin(phase * 1.41f + 0.3f) * 0.004f, Mathf.Sin(phase * 0.93f) * 0.003f) * (handAmount * bodyHeight));
                rightArm.ResetToRest();
                rightArm.Solve(target, ChestPoint(new Vector3(0.22f, -0.27f, 0.14f)), transform.right);
                rightArm.PoseHand(rightArm.HandRotation(transform, new Vector3(0f, 0.15f, 1f), Vector3.up) *
                    Quaternion.Euler(settings.rightWristEuler + new Vector3(breath * handAmount, 0f, sway * handAmount * 0.5f)));
                clipArm.Blend(talkWeight);
            }
            clipMotion.EndOverlay();
        }

        private Vector3 ChestPoint(Vector3 offset) => chest.position + transform.rotation * (offset * bodyHeight);
        private Vector3 HipPoint(Vector3 offset) => hips.position + transform.rotation * (offset * bodyHeight);

        private void OffsetInActorAxes(Transform bone, Vector3 euler)
        {
            bone.rotation = transform.rotation * Quaternion.Euler(euler) * Quaternion.Inverse(transform.rotation) * bone.rotation;
        }

        public void Release()
        {
            if (!controlling) return;
            controlling = false;
            State = PoseState.Idle;
            talkWeight = targetWeight = fromWeight = 0f;
            // A clip-driven NPC goes straight back to its Animator pose.
            if (clipMotion == null) RestoreBones();
            transform.SetPositionAndRotation(originalPosition, originalRotation);
            clipMotion?.EndControl();
            if (animator != null) animator.enabled = animatorWasEnabled;
        }

        private void RestoreBones()
        {
            foreach (BonePose pose in originalBones)
                if (pose.Bone != null) pose.Bone.localRotation = pose.Rotation;
            if (hips != null) hips.localPosition = hipsLocalPosition;
        }

        private bool RigAlive()
        {
            foreach (BonePose pose in originalBones)
                if (pose.Bone == null) return false;
            return true;
        }

        private void OnEnable()
        {
            if (configured) ResetIdle();
        }
        private void OnDisable() => Release();
        private void OnDestroy() => Release();

        private bool Reject(string reason)
        {
            Debug.LogWarning("Laundry owner animation unavailable: " + reason + ". Existing dialogue remains available.", this);
            return false;
        }

        private Transform Bone(HumanBodyBones humanoid, string fallback)
        {
            return boneBindings.Resolve(transform, humanoid, fallback, animator);
        }

        private Limb CreateLimb(HumanBodyBones upperId, string upperName, HumanBodyBones lowerId,
            string lowerName, HumanBodyBones endId, string endName, Vector3 restBendDirection)
        {
            Transform upper = Bone(upperId, upperName), lower = Bone(lowerId, lowerName), end = Bone(endId, endName);
            if (upper == null || lower == null || end == null || !lower.IsChildOf(upper) || !end.IsChildOf(lower) ||
                Vector3.Distance(upper.position, lower.position) < 0.001f || Vector3.Distance(lower.position, end.position) < 0.001f)
                return null;
            return new Limb(upper, lower, end, transform.TransformDirection(restBendDirection));
        }

        private static bool UniformScale(Transform target)
        {
            Vector3 scale = target.lossyScale;
            float largest = Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            return scale.x > 0f && scale.y > 0f && scale.z > 0f && largest > 0.0001f &&
                Mathf.Abs(scale.x - scale.y) < largest * 0.01f && Mathf.Abs(scale.x - scale.z) < largest * 0.01f;
        }

        private sealed class BonePose
        {
            public readonly Transform Bone;
            public readonly Quaternion Rotation;
            public Quaternion LastRotation;
            public BonePose(Transform bone) { Bone = bone; Rotation = bone.localRotation; }
        }

        private sealed class Limb
        {
            public readonly Transform Upper, Lower, End;
            public float Reach => upperLength + lowerLength;
            private readonly float upperLength, lowerLength;
            private Vector3 lowerHingeAxis;
            private readonly Quaternion upperRest, lowerRest, endRest;
            private Vector3 footPosition, footForward;
            private Quaternion footRotation, handBasisInverse;

            public Limb(Transform upper, Transform lower, Transform end, Vector3 restBendDirection)
            {
                Upper = upper; Lower = lower; End = end;
                upperRest = upper.localRotation;
                lowerRest = lower.localRotation;
                endRest = end.localRotation;
                upperLength = Vector3.Distance(upper.position, lower.position);
                lowerLength = Vector3.Distance(lower.position, end.position);
                Vector3 upperDirection = (lower.position - upper.position).normalized;
                Vector3 lowerDirection = (end.position - lower.position).normalized;
                Vector3 hinge = Vector3.Cross(upperDirection, lowerDirection);
                if (hinge.sqrMagnitude < 0.000001f) hinge = Vector3.Cross(upperDirection, restBendDirection);
                lowerHingeAxis = lower.InverseTransformDirection(hinge.normalized);
            }

            /// <summary>Bends this limb about <paramref name="lowerAxis"/>, an axis in the lower bone's local frame,
            /// instead of the hinge captured from its rest pose. A zero axis keeps the captured hinge.</summary>
            public void SetHinge(Vector3 lowerAxis)
            {
                if (lowerAxis.sqrMagnitude > 0.000001f) lowerHingeAxis = lowerAxis.normalized;
            }

            /// <summary>Puts the limb back in the pose it was created in, so a solve does not depend on the previous pose.</summary>
            public void ResetToRest()
            {
                Upper.localRotation = upperRest;
                Lower.localRotation = lowerRest;
                End.localRotation = endRest;
            }

            public void CaptureFootFrame(Transform actor, Transform toes)
            {
                footPosition = actor.InverseTransformPoint(End.position);
                footRotation = Quaternion.Inverse(actor.rotation) * End.rotation;
                Vector3 toeDirection = toes != null ? toes.position - End.position : actor.forward;
                toeDirection = Vector3.ProjectOnPlane(toeDirection, actor.up);
                footForward = toeDirection.sqrMagnitude > 0.000001f
                    ? actor.InverseTransformDirection(toeDirection.normalized) : Vector3.forward;
            }

            public void CaptureHandFrame(Transform actor, Transform finger)
            {
                Vector3 fingerWorld = finger != null ? finger.position - End.position : End.position - Lower.position;
                Vector3 palmWorld = Vector3.ProjectOnPlane(-actor.up, fingerWorld);
                if (palmWorld.sqrMagnitude < 0.001f) palmWorld = Vector3.ProjectOnPlane(actor.forward, fingerWorld);
                Vector3 localFinger = End.InverseTransformDirection(fingerWorld.normalized);
                Vector3 localPalm = End.InverseTransformDirection(palmWorld.normalized);
                handBasisInverse = Quaternion.Inverse(Quaternion.LookRotation(localFinger, localPalm));
            }

            public Quaternion HandRotation(Transform actor, Vector3 fingers, Vector3 palm)
                => actor.rotation * Quaternion.LookRotation(fingers, palm) * handBasisInverse;

            public void PoseHand(Quaternion desired)
            {
                // Share palm rotation with forearm pronation instead of twisting only the wrist.
                Vector3 forearm = (End.position - Lower.position).normalized;
                Quaternion handBasis = Quaternion.Inverse(handBasisInverse);
                Vector3 currentPalm = Vector3.ProjectOnPlane(End.rotation * (handBasis * Vector3.up), forearm);
                Vector3 desiredPalm = Vector3.ProjectOnPlane(desired * (handBasis * Vector3.up), forearm);
                if (currentPalm.sqrMagnitude > 0.000001f && desiredPalm.sqrMagnitude > 0.000001f)
                {
                    float roll = Mathf.Clamp(Vector3.SignedAngle(currentPalm, desiredPalm, forearm), -90f, 90f);
                    Lower.rotation = Quaternion.AngleAxis(roll, forearm) * Lower.rotation;
                }
                End.rotation = Quaternion.RotateTowards(End.rotation, desired, 45f);
            }

            public float DropForBend(float radians)
            {
                float reach = Mathf.Sqrt(upperLength * upperLength + lowerLength * lowerLength +
                    2f * upperLength * lowerLength * Mathf.Cos(radians));
                // Account for an authored bend instead of straightening it by accident.
                float currentReach = Vector3.Distance(Upper.position, End.position);
                return Mathf.Max(0f, currentReach - reach);
            }

            public void SolveFoot(Transform actor)
            {
                Vector3 target = actor.TransformPoint(footPosition);
                Vector3 forward = actor.TransformDirection(footForward);
                Solve(target, Upper.position + forward * (upperLength + lowerLength), forward);
                End.rotation = actor.rotation * footRotation;
            }

            public void Solve(Vector3 target, Vector3 hint, Vector3 fallback)
            {
                Vector3 start = Upper.position;
                Vector3 delta = target - start;
                if (delta.sqrMagnitude < 0.000001f) return;
                Vector3 direction = delta.normalized;
                float epsilon = (upperLength + lowerLength) * 0.0001f;
                float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(upperLength - lowerLength) + epsilon,
                    upperLength + lowerLength - epsilon);
                Vector3 bend = Vector3.ProjectOnPlane(hint - start, direction);
                if (bend.sqrMagnitude < 0.000001f) bend = Vector3.ProjectOnPlane(fallback, direction);
                if (bend.sqrMagnitude < 0.000001f) bend = Vector3.Cross(direction, Vector3.right);
                if (bend.sqrMagnitude < 0.000001f) bend = Vector3.Cross(direction, Vector3.up);
                // Flex the elbow/knee about its captured anatomical hinge first. Independent
                // direction matching on both bones leaves the skin's bend plane unconstrained.
                float desiredBend = Mathf.Acos(Mathf.Clamp((distance * distance - upperLength * upperLength -
                    lowerLength * lowerLength) / (2f * upperLength * lowerLength), -1f, 1f)) * Mathf.Rad2Deg;
                float currentBend = Vector3.Angle(Lower.position - start, End.position - Lower.position);
                Vector3 hinge = Lower.TransformDirection(lowerHingeAxis);
                Lower.rotation = Quaternion.AngleAxis(desiredBend - currentBend, hinge) * Lower.rotation;
                Upper.rotation = Quaternion.FromToRotation(End.position - start, direction) * Upper.rotation;

                // Swivel the whole limb as one unit; the lower bone keeps its hinge-relative pose.
                Vector3 currentPole = Vector3.ProjectOnPlane(Lower.position - start, direction);
                if (currentPole.sqrMagnitude > 0.000001f)
                {
                    float swivel = Vector3.SignedAngle(currentPole, bend, direction);
                    Upper.rotation = Quaternion.AngleAxis(swivel, direction) * Upper.rotation;
                }
            }
        }
    }
}
