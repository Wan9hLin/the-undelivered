using System;
using System.Collections.Generic;
using ImPossible.CompactDistrict.Q1;
using UnityEngine;

namespace ImPossible.CompactDistrict.Ambient
{
    /// <summary>Owns one background rig. Optional managed motion is applied by this same pose writer.</summary>
    [DisallowMultipleComponent]
    public sealed class AmbientNpcIdle : MonoBehaviour
    {
        [Header("Explicit actor bindings (keep this component on the placement container)")]
        public Transform modelRoot;
        public Transform skeletonRoot;
        public NpcBoneBindings bones = new NpcBoneBindings();

        [Header("Relaxed standing pose")]
        [Range(2f, 30f)] public float armOutDegrees = 10f;
        [Range(0f, 35f)] public float elbowBendDegrees = 14f;
        public Vector3 leftWristEuler;
        public Vector3 rightWristEuler;

        [Header("Gentle breathing idle (degrees; zero keeps the relaxed standing pose)")]
        [Range(0f, 0.6f)] public float breathingDegrees = NpcBreathing.DefaultAmplitude;
        [Range(3f, 10f)] public float periodSeconds = NpcBreathing.DefaultPeriod;
        public int seed = 1;
        [Range(0f, 1f)] public float phaseOffset;

        public bool IsReady => controlling;
        public string LastError { get; private set; }

        private static readonly Dictionary<Transform, AmbientNpcIdle> Owners =
            new Dictionary<Transform, AmbientNpcIdle>();
        private static readonly HumanBodyBones[] Required =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot
        };
        private static readonly HumanBodyBones[] Optional =
        {
            HumanBodyBones.Chest, HumanBodyBones.UpperChest,
            HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder
        };

        private readonly Dictionary<HumanBodyBones, Transform> rig = new Dictionary<HumanBodyBones, Transform>();
        private readonly List<Pose> poses = new List<Pose>();
        private Transform boundModel, boundSkeleton;
        private Animator animator;
        private bool animatorEnabled, rootMotion, controlling;
        private double clock;
        private float phase;
        private AmbientNpcAgent motionOwner;
        private float walkingBlend;
        private Vector3 leftFootTarget, rightFootTarget;
        private Quaternion leftFootRotation, rightFootRotation;
        private float bodyHeight;

        public bool TryAcquireMotion(AmbientNpcAgent owner)
        {
            if (!controlling || owner == null || owner.gameObject != gameObject ||
                (motionOwner != null && motionOwner != owner)) return false;
            motionOwner = owner;
            return true;
        }

        public bool TryGetFeet(out Vector3 left, out Vector3 right)
        {
            left = right = default;
            if (!controlling) return false;
            left = rig[HumanBodyBones.LeftFoot].position;
            right = rig[HumanBodyBones.RightFoot].position;
            return true;
        }

        public void SetManagedMotion(AmbientNpcAgent owner, float walk,
            Vector3 left, Vector3 right)
        {
            if (motionOwner != owner || owner == null) return;
            walkingBlend = Mathf.Clamp01(walk);
            leftFootTarget = left;
            rightFootTarget = right;
        }

        public void ReleaseMotion(AmbientNpcAgent owner)
        {
            if (motionOwner != owner) return;
            motionOwner = null;
            walkingBlend = 0f;
            if (controlling) ApplyPose();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            Release();
            LastError = null;
            if (!TryBind(out string issue)) { Reject(issue); return; }
            boundModel = modelRoot;
            boundSkeleton = skeletonRoot;
            Owners[boundSkeleton] = this;
            controlling = true;
            if (animator != null)
            {
                animatorEnabled = animator.enabled;
                rootMotion = animator.applyRootMotion;
                animator.enabled = false;
                animator.applyRootMotion = false;
            }

            Capture(HumanBodyBones.Spine);
            Capture(HumanBodyBones.Chest);
            Capture(HumanBodyBones.UpperChest);
            Capture(HumanBodyBones.Head);
            Capture(HumanBodyBones.LeftShoulder);
            Capture(HumanBodyBones.RightShoulder);
            Capture(HumanBodyBones.LeftUpperArm);
            Capture(HumanBodyBones.LeftLowerArm);
            Capture(HumanBodyBones.LeftHand);
            Capture(HumanBodyBones.RightUpperArm);
            Capture(HumanBodyBones.RightLowerArm);
            Capture(HumanBodyBones.RightHand);
            Capture(HumanBodyBones.Hips);
            Capture(HumanBodyBones.LeftUpperLeg);
            Capture(HumanBodyBones.LeftLowerLeg);
            Capture(HumanBodyBones.LeftFoot);
            Capture(HumanBodyBones.RightUpperLeg);
            Capture(HumanBodyBones.RightLowerLeg);
            Capture(HumanBodyBones.RightFoot);
            try
            {
                RelaxArm(true);
                RelaxArm(false);
                foreach (Pose pose in poses) pose.Relaxed = pose.Bone.localRotation;
                leftFootRotation = Quaternion.Inverse(boundModel.rotation) * rig[HumanBodyBones.LeftFoot].rotation;
                rightFootRotation = Quaternion.Inverse(boundModel.rotation) * rig[HumanBodyBones.RightFoot].rotation;
                bodyHeight = Vector3.Distance(rig[HumanBodyBones.Head].position,
                    (rig[HumanBodyBones.LeftFoot].position + rig[HumanBodyBones.RightFoot].position) * 0.5f);
                clock = 0d;
                // An instance-local hash avoids changing UnityEngine.Random's global state.
                phase = NpcBreathing.PhaseFromSeed(seed) + Mathf.Clamp01(phaseOffset) * Mathf.PI * 2f;
                ApplyPose();
            }
            catch (Exception exception)
            {
                Reject("could not establish the relaxed pose: " + exception.Message);
            }
        }

        private bool TryBind(out string issue)
        {
            rig.Clear();
            poses.Clear();
            animator = null;
            issue = null;
            if (modelRoot == null || skeletonRoot == null)
                return Fail("assign Model Root and Skeleton Root", out issue);
            if (modelRoot == transform || !modelRoot.IsChildOf(transform) ||
                skeletonRoot == modelRoot || !skeletonRoot.IsChildOf(modelRoot))
                return Fail("use a placement container, its model child and that model's skeleton root", out issue);
            if (!UniformScale(transform) || !UniformScale(modelRoot) || !UniformScale(skeletonRoot))
                return Fail("placement, model and skeleton need positive uniform world scale", out issue);
            foreach (var pair in Owners)
                if (pair.Value != null && pair.Value != this && pair.Value.controlling && pair.Key != null &&
                    (pair.Key == skeletonRoot || pair.Key.IsChildOf(skeletonRoot) || skeletonRoot.IsChildOf(pair.Key)))
                    return Fail("another AmbientNpcIdle already owns this skeleton", out issue);

            Animator[] animators = modelRoot.GetComponentsInChildren<Animator>(true);
            if (animators.Length > 1) return Fail("multiple Animators under Model Root", out issue);
            animator = animators.Length == 1 ? animators[0] : null;
            if (animator != null && animator.runtimeAnimatorController != null)
                return Fail("an Animator Controller already owns this model; keep its authored animation", out issue);
            if (modelRoot.GetComponentInChildren<Animation>(true) != null)
                return Fail("a legacy Animation component already owns this model", out issue);
            foreach (MonoBehaviour behaviour in GetComponentsInChildren<MonoBehaviour>(true))
                if (IsTaskMotion(behaviour)) return Fail("task motion already owns this actor: " + behaviour.GetType().Name, out issue);
            for (Transform parent = transform; parent != null; parent = parent.parent)
            {
                if (parent != modelRoot && parent.GetComponent<Animator>() != null)
                    return Fail("an ancestor Animator may also control this rig", out issue);
                if (parent.GetComponent<Animation>() != null)
                    return Fail("an ancestor Animation may also control this rig", out issue);
                foreach (MonoBehaviour behaviour in parent.GetComponents<MonoBehaviour>())
                    if (IsTaskMotion(behaviour)) return Fail("ancestor task motion: " + behaviour.GetType().Name, out issue);
            }

            if (bones == null) bones = new NpcBoneBindings();
            var unique = new HashSet<Transform>();
            foreach (HumanBodyBones id in Required)
            {
                Transform bone = bones.Resolve(modelRoot, id, null, animator);
                if (bone == null || bone == skeletonRoot || !bone.IsChildOf(skeletonRoot))
                    return Fail("missing, ambiguous or out-of-root bone: " + id, out issue);
                if (!unique.Add(bone)) return Fail("multiple body parts map to " + bone.name, out issue);
                if (!UniformScale(bone)) return Fail("nonuniform or negative bone scale: " + bone.name, out issue);
                rig.Add(id, bone);
            }
            foreach (HumanBodyBones id in Optional)
            {
                Transform bone = bones.Resolve(modelRoot, id, null, animator);
                if (bone == null) continue;
                if (!bone.IsChildOf(skeletonRoot) || !unique.Add(bone) || !UniformScale(bone))
                    return Fail("invalid or duplicate optional bone: " + id, out issue);
                rig.Add(id, bone);
            }
            if (!Chain(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand) ||
                !Chain(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) ||
                !Chain(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot) ||
                !Chain(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot))
                return Fail("invalid arm or leg chain (ancestry or zero bone length)", out issue);
            Transform hips = rig[HumanBodyBones.Hips], spine = rig[HumanBodyBones.Spine], head = rig[HumanBodyBones.Head];
            if (!spine.IsChildOf(hips) || !head.IsChildOf(spine) ||
                !rig[HumanBodyBones.LeftUpperArm].IsChildOf(spine) || !rig[HumanBodyBones.RightUpperArm].IsChildOf(spine) ||
                !rig[HumanBodyBones.LeftUpperLeg].IsChildOf(hips) || !rig[HumanBodyBones.RightUpperLeg].IsChildOf(hips))
                return Fail("body hierarchy is not a compatible upright biped", out issue);
            float height = Vector3.Dot(head.position -
                (rig[HumanBodyBones.LeftFoot].position + rig[HumanBodyBones.RightFoot].position) * 0.5f, modelRoot.up);
            if (height < 0.1f || Vector3.Dot(modelRoot.up, Vector3.up) < 0.98f)
                return Fail("model must have an upright body and a positive body height", out issue);
            return true;
        }

        private static bool IsTaskMotion(MonoBehaviour behaviour)
        {
            if (behaviour == null) return false;
            Type type = behaviour.GetType();
            return type.Namespace == "ImPossible.CompactDistrict.Q1" &&
                (type.Name == "NpcInteractionAnimation" || type.Name == "LaundryOwnerAnimation" ||
                 type.Name == "ConvenienceOwnerAnimation");
        }

        private bool Chain(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end) =>
            rig[lower].IsChildOf(rig[upper]) && rig[end].IsChildOf(rig[lower]) &&
            (rig[lower].position - rig[upper].position).sqrMagnitude > 0.000001f &&
            (rig[end].position - rig[lower].position).sqrMagnitude > 0.000001f;

        private void Capture(HumanBodyBones id)
        {
            if (rig.TryGetValue(id, out Transform bone)) poses.Add(new Pose(bone));
        }

        private void RelaxArm(bool left)
        {
            Transform upper = rig[left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm];
            Transform lower = rig[left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm];
            Transform hand = rig[left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand];
            float side = left ? -1f : 1f;
            float spread = Mathf.Clamp(armOutDegrees, 2f, 30f) * Mathf.Deg2Rad;
            float bend = Mathf.Clamp(elbowBendDegrees, 0f, 35f) * Mathf.Deg2Rad;
            Vector3 down = new Vector3(side * Mathf.Sin(spread), -Mathf.Cos(spread), 0f);
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position,
                modelRoot.TransformDirection(down)) * upper.rotation;
            Vector3 forearm = new Vector3(down.x * 0.65f, down.y * Mathf.Cos(bend), Mathf.Sin(bend));
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position,
                modelRoot.TransformDirection(forearm)) * lower.rotation;
            hand.localRotation *= Quaternion.Euler(left ? leftWristEuler : rightWristEuler);
        }

        private void LateUpdate()
        {
            if (!controlling) return;
            if (modelRoot != boundModel || skeletonRoot != boundSkeleton || boundModel == null || boundSkeleton == null)
            { Reject("model or skeleton changed; disable, rebind and enable this component"); return; }
            foreach (var pair in rig)
                if (pair.Value == null || !pair.Value.IsChildOf(boundSkeleton))
                { Reject("a bound bone was removed or moved out of Skeleton Root: " + pair.Key); return; }
            if (animator != null && (animator.enabled || animator.runtimeAnimatorController != null))
            { Reject("another animation controller took over the rig"); return; }
            if (Time.deltaTime <= 0f || CompactDistrictDemoController.PausedFor(this)) return;
            clock += Time.deltaTime;
            ApplyPose();
        }

        private void ApplyPose()
        {
            foreach (Pose pose in poses)
            {
                pose.Bone.localRotation = pose.Relaxed;
                pose.Bone.localPosition = pose.OriginalPosition;
            }
            rig.TryGetValue(HumanBodyBones.UpperChest, out Transform chest);
            if (chest == null) rig.TryGetValue(HumanBodyBones.Chest, out chest);
            NpcBreathing.Apply(boundModel, rig[HumanBodyBones.Spine], chest, rig[HumanBodyBones.Head],
                clock, phase, breathingDegrees, periodSeconds);
            if (motionOwner == null) return;
            if (walkingBlend > 0f)
            {
                // A small pelvis drop provides knee reach; the placement container owns all translation.
                rig[HumanBodyBones.Hips].position -= Vector3.up * (bodyHeight * 0.035f * walkingBlend);
                SolveLeg(true, leftFootTarget, leftFootRotation);
                SolveLeg(false, rightFootTarget, rightFootRotation);
                float reach = Vector3.Dot(leftFootTarget - rightFootTarget, boundModel.forward);
                float arm = Mathf.Clamp(reach / Mathf.Max(0.1f, bodyHeight) * 25f, -12f, 12f) * walkingBlend;
                Offset(HumanBodyBones.LeftUpperArm, new Vector3(arm, 0f, 0f));
                Offset(HumanBodyBones.RightUpperArm, new Vector3(-arm, 0f, 0f));
            }
        }

        private void SolveLeg(bool left, Vector3 target, Quaternion footRotation)
        {
            Transform upper = rig[left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg];
            Transform lower = rig[left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg];
            Transform foot = rig[left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot];
            target = Vector3.Lerp(foot.position, target, walkingBlend);
            float a = Vector3.Distance(upper.position, lower.position);
            float b = Vector3.Distance(lower.position, foot.position);
            Vector3 delta = target - upper.position;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
            Vector3 direction = delta.sqrMagnitude > 0.000001f ? delta.normalized : -boundModel.up;
            Vector3 kneeDirection = Vector3.ProjectOnPlane(boundModel.forward, direction).normalized;
            if (kneeDirection.sqrMagnitude < 0.1f) kneeDirection = boundModel.right;
            float along = (a * a + distance * distance - b * b) / (2f * distance);
            Vector3 knee = upper.position + direction * along + kneeDirection * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, knee - upper.position) * upper.rotation;
            Vector3 reachable = upper.position + direction * distance;
            lower.rotation = Quaternion.FromToRotation(foot.position - lower.position, reachable - lower.position) * lower.rotation;
            foot.rotation = boundModel.rotation * footRotation;
        }

        private void Offset(HumanBodyBones id, Vector3 euler)
        {
            if (!rig.TryGetValue(id, out Transform bone)) return;
            Quaternion frame = boundModel.rotation;
            bone.rotation = frame * Quaternion.Euler(euler) * Quaternion.Inverse(frame) * bone.rotation;
        }

        private void Release()
        {
            if (controlling)
            {
                foreach (Pose pose in poses)
                    if (pose.Bone != null)
                    {
                        pose.Bone.localRotation = pose.Original;
                        pose.Bone.localPosition = pose.OriginalPosition;
                    }
                if (animator != null)
                {
                    animator.applyRootMotion = rootMotion;
                    animator.enabled = animatorEnabled;
                }
                if (!ReferenceEquals(boundSkeleton, null) && Owners.TryGetValue(boundSkeleton, out AmbientNpcIdle owner) && owner == this)
                    Owners.Remove(boundSkeleton);
            }
            controlling = false;
            motionOwner = null;
            walkingBlend = 0f;
            poses.Clear();
            rig.Clear();
            boundModel = boundSkeleton = null;
            animator = null;
        }

        private void Reject(string reason)
        {
            Release();
            LastError = reason;
            Debug.LogWarning("Ambient NPC '" + name + "' is not controlling its pose: " + reason, this);
        }

        private static bool Fail(string reason, out string issue) { issue = reason; return false; }
        private static bool UniformScale(Transform target)
        {
            Vector3 s = target.lossyScale;
            float max = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            return s.x > 0f && s.y > 0f && s.z > 0f && max > 0.0001f &&
                Mathf.Abs(s.x - s.y) < max * 0.01f && Mathf.Abs(s.x - s.z) < max * 0.01f;
        }

        private void OnDisable() => Release();
        private void OnDestroy() => Release();

        private sealed class Pose
        {
            public readonly Transform Bone;
            public readonly Quaternion Original;
            public readonly Vector3 OriginalPosition;
            public Quaternion Relaxed;
            public Pose(Transform bone) { Bone = bone; Original = Relaxed = bone.localRotation; OriginalPosition = bone.localPosition; }
        }
    }
}
