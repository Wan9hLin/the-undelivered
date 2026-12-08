using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.CompactDistrict.Q1
{
    /// <summary>Controls NPC doorway or stationary interactions, reversible letter reception and held-prop poses.</summary>
    [DisallowMultipleComponent]
    public sealed class NpcInteractionAnimation : MonoBehaviour
    {
        [Serializable]
        public sealed class Settings
        {
            [Header("Entrance route (metres)")]
            [Range(0.2f, 2f)] public float insideDistance = 0.65f;
            [Range(-0.5f, 0.5f)] public float doorwaySideOffset;
            [Tooltip("Q1 faces the visitor after walking. Disable to preserve an authored standing rotation exactly.")]
            public bool facePlayerAfterEntrance = true;
            [Header("Short walk")]
            [Range(0.2f, 1.2f)] public float walkSpeed = 0.48f;
            [Range(0.1f, 0.35f)] public float stepAdvance = 0.17f;
            [Range(0.01f, 0.12f)] public float footLift = 0.035f;
            [Range(0.2f, 1f)] public float settleSeconds = 0.55f;
            [Range(15f, 360f)] public float turnDegreesPerSecond = 150f;
            [Range(0f, 15f)] public float standingKneeDegrees = 8f;
            [Header("Relaxed hands: offsets from pelvis, as fractions of body height")]
            public Vector3 leftRestHand = new Vector3(-0.145f, -0.05f, 0.025f);
            public Vector3 rightRestHand = new Vector3(0.145f, -0.05f, 0.025f);
            public Vector3 leftWristEuler;
            public Vector3 rightWristEuler;
            [Range(0f, 0.05f)] public float walkingHandSwing = 0.018f;
            [Header("Conversation movement")]
            [Range(0f, 2f)] public float bodySwayDegrees = 0.7f;
            [Range(0f, 2f)] public float headSwayDegrees = 0.4f;
            [Range(2f, 10f)] public float swayPeriodSeconds = 5.2f;
            [Header("Receiving: hand targets relative to pelvis, as fractions of height")]
            public Vector3 receiveRightHand = new Vector3(0.13f, 0.13f, 0.30f);
            public Vector3 heldRightHand = new Vector3(0.12f, 0.23f, 0.21f);
            public Vector3 finalRightHand = new Vector3(0.12f, 0.27f, 0.16f);
            [Min(0.1f)] public float reachSeconds = 0.9f;
            [Min(0.05f)] public float receiveHoldSeconds = 0.2f;
            [Min(0.1f)] public float retractSeconds = 0.75f;
            [Min(0.1f)] public float supportSeconds = 0.55f;
            [Min(0.1f)] public float finalHoldSeconds = 0.8f;
            [Header("Letter contact, in metres in the paper frame")]
            public Vector3 letterRightContactOffset = new Vector3(0f, 0.025f, 0.012f);
            public Vector3 letterLeftContactOffset = new Vector3(0f, 0.02f, -0.012f);
            [Tooltip("Small gap between the hand surface and the back of the envelope, in metres.")]
            [Range(0f, 0.02f)] public float letterPalmGap = 0.004f;
            [Tooltip("Fine rotation offset from the paper frame facing the NPC's face.")]
            public Vector3 letterEuler;
            [Range(0f, 10f)] public float bodyLeanDegrees = 3f;
            [Range(0f, 30f)] public float envelopeLookDegrees = 18f;
        }

        public enum PoseState { Ready, Exiting, Settling, Facing, Talking, Reaching, ReceiveHold,
            Retracting, Supporting, Holding, Recognizing, Finalizing, FinalHold,
            ReturnTurning, Returning, ReturnSettling, Returned, Interrupted, Unavailable }
        public PoseState State { get; private set; }
        public bool IsEntering => controlling && (State == PoseState.Exiting || State == PoseState.Settling || State == PoseState.Facing);
        public bool IsControlling => controlling && isActiveAndEnabled;
        public bool IsReturning => State == PoseState.ReturnTurning || State == PoseState.Returning || State == PoseState.ReturnSettling;
        public bool HasReturnedInside => IsControlling && State == PoseState.Returned;
        public bool HasFinishedWalk => IsControlling && State == PoseState.Returned;
        public bool IsApproaching => IsControlling && stationaryApproach;
        public float ApproachProgress => !stationaryApproach || routeLength < .05f ? 1f : Mathf.Clamp01(distance / routeLength);
        public float ApproachTimeoutSeconds => ReturnTimeoutSeconds + 180f / Mathf.Clamp(settings.turnDegreesPerSecond, 15f, 360f) + 3f;
        public float ReturnTimeoutSeconds => duration + 180f / Mathf.Clamp(settings.turnDegreesPerSecond, 15f, 360f) +
            Mathf.Clamp(settings.settleSeconds, 0.2f, 1f) + 3f;
        public bool HasReceivedLetter => IsControlling && LetterAttached && supportWeight >= 1f &&
            State != PoseState.Reaching && State != PoseState.ReceiveHold && State != PoseState.Retracting &&
            !IsReturning && State != PoseState.Returned;
        public bool IsFinalStable => HasReceivedLetter && State == PoseState.FinalHold && (!badgeRequested || HasTakenBadge);
        public bool HasTakenBadge => IsControlling && badgeRequested && badgeAttached && badgePresentationStable &&
            badgeClock >= BadgePresentationSeconds &&
            heldBadge != null && heldBadge.activeInHierarchy && heldBadge.transform.parent == leftArm.End;
        private bool LetterAttached => letterAttached && letter != null && letter.activeInHierarchy &&
            rightArm.End != null && letter.transform.parent == rightArm.End;
        public float RootGroundClearance => configured
            ? Mathf.Max(leftLeg.FootClearance - leftLeg.FootOffset.y, rightLeg.FootClearance - rightLeg.FootOffset.y) : 0f;

        private Behaviour owner;
        private Transform player, hips, spine, chest, head;
        private Animator animator;
        private NpcBoneBindings boneBindings = new NpcBoneBindings();
        private RuntimeAnimatorController ownedController;
        private Settings settings;
        private Limb leftArm, rightArm, leftLeg, rightLeg;
        private readonly List<BonePose> bones = new List<BonePose>();
        private readonly List<Collider> enclosingBuildingVolumes = new List<Collider>();
        private Vector3 hipsLocalPosition, lastHipsLocalPosition, originalPosition, lastRootPosition, rigScale;
        private Quaternion originalRotation, lastRootRotation, outsideRotation;
        private bool configured, controlling, animatorWasEnabled;
        private float bodyHeight, clock, elapsed, firstLength, routeLength, advance, duration, distance;
        private int stepIndex, stepCount;
        private Vector3 inside, doorway, outside;
        private Vector3 walkStart, walkThrough, walkEnd;
        private Quaternion walkEndRotation;
        private bool returnWithLetter;
        private float returnReach, returnSupport;
        private Vector3 returnLeftHandOffset;
        private FootPose returnLeftStart, returnRightStart, returnLeftGround, returnRightGround;
        private Quaternion returnTurnStart, returnTurnTarget;
        private float returnTurnSeconds;
        private FootPose leftFoot, rightFoot, swingFrom, swingTo;
        private bool leftSwing;
        private Transform leftShoulder, rightShoulder, theatreTarget, letterOriginalParent;
        private GameObject letter, smile;
        private Vector3 letterOriginalPosition, letterOriginalScale;
        private Quaternion letterOriginalRotation;
        private Vector3 letterLocalCenter, letterWorldSize;
        private Quaternion letterModelRotation;
        private bool letterShown, letterAttached, letterOriginalActive, smileOriginalActive, missingTheatreWarned;
        private float reachWeight, retractWeight, supportWeight, finalWeight, headPitch, headYaw, headRoll;
        private float nodClock = -1f, cueClock;
        private string gaze = "player";
        private GameObject heldBadge;
        private Transform badgeOriginalParent;
        private Vector3 badgeOriginalPosition, badgeOriginalScale;
        private Quaternion badgeOriginalRotation;
        private bool badgeOriginalActive, badgeRequested, badgeAttached;
        private bool badgePresentationStable;
        private float badgeClock;
        private const float BadgeReachSeconds = .55f;
        private const float BadgeRevealHoldSeconds = .15f;
        private const float BadgeTurnSeconds = .45f;
        private const float BadgeOfferSeconds = .75f;
        private const float BadgePresentationSeconds = BadgeReachSeconds + BadgeRevealHoldSeconds + BadgeTurnSeconds + BadgeOfferSeconds;
        private readonly List<Vector3> badgeBoundsCorners = new List<Vector3>();
        private Vector3 badgeLocalCenter, badgeStartPalm, badgeOfferDirection;
        private Vector3 badgePalmOffset;
        private Vector3 letterPalmOffset;
        private Quaternion badgeModelRotation, badgeStartWrist;
        private bool stationaryDeparture, authoredStationaryRoute, stationaryApproach;
        private bool holdAfterTurn;
        // Clip mode turns at a natural pace; the procedural rate looks slow and mechanical on a clip.
        private float TurnRate => clipMotion != null ? clipMotion.TurnDegreesPerSecond : Mathf.Clamp(settings.turnDegreesPerSecond, 15f, 360f);
        private float stationaryDepartureClock;
        private float stationaryApproachSpeed = .95f, stationaryApproachStep = .28f;
        // Set when the NPC has an NpcClipMotion and an Animator controller: the Animator's idle and walk clips then pose
        // the body and this script keeps the route, turns, gaze and props, adding only hand IK on top.
        private NpcClipMotion clipMotion;

        public bool Configure(Behaviour requestOwner, Transform lookTarget, GameObject letterProp,
            GameObject smileProp, Transform theatreLookTarget, Settings options, NpcBoneBindings rigBindings = null)
        {
            Release();
            configured = false;
            bones.Clear();
            owner = requestOwner;
            player = lookTarget;
            letter = letterProp;
            smile = smileProp;
            theatreTarget = theatreLookTarget;
            settings = options ?? new Settings();
            boneBindings = rigBindings ?? new NpcBoneBindings();
            if (owner == null || player == null || letter == null) return Reject("assign the interaction owner, player and letter prop");
            if (!Finite(settings.leftRestHand) || !Finite(settings.rightRestHand) ||
                !Finite(settings.leftWristEuler) || !Finite(settings.rightWristEuler) ||
                !Finite(settings.receiveRightHand) || !Finite(settings.heldRightHand) || !Finite(settings.finalRightHand) ||
                !Finite(settings.letterRightContactOffset) || !Finite(settings.letterLeftContactOffset) || !Finite(settings.letterEuler) ||
                !Finite(settings.letterPalmGap) ||
                !PositiveFinite(settings.reachSeconds) || !PositiveFinite(settings.receiveHoldSeconds) ||
                !PositiveFinite(settings.retractSeconds) || !PositiveFinite(settings.supportSeconds) ||
                !PositiveFinite(settings.finalHoldSeconds) || !PositiveFinite(settings.walkSpeed) ||
                !PositiveFinite(settings.stepAdvance) || !PositiveFinite(settings.settleSeconds) ||
                !PositiveFinite(settings.turnDegreesPerSecond) || !PositiveFinite(settings.swayPeriodSeconds) ||
                !Finite(settings.insideDistance) || !Finite(settings.doorwaySideOffset) || !Finite(settings.footLift) ||
                !Finite(settings.standingKneeDegrees) || !Finite(settings.walkingHandSwing) ||
                !Finite(settings.bodySwayDegrees) || !Finite(settings.headSwayDegrees) ||
                !Finite(settings.bodyLeanDegrees) || !Finite(settings.envelopeLookDegrees))
                return Reject("pose targets, route parameters and action durations must be finite and valid");
            Animator[] animators = GetComponentsInChildren<Animator>(true);
            if (animators.Length > 1) return Reject("multiple Animators under the NPC");
            animator = animators.Length == 1 ? animators[0] : null;
            if (GetComponentInChildren<Animation>(true) != null)
                return Reject("a legacy Animation component already controls this actor");
            clipMotion = NpcClipMotion.For(this, animator);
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
            if (leftShoulder == null || rightShoulder == null) missing.Add("clavicle_l / clavicle_r");
            if (leftArm == null) missing.Add("upperarm_l -> lowerarm_l -> hand_l");
            if (rightArm == null) missing.Add("upperarm_r -> lowerarm_r -> hand_r");
            if (leftLeg == null) missing.Add("thigh_l -> calf_l -> foot_l");
            if (rightLeg == null) missing.Add("thigh_r -> calf_r -> foot_r");
            if (missing.Count != 0) return Reject("missing or invalid bones: " + string.Join(", ", missing) +
                ". Configure a Humanoid Avatar or assign the corresponding NPC bone overrides on the Q1 controller");
            bodyHeight = Vector3.Dot(head.position - (leftLeg.End.position + rightLeg.End.position) * 0.5f, transform.up);
            if (!PositiveFinite(bodyHeight) || bodyHeight < 0.1f || !UniformScale(transform))
                return Reject("the rig needs a positive upright height and uniform world scale");
            Transform[] driven = { hips, spine, chest, head, leftShoulder, rightShoulder, leftArm.Upper, leftArm.Lower, leftArm.End,
                rightArm.Upper, rightArm.Lower, rightArm.End, leftLeg.Upper, leftLeg.Lower, leftLeg.End,
                rightLeg.Upper, rightLeg.Lower, rightLeg.End };
            if (new HashSet<Transform>(driven).Count != driven.Length)
                return Reject("multiple body parts resolve to the same bone; check the NPC bone overrides");
            foreach (Transform bone in driven)
            {
                if (!UniformScale(bone)) return Reject("nonuniform bone scale: " + bone.name);
                bones.Add(new BonePose(bone));
            }
            hipsLocalPosition = hips.localPosition;
            rigScale = transform.lossyScale;
            leftArm.CaptureHandFrame(transform, Bone(HumanBodyBones.LeftIndexDistal, "index_03_l"),
                Bone(HumanBodyBones.LeftIndexProximal, "index_01_l"), bodyHeight);
            rightArm.CaptureHandFrame(transform, Bone(HumanBodyBones.RightIndexDistal, "index_03_r"),
                Bone(HumanBodyBones.RightIndexProximal, "index_01_r"), bodyHeight);
            leftLeg.CaptureFootFrame(transform, Bone(HumanBodyBones.LeftToes, "toes_l"));
            rightLeg.CaptureFootFrame(transform, Bone(HumanBodyBones.RightToes, "toes_r"));
            if (clipMotion != null)
            {
                // Bend the IK elbows about the Avatar's elbow axis, as the clips do, not about the bind pose's slight bend.
                leftArm.SetHinge(clipMotion.ElbowHinge(leftArm.Lower));
                rightArm.SetHinge(clipMotion.ElbowHinge(rightArm.Lower));
            }
            clipPose?.Restore();
            clipMotion?.SetOverlayBones(chest, head, leftShoulder, rightShoulder, leftArm.Upper, leftArm.Lower, leftArm.End,
                rightArm.Upper, rightArm.Lower, rightArm.End);
            letterOriginalParent = letter.transform.parent;
            letterOriginalPosition = letter.transform.localPosition;
            letterOriginalRotation = letter.transform.localRotation;
            letterOriginalScale = letter.transform.localScale;
            letterOriginalActive = letter.activeSelf;
            if (!CaptureLetterGeometry()) return false;
            smileOriginalActive = smile != null && smile.activeSelf;
            configured = true;
            State = PoseState.Ready;
            return true;
        }

        private bool CaptureLetterGeometry()
        {
            Bounds bounds = default;
            bool found = false;
            foreach (Renderer renderer in letter.GetComponentsInChildren<Renderer>(true))
            {
                Bounds mesh = renderer.localBounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = mesh.center + Vector3.Scale(mesh.extents, new Vector3(
                        (corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f,
                        (corner & 4) == 0 ? -1f : 1f));
                    point = letter.transform.InverseTransformPoint(renderer.transform.TransformPoint(point));
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                }
            }
            if (!found) return Reject("the letter needs renderable geometry");
            letterLocalCenter = bounds.center;
            Vector3 size = Vector3.Scale(bounds.size, letter.transform.lossyScale);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            // Imported envelopes may lie on XZ and use a large import scale. Normalize their
            // paper axes and measure the rendered geometry, rather than treating scale as size.
            letterModelRotation = size.y < size.x && size.y < size.z ? Quaternion.Euler(-90f, 0f, 0f) :
                size.x < size.y && size.x < size.z ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
            size = letterModelRotation * size;
            letterWorldSize = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            if (!Finite(letterWorldSize) || letterWorldSize.x <= 0f || letterWorldSize.y <= 0f)
                return Reject("the letter needs finite, nonzero paper dimensions");
            return true;
        }

        // Called while hidden. Position and pose are prepared before the controller shows the actor.
        public bool BeginEntrance(Vector3 start, Vector3 through, Vector3 end, Quaternion endRotation,
            Bounds closedOpening, Transform building, Vector3? outwardDirection = null, bool allowShorterEntrance = false)
        {
            Release();
            if (!configured || !enabled || owner == null || !owner.isActiveAndEnabled || player == null || letter == null || !RigAlive())
                return Reject("the configured actor, component or interaction owner is unavailable");
            if (!Finite(start) || !Finite(through) || !Finite(end) || !Finite(endRotation * Vector3.forward) ||
                Vector3.Dot(endRotation * Vector3.up, Vector3.up) < 0.98f)
                return Reject("entrance points must be finite and the standing rotation upright");
            inside = start; doorway = through; outside = end; outsideRotation = endRotation;
            walkStart = start; walkThrough = through; walkEnd = end; walkEndRotation = endRotation;
            firstLength = Vector3.Distance(inside, doorway);
            routeLength = firstLength + Vector3.Distance(doorway, outside);
            if (firstLength < 0.05f || routeLength - firstLength < 0.05f || routeLength > 6f)
                return Reject("use distinct indoor, doorway and outside points on a short route");
            Vector3 outward = Vector3.ProjectOnPlane(outwardDirection ?? endRotation * Vector3.forward, Vector3.up).normalized;
            if (Vector3.Dot(inside - doorway, outward) >= -0.02f || Vector3.Dot(outside - doorway, outward) <= 0.02f)
                return Reject("the entrance must start inside the doorway and end on its outside side");
            if (!PrepareOpening(closedOpening, outward, building)) return false;
            if (allowShorterEntrance)
            {
                Collider obstacle = RouteObstacle(inside, doorway, out bool startsInside);
                if (obstacle != null && startsInside && TryShortenEntrance(outward))
                    Debug.LogWarning($"NPC automatic entrance shortened from {Vector3.Distance(start, through):F2} m to " +
                        $"{firstLength:F2} m to clear {obstacle.name}. Assign an explicit entrance start to author a longer route.", this);
            }
            if (!RouteClear(inside, doorway) || !RouteClear(doorway, outside)) return false;

            originalPosition = transform.position;
            originalRotation = transform.rotation;
            ownedController = animator != null ? animator.runtimeAnimatorController : null;
            animatorWasEnabled = animator != null && animator.enabled;
            if (clipMotion != null) clipMotion.BeginControl();
            else if (animator != null) animator.enabled = false;
            controlling = true;
            State = PoseState.Exiting;
            clock = elapsed = distance = 0f;
            reachWeight = retractWeight = supportWeight = finalWeight = headPitch = headYaw = headRoll = cueClock = 0f;
            nodClock = -1f;
            letterShown = letterAttached = missingTheatreWarned = false;
            gaze = "player";
            letter.SetActive(false);
            if (smile != null) smile.SetActive(false);
            // Keep the support foot within this rig's reach, even when the Inspector requests a long step.
            PrepareWalk();
            transform.SetPositionAndRotation(inside, RouteRotation(0f));
            if (clipMotion == null) RestoreBones();
            leftFoot = FootAt(0f, leftLeg);
            rightFoot = FootAt(0f, rightLeg);
            StartStep();
            ApplyPose();
            return controlling;
        }

        public bool BeginStationaryIdle(Vector3 position, Quaternion rotation)
        {
            Release();
            if (!configured || !isActiveAndEnabled || owner == null || !owner.isActiveAndEnabled ||
                player == null || letter == null || !RigAlive())
                return Reject("assign the stationary NPC, interaction owner, player and letter");
            if (!Finite(position) || !Finite(rotation * Vector3.forward) ||
                Vector3.Dot(rotation * Vector3.up, Vector3.up) < .98f)
                return Reject("the reception standing pose must be finite and upright");
            originalPosition = transform.position;
            originalRotation = transform.rotation;
            ownedController = animator != null ? animator.runtimeAnimatorController : null;
            animatorWasEnabled = animator != null && animator.enabled;
            if (clipMotion != null) clipMotion.BeginControl();
            else if (animator != null) animator.enabled = false;
            controlling = true;
            State = PoseState.Ready;
            clock = elapsed = distance = badgeClock = 0f;
            reachWeight = retractWeight = supportWeight = finalWeight = headPitch = headYaw = headRoll = cueClock = 0f;
            nodClock = -1f;
            letterShown = letterAttached = badgeRequested = badgeAttached = false;
            badgePresentationStable = false;
            stationaryDeparture = authoredStationaryRoute = stationaryApproach = false;
            stationaryDepartureClock = 0f;
            gaze = "idle";
            letter.SetActive(false);
            if (smile != null) smile.SetActive(false);
            transform.SetPositionAndRotation(position, rotation);
            if (clipMotion == null) RestoreBones();
            leftFoot = new FootPose(leftLeg.End.position, leftLeg.End.rotation);
            rightFoot = new FootPose(rightLeg.End.position, rightLeg.End.rotation);
            ApplyPose();
            return controlling;
        }

        public bool BeginStationary(Vector3 position, Quaternion rotation, GameObject badgeObject)
        {
            if (badgeObject == null) return Reject("assign the rose badge scene object");
            if (!BeginStationaryIdle(position, rotation)) return false;
            heldBadge = badgeObject;
            badgeOriginalParent = heldBadge.transform.parent;
            badgeOriginalPosition = heldBadge.transform.localPosition;
            badgeOriginalRotation = heldBadge.transform.localRotation;
            badgeOriginalScale = heldBadge.transform.localScale;
            badgeOriginalActive = heldBadge.activeSelf;
            if (!CaptureBadgeGeometry())
            {
                // Leave ownership cleanup to the same path as other interrupted interactions.
                ReleaseAs(PoseState.Unavailable);
                return false;
            }
            heldBadge.SetActive(false);
            State = PoseState.Talking;
            gaze = "player";
            return controlling;
        }

        public void TakeBadge()
        {
            if (!HasReceivedLetter || heldBadge == null || badgeRequested) return;
            PrepareBadgePresentation();
            badgeRequested = true;
            badgeClock = 0f;
        }

        public void SetBadgePalmOffset(Vector3 offset)
        {
            if (Finite(offset)) badgePalmOffset = offset;
        }

        public void SetLetterPalmOffset(Vector3 offset)
        {
            if (Finite(offset)) letterPalmOffset = offset;
        }

        private bool CaptureBadgeGeometry()
        {
            badgeBoundsCorners.Clear();
            Bounds bounds = default;
            foreach (Renderer renderer in heldBadge.GetComponentsInChildren<Renderer>(true))
            {
                Bounds mesh = renderer.localBounds;
                // Imported, inactive props can have stale renderer bounds; shared mesh bounds
                // are available without enabling Read/Write or activating the prop.
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null) mesh = filter.sharedMesh.bounds;
                else if (renderer is SkinnedMeshRenderer skinned && skinned.sharedMesh != null &&
                    mesh.size.sqrMagnitude <= 0f) mesh = skinned.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = mesh.center + Vector3.Scale(mesh.extents, new Vector3(
                        (corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f,
                        (corner & 4) == 0 ? -1f : 1f));
                    point = heldBadge.transform.InverseTransformPoint(renderer.transform.TransformPoint(point));
                    if (!Finite(point)) return Reject("the rose badge needs finite renderable geometry");
                    if (badgeBoundsCorners.Count == 0) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    badgeBoundsCorners.Add(point);
                }
            }
            if (badgeBoundsCorners.Count == 0)
                return Reject("the rose badge '" + heldBadge.name + "' has no Renderer; assign the rendered prop root");
            badgeLocalCenter = bounds.center;
            Vector3 size = Vector3.Scale(bounds.size, heldBadge.transform.lossyScale);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            // Imported centimetre meshes can be tiny in local space and enlarged at the root.
            // Apply the tolerance only after converting the bounds to their displayed size.
            if (!Finite(size) || size.sqrMagnitude < .0000000001f)
                return Reject("the rose badge needs a finite, nonzero rendered size");
            // Lay the broad face on the palm even when the imported model uses X or Z as its thin axis.
            badgeModelRotation = size.z < size.x && size.z < size.y ? Quaternion.Euler(-90f, 0f, 0f) :
                size.x < size.y && size.x < size.z ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;
            return true;
        }

        private void PrepareBadgePresentation()
        {
            badgeStartPalm = transform.InverseTransformPoint(leftArm.PalmPosition);
            badgeStartWrist = Quaternion.Inverse(transform.rotation) * leftArm.End.rotation;
            Vector3 towardPlayer = Vector3.ProjectOnPlane(player.position - transform.position, transform.up);
            Vector3 localDirection = Quaternion.Inverse(transform.rotation) * towardPlayer;
            badgeOfferDirection = localDirection.sqrMagnitude > .0001f ?
                Vector3.RotateTowards(Vector3.forward, localDirection.normalized, Mathf.PI * .25f, 0f) : Vector3.forward;
            badgePresentationStable = false;
        }

        public void RestoreStationaryDelivery(bool carryClose = false)
        {
            if (!IsControlling || heldBadge == null) return;
            PrepareBadgePresentation();
            reachWeight = retractWeight = supportWeight = finalWeight = 1f;
            letterShown = badgeRequested = true;
            badgeClock = BadgePresentationSeconds;
            stationaryDeparture = carryClose;
            stationaryDepartureClock = carryClose ? .65f : 0f;
            State = PoseState.FinalHold;
            ApplyPose();
        }

        public bool BeginReturn(bool keepLetter) => BeginReturn(keepLetter, true);

        /// <summary>Turns toward the way home and then waits, so a closed door can open before
        /// <see cref="ContinueReturn"/> checks the route and starts the walk.</summary>
        public bool BeginReturnTurn(bool keepLetter)
        {
            if (!BeginReturn(keepLetter, false)) return false;
            holdAfterTurn = true;
            return true;
        }

        /// <summary>True once a turn started by <see cref="BeginReturnTurn"/> has finished.</summary>
        public bool IsTurnedForReturn => IsControlling && holdAfterTurn && State == PoseState.ReturnTurning && elapsed >= returnTurnSeconds;

        /// <summary>Starts the walk home after <see cref="BeginReturnTurn"/>, once the route is open.</summary>
        public bool ContinueReturn()
        {
            if (!IsControlling || !holdAfterTurn || State != PoseState.ReturnTurning) return false;
            if (!authoredStationaryRoute && routeLength > 0.01f &&
                (!RouteClear(walkStart, walkThrough) || !RouteClear(walkThrough, walkEnd)))
            {
                ReleaseAs(PoseState.Unavailable);
                return false;
            }
            holdAfterTurn = false;
            return true;
        }

        private bool BeginReturn(bool keepLetter, bool checkRoute)
        {
            if (!IsControlling || IsReturning || State == PoseState.Returned || !RigAlive()) return false;
            bool beforeDoorway = State == PoseState.Exiting && distance < firstLength;
            walkStart = transform.position;
            walkEnd = inside;
            walkThrough = beforeDoorway ? Vector3.Lerp(walkStart, walkEnd, 0.5f) : doorway;
            firstLength = Vector3.Distance(walkStart, walkThrough);
            routeLength = firstLength + Vector3.Distance(walkThrough, walkEnd);
            Vector3 inward = Vector3.ProjectOnPlane(walkEnd - walkThrough, Vector3.up);
            walkEndRotation = inward.sqrMagnitude > 0.000001f ? Quaternion.LookRotation(inward) :
                outsideRotation * Quaternion.Euler(0f, 180f, 0f);
            if (checkRoute && !authoredStationaryRoute && routeLength > 0.01f &&
                (!RouteClear(walkStart, walkThrough) || !RouteClear(walkThrough, walkEnd)))
            {
                ReleaseAs(PoseState.Unavailable);
                return false;
            }
            return StartReturnTurn(keepLetter, RouteRotation(0f));
        }

        private bool StartReturnTurn(bool keepLetter, Quaternion targetRotation)
        {
            returnWithLetter = keepLetter && LetterAttached;
            returnReach = reachWeight;
            returnSupport = supportWeight;
            returnLeftHandOffset = Quaternion.Inverse(transform.rotation) * (leftArm.End.position - hips.position) / bodyHeight;
            returnLeftStart = leftFoot;
            returnRightStart = rightFoot;
            returnTurnStart = transform.rotation;
            returnTurnTarget = targetRotation;
            holdAfterTurn = false;
            float turnDegrees = Quaternion.Angle(returnTurnStart, returnTurnTarget);
            returnTurnSeconds = clipMotion != null ? clipMotion.TurnSeconds(turnDegrees) :
                Mathf.Max(0.8f, turnDegrees / Mathf.Clamp(settings.turnDegreesPerSecond, 15f, 360f));
            // Replant in two small steps on the indoor side of the existing support area.
            // A full turn with fixed feet would cross the legs; rotating rest offsets can hit a lower stair.
            Vector3 supportCenter = (leftFoot.Position + rightFoot.Position) * 0.5f;
            Vector3 leftLanding = supportCenter + returnTurnTarget *
                new Vector3(-Mathf.Abs(leftLeg.FootOffset.x), 0f, bodyHeight * 0.12f);
            Vector3 rightLanding = supportCenter + returnTurnTarget *
                new Vector3(Mathf.Abs(rightLeg.FootOffset.x), 0f, 0f);
            returnLeftGround = GroundFoot(leftLanding - returnTurnTarget * leftLeg.FootOffset, returnTurnTarget, leftLeg);
            returnRightGround = GroundFoot(rightLanding - returnTurnTarget * rightLeg.FootOffset, returnTurnTarget, rightLeg);
            if (!returnWithLetter) RestoreLetter();
            gaze = "return";
            nodClock = -1f;
            if (smile != null) smile.SetActive(false);
            PrepareWalk();
            State = PoseState.ReturnTurning;
            elapsed = 0f;
            return true;
        }

        public bool BeginStationaryApproach(Vector3 end, float walkSpeed = .95f, float stepAdvance = .28f)
        {
            if (!IsControlling || State != PoseState.Talking || letterShown || !Finite(end) ||
                !PositiveFinite(walkSpeed) || !PositiveFinite(stepAdvance))
                return Reject("begin the approach before offering the stationary NPC's letter");
            float length = Vector3.Distance(transform.position, end);
            if (length > 6f) return Reject("keep the authored reception approach within six metres");
            stationaryApproach = authoredStationaryRoute = true;
            stationaryApproachSpeed = Mathf.Clamp(walkSpeed, .2f, 1.2f);
            stationaryApproachStep = Mathf.Clamp(stepAdvance, .1f, .35f);
            distance = 0f;
            routeLength = length;
            outside = inside = end;
            doorway = Vector3.Lerp(transform.position, end, .5f);
            outsideRotation = transform.rotation;
            if (length < .05f)
            {
                State = PoseState.Facing;
                elapsed = 0f;
                return true;
            }
            return BeginReturn(false);
        }

        public void PrepareStationaryReturn()
        {
            if (!IsFinalStable || !HasTakenBadge) return;
            stationaryDeparture = true;
            stationaryDepartureClock = 0f;
            gaze = "return";
            nodClock = -1f;
        }

        public bool BeginStationaryWalk(Vector3 through, Vector3 end, Quaternion endRotation)
        {
            if (!IsControlling || !stationaryDeparture || IsReturning || !LetterAttached || !badgeAttached ||
                !Finite(through) || !Finite(end) || !Finite(endRotation * Vector3.forward) ||
                Vector3.Dot(endRotation * Vector3.up, Vector3.up) < .98f)
                return Reject("the stationary departure needs held props and finite, upright route anchors");
            float length = Vector3.Distance(transform.position, through) + Vector3.Distance(through, end);
            if (length > 6f) return Reject("keep each authored standing-point return leg within six metres");
            inside = end;
            doorway = through;
            outsideRotation = transform.rotation;
            // Q2 follows its scene-authored outdoor route back to the default standing point.
            authoredStationaryRoute = true;
            State = PoseState.FinalHold;
            if (length < .05f)
            {
                walkStart = walkThrough = walkEnd = transform.position;
                firstLength = routeLength = 0f;
                walkEndRotation = endRotation;
                return StartReturnTurn(true, endRotation);
            }
            bool walking = BeginReturn(true);
            if (walking) walkEndRotation = endRotation;
            return walking;
        }

        private void PrepareWalk()
        {
            stepIndex = 0;
            float requested = Mathf.Clamp(stationaryApproach ? stationaryApproachStep : settings.stepAdvance, 0.1f,
                Mathf.Min(0.35f, Mathf.Min(leftLeg.Reach, rightLeg.Reach) * 0.30f));
            stepCount = Mathf.Max(2, Mathf.CeilToInt(routeLength / requested));
            advance = Mathf.Max(0.001f, routeLength / stepCount);
            float speed = Mathf.Clamp(stationaryApproach ? stationaryApproachSpeed : settings.walkSpeed, 0.2f, 1.2f);
            duration = clipMotion != null ? clipMotion.PlanWalk(routeLength, speed) : Mathf.Max(0.05f, routeLength / speed);
        }

        private void AdvanceReturnTurn()
        {
            if (!returnWithLetter)
            {
                float rest = 1f - Smooth(elapsed, 0.4f);
                reachWeight = returnReach * rest;
                supportWeight = returnSupport * rest;
            }
            float turning = Mathf.Clamp01(elapsed / returnTurnSeconds);
            transform.rotation = Quaternion.Slerp(returnTurnStart, returnTurnTarget, Mathf.SmoothStep(0f, 1f, turning));
            leftFoot = PivotFoot(returnLeftStart, returnLeftGround, turning * 2f);
            rightFoot = PivotFoot(returnRightStart, returnRightGround, turning * 2f - 1f);
            // After BeginReturnTurn, stand facing home until ContinueReturn.
            if (turning < 1f || holdAfterTurn) return;
            if (routeLength <= 0.01f) { State = PoseState.Returned; return; }
            State = PoseState.Returning;
            elapsed = distance = 0f;
            StartStep();
        }

        private FootPose PivotFoot(FootPose from, FootPose to, float phase)
        {
            float t = Mathf.Clamp01(phase);
            float blend = Mathf.SmoothStep(0f, 1f, t);
            return new FootPose(Vector3.Lerp(from.Position, to.Position, blend) +
                Vector3.up * (Mathf.Sin(t * Mathf.PI) * Mathf.Clamp(settings.footLift, 0.01f, 0.12f) * 0.7f),
                Quaternion.Slerp(from.Rotation, to.Rotation, blend));
        }

        public void ApplyCue(string cue)
        {
            if (!IsControlling || IsReturning || State == PoseState.Returned) return;
            cueClock = 0f;
            switch (cue)
            {
                case "listen": gaze = "listen"; break;
                case "identity": gaze = "player"; nodClock = 0f; break;
                case "notice-letter": gaze = "notice"; break;
                case "receive-letter":
                    if (State != PoseState.Talking || letterShown) return;
                    State = PoseState.Reaching; elapsed = 0f; gaze = "notice"; break;
                case "recognise":
                case "recognize-letter":
                    if (!HasReceivedLetter) { Fail("recognition requested before the letter is supported"); return; }
                    State = PoseState.Recognizing; elapsed = 0f; gaze = "recognize"; break;
                case "smile":
                    gaze = "player";
                    if (smile != null) smile.SetActive(true);
                    break;
                case "recall": gaze = "recall"; break;
                case "look-theatre":
                    gaze = "theatre";
                    if (!TryTheatreDirection(out _) && !missingTheatreWarned)
                    {
                        missingTheatreWarned = true;
                        Debug.LogWarning("Q1 projectionist Theatre Look Target is empty or unusable. Assign an external target in the old theatre direction. Using a small recall turn; theatre-direction animation is not validated.", this);
                    }
                    break;
                case "illness":
                case "sale":
                case "address":
                    if (smile != null) smile.SetActive(false);
                    gaze = "envelope"; break;
                case "relief": gaze = "player"; if (smile != null) smile.SetActive(true); break;
                case "look-envelope": gaze = "envelope"; break;
                case "final-hold":
                case "final-letter":
                    if (!HasReceivedLetter) { Fail("final pose requested before letter reception"); return; }
                    State = PoseState.Finalizing; elapsed = 0f; gaze = "player"; nodClock = 0f; break;
            }
        }

        private void LateUpdate()
        {
            if (CompactDistrictDemoController.PausedFor(this))
            {
                // The Animator still writes the clip pose while paused; keep the hands on the props.
                if (clipMotion != null && controlling && owner != null && player != null && letter != null && RigAlive()) ApplyPose();
                return;
            }
            if (!controlling) return;
            if (owner == null || !owner.isActiveAndEnabled || player == null || letter == null || !RigAlive())
            {
                ReleaseAs(PoseState.Interrupted);
                return;
            }
            // Procedural mode needs the Animator off; clip mode needs it on.
            if (animator != null && (animator.enabled != (clipMotion != null) || animator.runtimeAnimatorController != ownedController))
            {
                Fail("another Animator writer became active or its controller changed");
                return;
            }
            if (letterAttached && !LetterAttached)
            {
                Fail("the received letter was hidden or reparented by another writer");
                return;
            }
            if (badgeRequested && (heldBadge == null || badgeAttached &&
                (!heldBadge.activeInHierarchy || heldBadge.transform.parent != leftArm.End)))
            {
                Fail("the rose badge was hidden or reparented by another writer");
                return;
            }
            // In clip mode the Animator (and CharacterGrounding on the pelvis) rewrite the bones every frame.
            if ((transform.position - lastRootPosition).sqrMagnitude > 0.000001f ||
                Quaternion.Angle(transform.rotation, lastRootRotation) > 0.1f ||
                (transform.lossyScale - rigScale).sqrMagnitude > 0.000001f ||
                clipMotion == null && (hips.localPosition - lastHipsLocalPosition).sqrMagnitude > 0.000001f)
            {
                Fail("another writer changed the root, rig scale or pelvis");
                return;
            }
            if (clipMotion == null)
                foreach (BonePose pose in bones)
                {
                    if (Quaternion.Angle(pose.Bone.localRotation, pose.LastRotation) > 0.1f)
                    {
                        Fail("another writer changed bone " + pose.Bone.name);
                        return;
                    }
                }
            float delta = Mathf.Min(Time.deltaTime, 0.1f);
            clock += delta;
            elapsed += delta;
            cueClock += delta;
            if (badgeRequested) badgeClock += delta;
            if (stationaryDeparture) stationaryDepartureClock += delta;
            if (nodClock >= 0f) { nodClock += delta; if (nodClock > 1f) nodClock = -1f; }
            if (State == PoseState.Exiting || State == PoseState.Returning) AdvanceWalk();
            else if (State == PoseState.Settling || State == PoseState.ReturnSettling) AdvanceSettle();
            else if (State == PoseState.ReturnTurning) AdvanceReturnTurn();
            else if (State == PoseState.Facing)
            {
                Vector3 direction = Vector3.ProjectOnPlane(player.position - outside, Vector3.up);
                Quaternion target = (settings.facePlayerAfterEntrance || stationaryApproach) && direction.sqrMagnitude > 0.01f ? Quaternion.LookRotation(direction, Vector3.up) : outsideRotation;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, TurnRate * delta);
                // Pivot at the settled ankles. Rotating the rest offsets around the root can move
                // a planted foot off the porch onto a lower stair while the other stays above.
                leftFoot = new FootPose(leftFoot.Position, transform.rotation * leftLeg.FootRotation);
                rightFoot = new FootPose(rightFoot.Position, transform.rotation * rightLeg.FootRotation);
                if (Quaternion.Angle(transform.rotation, target) < 1f)
                {
                    State = PoseState.Talking; elapsed = 0f;
                    stationaryApproach = authoredStationaryRoute = false;
                    gaze = "player";
                }
                else if (elapsed > 180f / Mathf.Clamp(settings.turnDegreesPerSecond, 15f, 360f) + 2f)
                {
                    Fail("the player kept moving before the standing turn could finish");
                    return;
                }
            }
            else AdvanceReception();
            ApplyPose();
        }

        private void AdvanceReception()
        {
            if (State == PoseState.Reaching)
            {
                reachWeight = Smooth(elapsed, settings.reachSeconds);
                if (reachWeight >= 1f) { State = PoseState.ReceiveHold; elapsed = 0f; }
            }
            else if (State == PoseState.ReceiveHold && elapsed >= settings.receiveHoldSeconds)
            {
                // ApplyPose attaches and reveals only after the reaching pose has been applied.
                letterShown = true;
                State = PoseState.Retracting; elapsed = 0f;
            }
            else if (State == PoseState.Retracting)
            {
                retractWeight = Smooth(elapsed, settings.retractSeconds);
                if (retractWeight >= 1f) { State = PoseState.Supporting; elapsed = 0f; }
            }
            else if (State == PoseState.Supporting)
            {
                supportWeight = Smooth(elapsed, settings.supportSeconds);
                if (supportWeight >= 1f) { State = PoseState.Holding; elapsed = 0f; gaze = "envelope"; }
            }
            else if (State == PoseState.Recognizing && elapsed >= 3f)
            {
                State = PoseState.Holding; gaze = "player"; elapsed = 0f;
            }
            else if (State == PoseState.Finalizing)
            {
                finalWeight = Smooth(elapsed, settings.finalHoldSeconds);
                if (finalWeight >= 1f) { State = PoseState.FinalHold; elapsed = 0f; }
            }
        }

        private static float Smooth(float at, float seconds) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(at / Mathf.Max(0.05f, seconds)));
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool PositiveFinite(float value) => value > 0f && Finite(value);

        private void AdvanceWalk()
        {
            float t = Mathf.Clamp01(elapsed / duration);
            // A walk clip needs a steady pace: ease in and out, cruise between.
            distance = clipMotion != null ? clipMotion.WalkDistance(elapsed) : routeLength * Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(RoutePoint(distance), RouteRotation(distance));
            while (stepIndex < stepCount - 1 && distance >= (stepIndex + 1) * advance)
            {
                SetSwingFoot(swingTo);
                stepIndex++;
                StartStep();
            }
            float phase = Mathf.Clamp01((distance - stepIndex * advance) / advance);
            // Land before the next support exchange, leaving a brief double-support interval.
            SetSwingFoot(Swing(phase / 0.88f));
            if (t < 1f) return;
            SetSwingFoot(swingTo);
            State = State == PoseState.Returning ? PoseState.ReturnSettling : PoseState.Settling;
            elapsed = 0f;
            leftSwing = !leftSwing;
            swingFrom = leftSwing ? leftFoot : rightFoot;
            swingTo = GroundFoot(walkEnd, walkEndRotation, leftSwing ? leftLeg : rightLeg);
        }

        private void AdvanceSettle()
        {
            float t = Mathf.Clamp01(elapsed / Mathf.Clamp(settings.settleSeconds, 0.2f, 1f));
            SetSwingFoot(Swing(t));
            if (t < 1f) return;
            SetSwingFoot(swingTo);
            State = State == PoseState.ReturnSettling && !stationaryApproach ? PoseState.Returned : PoseState.Facing;
            elapsed = 0f;
        }

        private void StartStep()
        {
            leftSwing = stepIndex % 2 == 0;
            swingFrom = leftSwing ? leftFoot : rightFoot;
            float landing = Mathf.Min(routeLength, (stepIndex + 1.5f) * advance);
            swingTo = FootAt(landing, leftSwing ? leftLeg : rightLeg);
        }

        private FootPose Swing(float phase)
        {
            float t = Mathf.Clamp01(phase);
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            float lift = Mathf.Clamp(settings.footLift, 0.01f, 0.12f);
            if (State == PoseState.Settling || State == PoseState.ReturnSettling) lift *= 0.55f;
            return new FootPose(Vector3.Lerp(swingFrom.Position, swingTo.Position, smooth) +
                Vector3.up * (Mathf.Sin(t * Mathf.PI) * lift),
                Quaternion.Slerp(swingFrom.Rotation, swingTo.Rotation, smooth));
        }

        private void SetSwingFoot(FootPose pose)
        {
            if (leftSwing) leftFoot = pose;
            else rightFoot = pose;
        }

        private Vector3 RoutePoint(float at)
        {
            if (at < firstLength) return Vector3.Lerp(walkStart, walkThrough, at / firstLength);
            return Vector3.Lerp(walkThrough, walkEnd, Mathf.Clamp01((at - firstLength) / Mathf.Max(0.001f, routeLength - firstLength)));
        }

        private Quaternion RouteRotation(float at)
        {
            Vector3 direction = at < firstLength ? walkThrough - walkStart : walkEnd - walkThrough;
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            Quaternion facing = direction.sqrMagnitude > 0.000001f ? Quaternion.LookRotation(direction) : walkEndRotation;
            // Round the small change of direction at the doorway, then align with the authored final pose.
            float corner = Mathf.InverseLerp(firstLength - 0.12f, firstLength + 0.12f, at);
            Vector3 initial = Vector3.ProjectOnPlane(walkThrough - walkStart, Vector3.up);
            Vector3 final = Vector3.ProjectOnPlane(walkEnd - walkThrough, Vector3.up);
            if (initial.sqrMagnitude > 0.000001f && final.sqrMagnitude > 0.000001f)
                facing = Quaternion.Slerp(Quaternion.LookRotation(initial), Quaternion.LookRotation(final), corner);
            float ending = Mathf.InverseLerp(routeLength - advance, routeLength, at);
            return Quaternion.Slerp(facing, walkEndRotation, Mathf.SmoothStep(0f, 1f, ending));
        }

        private FootPose FootAt(float at, Limb leg) => GroundFoot(RoutePoint(at), RouteRotation(at), leg);

        private FootPose GroundFoot(Vector3 root, Quaternion rotation, Limb leg)
        {
            Vector3 point = root + rotation * leg.FootOffset;
            // Authored route height remains the ground plane when the indoor set has no floor collider.
            RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 0.3f, Vector3.down, 0.6f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            foreach (RaycastHit hit in hits)
            {
                if (IgnoreCollider(hit.collider) || Vector3.Dot(hit.normal, Vector3.up) < 0.65f || hit.distance >= nearest) continue;
                nearest = hit.distance;
                point.y = hit.point.y + leg.FootClearance;
            }
            return new FootPose(point, rotation * leg.FootRotation);
        }

        private bool TryShortenEntrance(Vector3 outward)
        {
            float radius = Mathf.Clamp(bodyHeight * 0.095f, 0.08f, 0.25f);
            // Keep the whole actor behind the portal and preserve the original line/height.
            float minimumLength = radius + 0.02f;
            if (firstLength <= minimumLength) return false;
            Vector3 requestedStart = inside;
            int steps = Mathf.CeilToInt((firstLength - minimumLength) / 0.05f);
            for (int step = 1; step <= steps; step++)
            {
                float length = Mathf.Lerp(firstLength, minimumLength, (float)step / steps);
                Vector3 candidate = Vector3.Lerp(doorway, requestedStart, length / firstLength);
                if (Vector3.Dot(candidate - doorway, outward) > -minimumLength ||
                    RouteObstacle(candidate, doorway, out _) != null) continue;
                inside = walkStart = candidate;
                firstLength = Vector3.Distance(inside, doorway);
                routeLength = firstLength + Vector3.Distance(doorway, outside);
                return true;
            }
            return false;
        }

        private bool RouteClear(Vector3 from, Vector3 to)
        {
            Collider obstacle = RouteObstacle(from, to, out bool startsInside);
            return obstacle == null || Reject((startsInside ? "entrance starts inside obstacle " : "entrance crosses obstacle ") +
                obstacle.name + "; adjust entrance/doorway anchors");
        }

        private Collider RouteObstacle(Vector3 from, Vector3 to, out bool startsInside)
        {
            startsInside = true;
            float radius = Mathf.Clamp(bodyHeight * 0.095f, 0.08f, 0.25f);
            Vector3 bottom = from + Vector3.up * (radius + 0.2f);
            Vector3 top = from + Vector3.up * Mathf.Max(radius + 0.2f, bodyHeight);
            foreach (Collider hit in Physics.OverlapCapsule(bottom, top, radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!IgnoreCollider(hit)) return hit;
            startsInside = false;
            Vector3 delta = to - from;
            if (delta.sqrMagnitude < 0.000001f) return null;
            foreach (RaycastHit hit in Physics.CapsuleCastAll(bottom, top, radius, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!IgnoreCollider(hit.collider)) return hit.collider;
            return null;
        }

        private bool PrepareOpening(Bounds opening, Vector3 outward, Transform building)
        {
            // PolygonTown wraps the building in a solid box, including the room behind the door.
            // Validate the actual portal before exempting only that enclosing volume from this actor's route query.
            Vector3 side = Vector3.Cross(Vector3.up, outward).normalized;
            float halfWidth = ProjectExtent(opening.extents, side);
            float radius = Mathf.Clamp(bodyHeight * 0.095f, 0.08f, 0.25f);
            if (halfWidth < radius || opening.size.y < bodyHeight + radius)
                return Reject("the bound doorway is too small for this actor");
            for (float at = 0f; at <= routeLength; at += 0.04f)
            {
                Vector3 point = RoutePoint(at);
                if (Mathf.Abs(Vector3.Dot(point - opening.center, outward)) > 0.35f) continue;
                if (Mathf.Abs(Vector3.Dot(point - opening.center, side)) > halfWidth - radius ||
                    point.y + bodyHeight + radius > opening.max.y || point.y + radius < opening.min.y - 0.2f)
                    return Reject("route misses the clear door opening; adjust the entrance/doorway anchors");
            }
            if (building == null) return true;
            foreach (BoxCollider volume in building.GetComponentsInChildren<BoxCollider>(true))
            {
                Bounds bounds = volume.bounds;
                Vector3 portalBody = doorway + Vector3.up * (bodyHeight * 0.5f);
                if (volume.enabled && !volume.isTrigger && bounds.Contains(inside + Vector3.up * (bodyHeight * 0.5f)) &&
                    bounds.SqrDistance(portalBody) < 0.35f * 0.35f &&
                    ProjectExtent(bounds.extents, outward) > 0.5f && ProjectExtent(bounds.extents, side) > halfWidth * 1.5f &&
                    bounds.size.y > opening.size.y)
                    enclosingBuildingVolumes.Add(volume);
            }
            return true;
        }

        private static float ProjectExtent(Vector3 extent, Vector3 direction) =>
            Mathf.Abs(direction.x) * extent.x + Mathf.Abs(direction.y) * extent.y + Mathf.Abs(direction.z) * extent.z;

        private bool IgnoreCollider(Collider collider) => collider == null ||
            collider.transform.IsChildOf(transform) || player != null && collider.transform.IsChildOf(player) ||
            enclosingBuildingVolumes.Contains(collider);

        private void ApplyPose()
        {
            if (!controlling || !RigAlive()) return;
            if (clipMotion != null)
            {
                ApplyClipPose();
                return;
            }
            RestoreBones();
            float bend = Mathf.Clamp(settings.standingKneeDegrees, 0f, 15f) * Mathf.Deg2Rad;
            float drop = Mathf.Max(leftLeg.DropForBend(bend), rightLeg.DropForBend(bend));
            drop = Mathf.Max(drop, Mathf.Max(leftLeg.RequiredDrop(leftFoot.Position), rightLeg.RequiredDrop(rightFoot.Position)));
            float maximumDrop = Mathf.Min(leftLeg.Reach, rightLeg.Reach) * 0.2f;
            if (!Finite(drop) || drop > maximumDrop)
            {
                Fail($"foot placement exceeds leg reach in {State}: pelvis drop {drop:F3} m exceeds {maximumDrop:F3} m; " +
                    $"left foot {leftFoot.Position}, right foot {rightFoot.Position}. Check the support surfaces and route height");
                return;
            }
            bool walking = State == PoseState.Exiting || State == PoseState.Returning;
            float stepPhase = distance / Mathf.Max(0.01f, advance) * Mathf.PI;
            hips.position -= Vector3.up * (drop + (walking ? Mathf.Abs(Mathf.Sin(stepPhase)) * bodyHeight * 0.002f : 0f));
            leftLeg.SolveFoot(leftFoot);
            rightLeg.SolveFoot(rightFoot);
            float phase = clock * Mathf.PI * 2f / Mathf.Clamp(settings.swayPeriodSeconds, 2f, 10f);
            bool defaultIdle = State == PoseState.Ready || State == PoseState.Returned;
            float conversation = defaultIdle ? 0f : State == PoseState.Recognizing || State == PoseState.FinalHold ? 0.2f : 0.65f;
            float bodyAmount = Mathf.Clamp(settings.bodySwayDegrees, 0f, 2f) * conversation;
            float bodySway = Mathf.Sin(phase) * bodyAmount;
            if (walking) bodySway += Mathf.Sin(stepPhase) * 0.7f;
            Offset(spine, new Vector3(Mathf.Clamp(settings.bodyLeanDegrees, 0f, 10f) + bodySway * 0.2f, 0f, bodySway));
            Offset(chest, new Vector3(Mathf.Sin(phase * 0.83f) * bodyAmount * 0.2f, -bodySway * 0.3f, 0f));
            ApplyGaze(phase, conversation);
            if (defaultIdle) NpcBreathing.Apply(transform, spine, chest, head, clock, NpcBreathing.PhaseFromSeed(GetInstanceID()));
            float swingAmount = walking ? 1f : State == PoseState.Settling || State == PoseState.ReturnSettling
                ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Clamp(settings.settleSeconds, 0.2f, 1f))) : 0f;
            float armSwing = Mathf.Sin(stepPhase) * Mathf.Clamp(settings.walkingHandSwing, 0f, 0.05f) * swingAmount;
            Vector3 leftRest = State == PoseState.ReturnTurning && !returnWithLetter ?
                Vector3.Lerp(settings.leftRestHand, returnLeftHandOffset, 1f - Smooth(elapsed, 0.4f)) : settings.leftRestHand;
            PoseArm(leftArm, leftRest - Vector3.forward * armSwing, -1f, settings.leftWristEuler);
            PoseArm(rightArm, settings.rightRestHand + Vector3.forward * armSwing, 1f, settings.rightWristEuler);
            ApplyReceivingPose();
            if (!controlling) return;
            foreach (BonePose pose in bones) pose.LastRotation = pose.Bone.localRotation;
            lastHipsLocalPosition = hips.localPosition;
            lastRootPosition = transform.position;
            lastRootRotation = transform.rotation;
        }

        // Clip mode: the Animator has posed the body (idle, walk, steps while turning); add the gaze and the
        // letter and badge hands on top. Legs, sway, breathing and relaxed arms come from the clips.
        private void ApplyClipPose()
        {
            clipMotion.BeginOverlay();
            float phase = clock * Mathf.PI * 2f / Mathf.Clamp(settings.swayPeriodSeconds, 2f, 10f);
            bool defaultIdle = State == PoseState.Ready || State == PoseState.Returned;
            ApplyGaze(phase, defaultIdle ? 0f : State == PoseState.Recognizing || State == PoseState.FinalHold ? 0.2f : 0.65f);
            ApplyReceivingPose();
            if (!controlling) return;
            clipMotion.EndOverlay();
            lastRootPosition = transform.position;
            lastRootRotation = transform.rotation;
        }

        private void ApplyGaze(float phase, float amount)
        {
            float pitch = 0f, yaw = 0f, roll = 0f;
            float down = Mathf.Clamp(settings.envelopeLookDegrees, 0f, 30f);
            if (gaze == "envelope") pitch = down;
            else if (gaze == "notice") pitch = down * 0.65f;
            else if (gaze == "recognize") pitch = down * Smooth(elapsed, 0.8f) * (1f - Smooth(elapsed - 2.4f, 0.6f));
            else if (gaze == "listen") roll = -3f;
            else if (gaze == "recall") roll = 3f * (1f - Smooth(cueClock - 1.5f, 1f));
            if (gaze == "theatre")
            {
                bool validDirection = TryTheatreDirection(out Vector3 horizontal);
                yaw = validDirection ? Mathf.Clamp(Vector3.SignedAngle(transform.forward, horizontal, Vector3.up), -45f, 45f) :
                    18f * (1f - Smooth(cueClock - 1.2f, 0.8f));
            }
            else if (gaze == "player" || gaze == "listen")
            {
                Vector3 toward = Vector3.ProjectOnPlane(player.position - head.position, Vector3.up);
                if (toward.sqrMagnitude > 0.001f)
                    yaw = Mathf.Clamp(Vector3.SignedAngle(transform.forward, toward, Vector3.up), -40f, 40f);
            }
            float rate = 55f * Time.deltaTime;
            headPitch = Mathf.MoveTowards(headPitch, pitch, rate);
            headYaw = Mathf.MoveTowards(headYaw, yaw, rate);
            headRoll = Mathf.MoveTowards(headRoll, roll, rate);
            float nod = nodClock >= 0f ? Mathf.Sin(nodClock * Mathf.PI) * 4f : 0f;
            Offset(chest, new Vector3(0f, headYaw * (gaze == "theatre" ? 0.16f : 0.05f), 0f));
            Offset(head, new Vector3(headPitch + nod + Mathf.Sin(phase * 1.17f) *
                Mathf.Clamp(settings.headSwayDegrees, 0f, 2f) * amount, headYaw, headRoll));
        }

        private bool TryTheatreDirection(out Vector3 direction)
        {
            direction = Vector3.zero;
            if (theatreTarget == null || theatreTarget.IsChildOf(transform) || !Finite(theatreTarget.position)) return false;
            direction = Vector3.ProjectOnPlane(theatreTarget.position - head.position, Vector3.up);
            return direction.sqrMagnitude > 0.0001f;
        }

        private void ApplyReceivingPose()
        {
            if (reachWeight <= 0f) return;
            Offset(rightShoulder, new Vector3(0f, -2f * reachWeight, 0f));
            Vector3 bodyTarget = Vector3.Lerp(settings.heldRightHand, settings.finalRightHand, finalWeight);
            Vector3 target = Vector3.Lerp(settings.receiveRightHand, bodyTarget, retractWeight);
            target = hips.position + transform.rotation * (target * bodyHeight);
            Vector3 relaxed = hips.position + transform.rotation * (settings.rightRestHand * bodyHeight);
            Vector3 elbow = hips.position + transform.rotation * (new Vector3(0.21f, 0.12f, 0.10f) * bodyHeight);
            // Clip mode: solve the whole reach within the arm's length and fade it in from the clip's arm.
            var rightClip = clipMotion != null ? new NpcClipMotion.ChainPose(rightArm.Upper, rightArm.Lower, rightArm.End) : default;
            Vector3 rightContact = clipMotion != null ? clipMotion.Reachable(rightArm.Upper.position, target, rightArm.Reach) :
                Vector3.Lerp(relaxed, target, reachWeight);
            rightArm.Solve(rightContact, elbow, transform.right);
            float contactTolerance = bodyHeight * 0.02f;
            float rightError = Vector3.Distance(rightArm.End.position, rightContact);
            if (reachWeight >= 1f && rightError > contactTolerance)
            {
                Fail($"right hand target miss in {State}: error {rightError:F4} m exceeds {contactTolerance:F4} m; " +
                    $"target distance {Vector3.Distance(rightArm.Upper.position, rightContact):F4} m, arm reach {rightArm.Reach:F4} m");
                return;
            }
            float halfWidth = letterWorldSize.x * 0.5f;
            Vector3 approximateCenter = rightArm.PalmPosition - transform.right * halfWidth;
            // The cube's broad reading side is -Z. Keep its top upright and that side facing the face,
            // independent of forearm twist; the right hand remains on the actor's right edge.
            Vector3 awayFromFace = approximateCenter - head.position;
            Quaternion paperRotation = Quaternion.LookRotation(awayFromFace, transform.up) * Quaternion.Euler(settings.letterEuler);
            Quaternion wrist = Quaternion.Slerp(rightArm.HandRotation(transform, Vector3.down, Vector3.left),
                rightArm.HandRotation(transform, Quaternion.Inverse(transform.rotation) * (paperRotation * Vector3.left),
                    Quaternion.Inverse(transform.rotation) * (paperRotation * Vector3.back)), clipMotion != null ? 1f : reachWeight);
            rightArm.PoseHand(wrist * Quaternion.Euler(settings.rightWristEuler));
            rightClip.Blend(reachWeight);
            clipMotion?.AlignIndexToMiddle(false, reachWeight);
            if (!letterShown) return;
            float padding = letterWorldSize.z * 0.5f + Mathf.Clamp(settings.letterPalmGap, 0f, 0.02f);
            // Palms face inward toward the reading side, with thumbs above the paper edges.
            // Place the paper in front of that side of the palms, rather than behind the hands.
            for (int i = 0; i < 2; i++)
            {
                Vector3 estimate = LetterCenter(paperRotation, halfWidth, padding);
                paperRotation = Quaternion.LookRotation(estimate - head.position, transform.up) * Quaternion.Euler(settings.letterEuler);
            }
            bool reveal = !letterAttached;
            if (reveal)
            {
                letter.transform.SetParent(rightArm.End, true);
                letterAttached = true;
            }
            Vector3 center = LetterCenter(paperRotation, halfWidth, padding);
            letter.transform.SetPositionAndRotation(center, paperRotation * letterModelRotation);
            letter.transform.position -= letter.transform.TransformVector(letterLocalCenter);
            if (reveal) letter.SetActive(true);
            if (supportWeight <= 0f) return;
            Offset(leftShoulder, new Vector3(0f, 2f * supportWeight, 0f));
            Vector3 paperNormal = paperRotation * Vector3.back;
            Vector3 leftOffset = paperRotation *
                (Vector3.left * halfWidth + settings.letterLeftContactOffset);
            // Depth tuning may pull the hand away, but must not push it through the paper.
            leftOffset -= paperNormal * Mathf.Max(0f, Vector3.Dot(leftOffset, paperNormal));
            Vector3 leftContact = center + leftOffset;
            Vector3 leftRest = hips.position + transform.rotation * (settings.leftRestHand * bodyHeight);
            Vector3 leftElbow = hips.position + transform.rotation * (new Vector3(-0.21f, 0.12f, 0.08f) * bodyHeight);
            if (badgeRequested)
            {
                ApplyBadgePose(leftElbow);
                return;
            }
            float leftWeight = clipMotion != null ? 1f : supportWeight;
            var leftClip = clipMotion != null ? new NpcClipMotion.ChainPose(leftArm.Upper, leftArm.Lower, leftArm.End) : default;
            Quaternion leftWrist = Quaternion.Slerp(leftArm.HandRotation(transform, Vector3.down, Vector3.right),
                leftArm.HandRotation(transform, Quaternion.Inverse(transform.rotation) * (paperRotation * Vector3.right),
                    Quaternion.Inverse(transform.rotation) * (paperRotation * Vector3.back)), leftWeight) * Quaternion.Euler(settings.leftWristEuler);
            // Palm placement depends on wrist orientation. Each iteration starts from the natural
            // limb frame and uses the previous result's palm offset, rather than treating the wrist as the palm.
            for (int i = 0; i < 4; i++)
            {
                Vector3 wristTarget = leftContact - paperNormal * leftArm.PalmFrontOffset(paperNormal, padding) -
                    (leftArm.PalmPosition - leftArm.End.position);
                leftArm.Solve(Vector3.Lerp(leftRest, wristTarget, leftWeight), leftElbow, -transform.right);
                leftArm.PoseHand(leftWrist);
            }
            leftClip.Blend(supportWeight);
            clipMotion?.AlignIndexToMiddle(true, supportWeight);
            Vector3 palmContact = leftArm.PalmPosition + paperNormal * leftArm.PalmFrontOffset(paperNormal, padding);
            float leftError = Vector3.Distance(palmContact, leftContact);
            if (supportWeight >= 1f && leftError > contactTolerance)
                Fail($"left hand support miss in {State}: error {leftError:F4} m exceeds {contactTolerance:F4} m; " +
                    $"target distance {Vector3.Distance(leftArm.Upper.position, leftContact):F4} m, arm reach {leftArm.Reach:F4} m");
        }

        private void ApplyBadgePose(Vector3 elbow)
        {
            badgePresentationStable = false;
            float reach = Smooth(badgeClock, BadgeReachSeconds);
            float turn = Smooth(badgeClock - BadgeReachSeconds - BadgeRevealHoldSeconds, BadgeTurnSeconds);
            float offer = Smooth(badgeClock - BadgeReachSeconds - BadgeRevealHoldSeconds - BadgeTurnSeconds, BadgeOfferSeconds);
            Quaternion paperRotation = letter.transform.rotation * Quaternion.Inverse(letterModelRotation);
            Vector3 pickup = letter.transform.TransformPoint(letterLocalCenter) + paperRotation * Vector3.up * (bodyHeight * .055f);
            Vector3 held = hips.position + transform.rotation *
                ((new Vector3(-.12f, .25f, 0f) + badgeOfferDirection * .34f) * bodyHeight);
            if (stationaryDeparture)
                held = Vector3.Lerp(held, hips.position + transform.rotation * (new Vector3(-.12f, .22f, .14f) * bodyHeight),
                    Smooth(stationaryDepartureClock, .65f));
            // Keep a bend in the elbow instead of trying to reach the player's actual position.
            held = leftArm.Upper.position + Vector3.ClampMagnitude(held - leftArm.Upper.position, leftArm.Reach * .92f);
            Vector3 contact = Vector3.Lerp(Vector3.Lerp(transform.TransformPoint(badgeStartPalm), pickup, reach), held, offer);
            Quaternion pickupWrist = leftArm.HandRotation(transform,
                Quaternion.Inverse(transform.rotation) * (paperRotation * Vector3.right),
                Quaternion.Inverse(transform.rotation) * (paperRotation * Vector3.back)) * Quaternion.Euler(settings.leftWristEuler);
            Quaternion palmUp = leftArm.HandRotation(transform, badgeOfferDirection, Vector3.up);
            Quaternion rotation = Quaternion.Slerp(Quaternion.Slerp(transform.rotation * badgeStartWrist, pickupWrist, reach), palmUp, turn);
            for (int i = 0; i < 4; i++)
            {
                leftArm.Solve(contact - (leftArm.PalmPosition - leftArm.End.position), elbow, -transform.right);
                leftArm.PoseHand(rotation, 180f);
            }
            if (badgeClock < BadgeReachSeconds) return;
            if (Vector3.Distance(leftArm.PalmPosition, contact) > bodyHeight * .025f)
            {
                Fail("the rose badge's pickup or presentation position is outside the left hand's reach");
                return;
            }
            bool reveal = !badgeAttached;
            if (reveal)
            {
                heldBadge.transform.SetParent(leftArm.End, true);
                badgeAttached = true;
            }
            Quaternion palmFrame = leftArm.HandFrame;
            Vector3 palmNormal = palmFrame * Vector3.up;
            heldBadge.transform.rotation = palmFrame * badgeModelRotation;
            // Compensate for the prop's pivot and thickness, placing its lowest surface on the hand.
            float lowest = float.PositiveInfinity;
            foreach (Vector3 corner in badgeBoundsCorners)
                lowest = Mathf.Min(lowest, Vector3.Dot(heldBadge.transform.TransformVector(corner - badgeLocalCenter), palmNormal));
            Vector3 surface = leftArm.PalmPosition + palmNormal * leftArm.PalmFrontOffset(palmNormal, .003f);
            heldBadge.transform.position = surface - palmNormal * lowest - heldBadge.transform.TransformVector(badgeLocalCenter) +
                palmFrame * badgePalmOffset;
            if (reveal) heldBadge.SetActive(true);
            badgePresentationStable = offer >= 1f && Vector3.Dot(palmNormal, transform.up) >= .98f;
        }

        private Vector3 LetterCenter(Quaternion paperRotation, float halfWidth, float padding)
        {
            Vector3 normal = paperRotation * Vector3.back;
            Vector3 offset = paperRotation * (settings.letterRightContactOffset - Vector3.right * halfWidth);
            offset -= normal * Mathf.Min(0f, Vector3.Dot(offset, normal));
            return rightArm.PalmPosition + offset +
                normal * rightArm.PalmFrontOffset(normal, padding) + rightArm.HandFrame * letterPalmOffset;
        }

        private void PoseArm(Limb arm, Vector3 handOffset, float side, Vector3 wristEuler)
        {
            Vector3 target = hips.position + transform.rotation * (handOffset * bodyHeight);
            Vector3 elbow = hips.position + transform.rotation * (new Vector3(side * 0.16f, 0.16f, -0.07f) * bodyHeight);
            arm.Solve(target, elbow, transform.right * side);
            arm.PoseHand(arm.HandRotation(transform, Vector3.down, Vector3.left * side) * Quaternion.Euler(wristEuler));
        }

        private void Offset(Transform bone, Vector3 euler) => bone.rotation = transform.rotation *
            Quaternion.Euler(euler) * Quaternion.Inverse(transform.rotation) * bone.rotation;

        public void Release() => ReleaseAs(PoseState.Ready);

        private void RestoreLetter()
        {
            letter.SetActive(false);
            letter.transform.SetParent(letterOriginalParent, false);
            letter.transform.localPosition = letterOriginalPosition;
            letter.transform.localRotation = letterOriginalRotation;
            letter.transform.localScale = letterOriginalScale;
            letterShown = letterAttached = false;
        }

        private void ReleaseAs(PoseState next)
        {
            if (controlling)
            {
                controlling = false;
                // A clip-driven NPC goes straight back to its Animator pose.
                if (clipMotion == null) RestoreBones();
                transform.SetPositionAndRotation(originalPosition, originalRotation);
                clipMotion?.EndControl();
                if (animator != null) animator.enabled = animatorWasEnabled;
                if (letter != null)
                {
                    letter.SetActive(false);
                    letter.transform.SetParent(letterOriginalParent, false);
                    letter.transform.localPosition = letterOriginalPosition;
                    letter.transform.localRotation = letterOriginalRotation;
                    letter.transform.localScale = letterOriginalScale;
                    letter.SetActive(letterOriginalActive);
                }
                if (smile != null) smile.SetActive(smileOriginalActive);
            }
            letterShown = letterAttached = false;
            if (heldBadge != null)
            {
                heldBadge.SetActive(false);
                heldBadge.transform.SetParent(badgeOriginalParent, false);
                heldBadge.transform.localPosition = badgeOriginalPosition;
                heldBadge.transform.localRotation = badgeOriginalRotation;
                heldBadge.transform.localScale = badgeOriginalScale;
                heldBadge.SetActive(badgeOriginalActive);
            }
            heldBadge = null;
            badgeRequested = badgeAttached = false;
            badgePresentationStable = false;
            badgeBoundsCorners.Clear();
            badgeClock = 0f;
            stationaryDeparture = authoredStationaryRoute = stationaryApproach = false;
            holdAfterTurn = false;
            stationaryDepartureClock = 0f;
            State = next;
            enclosingBuildingVolumes.Clear();
        }

        private void Fail(string reason)
        {
            ReleaseAs(PoseState.Unavailable);
            Reject(reason);
        }

        private bool Reject(string reason)
        {
            State = PoseState.Unavailable;
            Debug.LogWarning("NPC interaction animation unavailable: " + reason +
                ". Check the interaction controller's initialization fallback; interrupted attempts are cancelled and can be retried.", this);
            return false;
        }

        private void RestoreBones()
        {
            foreach (BonePose pose in bones) if (pose.Bone != null) pose.Bone.localRotation = pose.Rotation;
            if (hips != null) hips.localPosition = hipsLocalPosition;
        }

        private bool RigAlive()
        {
            if (hips == null || bones.Count == 0) return false;
            foreach (BonePose pose in bones) if (pose.Bone == null) return false;
            return true;
        }

        private void OnDisable() { if (controlling) ReleaseAs(PoseState.Interrupted); }
        private void OnDestroy() => Release();

        private Transform Bone(HumanBodyBones id, string fallback)
        {
            return boneBindings.Resolve(transform, id, fallback, animator);
        }

        private Limb CreateLimb(HumanBodyBones upperId, string upperName, HumanBodyBones lowerId,
            string lowerName, HumanBodyBones endId, string endName, Vector3 restBend)
        {
            Transform upper = Bone(upperId, upperName), lower = Bone(lowerId, lowerName), end = Bone(endId, endName);
            if (upper == null || lower == null || end == null || !lower.IsChildOf(upper) || !end.IsChildOf(lower) ||
                Vector3.Distance(upper.position, lower.position) < 0.001f || Vector3.Distance(lower.position, end.position) < 0.001f)
                return null;
            return new Limb(upper, lower, end, transform.TransformDirection(restBend));
        }

        private static bool Finite(Vector3 value) => !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
            !float.IsNaN(value.y) && !float.IsInfinity(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.z);

        private static bool UniformScale(Transform target)
        {
            Vector3 s = target.lossyScale;
            float largest = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            return s.x > 0f && s.y > 0f && s.z > 0f && largest > 0.0001f &&
                Mathf.Abs(s.x - s.y) < largest * 0.01f && Mathf.Abs(s.x - s.z) < largest * 0.01f;
        }

        private readonly struct FootPose
        {
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public FootPose(Vector3 position, Quaternion rotation) { Position = position; Rotation = rotation; }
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
            public Vector3 FootOffset { get; private set; }
            public Quaternion FootRotation { get; private set; }
            public float FootClearance { get; private set; }
            private readonly float upperLength, lowerLength;
            private Vector3 lowerHingeAxis;
            private readonly Quaternion upperRestRotation, lowerRestRotation, endRestRotation;
            private Vector3 footForward;
            private Quaternion handBasisInverse;
            private Vector3 palmLocalPosition;
            private float handSurfaceRadius;
            private readonly List<Vector3> handPoints = new List<Vector3>();
            public Vector3 PalmPosition => End.TransformPoint(palmLocalPosition);
            public Quaternion HandFrame => End.rotation * Quaternion.Inverse(handBasisInverse);

            public Limb(Transform upper, Transform lower, Transform end, Vector3 restBend)
            {
                Upper = upper; Lower = lower; End = end;
                upperRestRotation = upper.localRotation;
                lowerRestRotation = lower.localRotation;
                endRestRotation = end.localRotation;
                upperLength = Vector3.Distance(upper.position, lower.position);
                lowerLength = Vector3.Distance(lower.position, end.position);
                Vector3 upperDirection = (lower.position - upper.position).normalized;
                Vector3 lowerDirection = (end.position - lower.position).normalized;
                Vector3 hinge = Vector3.Cross(upperDirection, lowerDirection);
                if (hinge.sqrMagnitude < 0.000001f) hinge = Vector3.Cross(upperDirection, restBend);
                lowerHingeAxis = lower.InverseTransformDirection(hinge.normalized);
            }

            /// <summary>Bends this limb about <paramref name="lowerAxis"/>, an axis in the lower bone's local frame,
            /// instead of the hinge captured from its rest pose. A zero axis keeps the captured hinge.</summary>
            public void SetHinge(Vector3 lowerAxis)
            {
                if (lowerAxis.sqrMagnitude > 0.000001f) lowerHingeAxis = lowerAxis.normalized;
            }

            public void CaptureFootFrame(Transform actor, Transform toes)
            {
                FootOffset = Quaternion.Inverse(actor.rotation) * (End.position - actor.position);
                FootRotation = Quaternion.Inverse(actor.rotation) * End.rotation;
                Vector3 toeDirection = toes != null ? toes.position - End.position : actor.forward;
                FootClearance = toes != null ? Mathf.Max(0f, Vector3.Dot(End.position - toes.position, actor.up)) : 0.05f;
                toeDirection = Vector3.ProjectOnPlane(toeDirection, actor.up);
                footForward = toeDirection.sqrMagnitude > 0.000001f
                    ? Quaternion.Inverse(End.rotation) * toeDirection.normalized : Vector3.forward;
            }

            public void CaptureHandFrame(Transform actor, Transform finger, Transform knuckle, float height)
            {
                Vector3 fingerWorld = finger != null ? finger.position - End.position : End.position - Lower.position;
                Vector3 palmWorld = Vector3.ProjectOnPlane(-actor.up, fingerWorld);
                if (palmWorld.sqrMagnitude < 0.001f) palmWorld = Vector3.ProjectOnPlane(actor.forward, fingerWorld);
                handBasisInverse = Quaternion.Inverse(Quaternion.LookRotation(
                    End.InverseTransformDirection(fingerWorld.normalized), End.InverseTransformDirection(palmWorld.normalized)));
                Vector3 palm = knuckle != null ? Vector3.Lerp(End.position, knuckle.position, 0.55f) :
                    End.position + fingerWorld * 0.3f;
                palmLocalPosition = End.InverseTransformPoint(palm);
                handSurfaceRadius = height * 0.014f;
                handPoints.Clear();
                // Finger joints plus a small flesh radius keep the paper beyond the whole hand,
                // including the thumb, without reading mesh data in a Player.
                foreach (Transform point in End.GetComponentsInChildren<Transform>(true))
                    handPoints.Add(End.InverseTransformPoint(point.position));
            }

            public float PalmFrontOffset(Vector3 normal, float padding)
            {
                float front = 0f;
                Vector3 palm = PalmPosition;
                foreach (Vector3 point in handPoints)
                    front = Mathf.Max(front, Vector3.Dot(End.TransformPoint(point) - palm, normal));
                return front + handSurfaceRadius + padding;
            }

            public Quaternion HandRotation(Transform actor, Vector3 fingers, Vector3 palm)
                => actor.rotation * Quaternion.LookRotation(fingers, palm) * handBasisInverse;

            public void PoseHand(Quaternion desired, float wristDegrees = 45f)
            {
                Vector3 forearm = (End.position - Lower.position).normalized;
                Quaternion basis = Quaternion.Inverse(handBasisInverse);
                Vector3 current = Vector3.ProjectOnPlane(End.rotation * (basis * Vector3.up), forearm);
                Vector3 wanted = Vector3.ProjectOnPlane(desired * (basis * Vector3.up), forearm);
                if (current.sqrMagnitude > 0.000001f && wanted.sqrMagnitude > 0.000001f)
                    Lower.rotation = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(current, wanted, forearm), -90f, 90f), forearm) * Lower.rotation;
                End.rotation = Quaternion.RotateTowards(End.rotation, desired, wristDegrees);
            }

            public float DropForBend(float radians)
            {
                float reach = Mathf.Sqrt(upperLength * upperLength + lowerLength * lowerLength +
                    2f * upperLength * lowerLength * Mathf.Cos(radians));
                return Mathf.Max(0f, Vector3.Distance(Upper.position, End.position) - reach);
            }

            public float RequiredDrop(Vector3 foot)
            {
                Vector3 delta = Upper.position - foot;
                float horizontal = Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude;
                float reach = Reach * 0.997f;
                if (horizontal >= reach * reach) return Reach;
                return Mathf.Max(0f, delta.y - Mathf.Sqrt(reach * reach - horizontal));
            }

            public void SolveFoot(FootPose foot)
            {
                Vector3 forward = foot.Rotation * footForward;
                Solve(foot.Position, Upper.position + forward * Reach, forward);
                End.rotation = foot.Rotation;
            }

            public void Solve(Vector3 target, Vector3 hint, Vector3 fallback)
            {
                // PoseHand twists the forearm. A second solve in the same frame must use the
                // captured hinge frame, while keeping the current shoulder/body pose.
                Upper.localRotation = upperRestRotation;
                Lower.localRotation = lowerRestRotation;
                End.localRotation = endRestRotation;
                Vector3 start = Upper.position;
                Vector3 delta = target - start;
                if (delta.sqrMagnitude < 0.000001f) return;
                Vector3 direction = delta.normalized;
                float epsilon = Reach * 0.0001f;
                float length = Mathf.Clamp(delta.magnitude, Mathf.Abs(upperLength - lowerLength) + epsilon, Reach - epsilon);
                Vector3 bend = Vector3.ProjectOnPlane(hint - start, direction);
                if (bend.sqrMagnitude < 0.000001f) bend = Vector3.ProjectOnPlane(fallback, direction);
                if (bend.sqrMagnitude < 0.000001f) bend = Vector3.Cross(direction, Vector3.right);
                if (bend.sqrMagnitude < 0.000001f) bend = Vector3.Cross(direction, Vector3.up);
                float desired = Mathf.Acos(Mathf.Clamp((length * length - upperLength * upperLength - lowerLength * lowerLength) /
                    (2f * upperLength * lowerLength), -1f, 1f)) * Mathf.Rad2Deg;
                float current = Vector3.Angle(Lower.position - start, End.position - Lower.position);
                Lower.rotation = Quaternion.AngleAxis(desired - current, Lower.TransformDirection(lowerHingeAxis)) * Lower.rotation;
                Upper.rotation = Quaternion.FromToRotation(End.position - start, direction) * Upper.rotation;
                Vector3 currentPole = Vector3.ProjectOnPlane(Lower.position - start, direction);
                if (currentPole.sqrMagnitude > 0.000001f)
                    Upper.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(currentPole, bend, direction), direction) * Upper.rotation;
            }
        }
    }

    /// <summary>Semantic rig mapping shared by NPC presentation and procedural animation.</summary>
    [Serializable]
    public sealed class NpcBoneBindings
    {
        [Serializable]
        public struct Binding
        {
            public HumanBodyBones bone;
            public Transform target;
        }

        [Tooltip("Optional overrides for custom rigs. Targets must belong to this NPC. Leave empty to use its Humanoid Avatar or bone names.")]
        [SerializeField] private Binding[] overrides = Array.Empty<Binding>();

        public Transform Resolve(Transform root, HumanBodyBones bone, string legacyName = null, Animator animator = null)
        {
            if (root == null || bone < HumanBodyBones.Hips || bone >= HumanBodyBones.LastBone) return null;
            Transform mapped = null;
            bool hasOverride = false;
            foreach (Binding binding in overrides ?? Array.Empty<Binding>())
            {
                if (binding.bone != bone) continue;
                // An invalid or duplicate explicit mapping must not drive an unrelated transform.
                if (hasOverride) return null;
                hasOverride = true;
                mapped = binding.target;
            }
            if (hasOverride) return BelongsTo(mapped, root) ? mapped : null;

            if (animator == null)
            {
                Animator[] animators = root.GetComponentsInChildren<Animator>(true);
                if (animators.Length == 1) animator = animators[0];
            }
            if (animator != null && animator.transform.IsChildOf(root) && animator.avatar != null &&
                animator.avatar.isValid && animator.isHuman)
            {
                mapped = animator.GetBoneTransform(bone);
                if (BelongsTo(mapped, root)) return mapped;
            }

            // Prefer actual skin bones; a mesh or accessory called Head is not a head joint.
            var candidates = new HashSet<Transform>();
            foreach (SkinnedMeshRenderer skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (Transform candidate in skin.bones)
                {
                    if (!BelongsTo(candidate, root)) continue;
                    // Unweighted joints (for example clavicles) may only occur as ancestors.
                    for (Transform joint = candidate; joint != root; joint = joint.parent) candidates.Add(joint);
                }
            if (candidates.Count == 0)
                foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
                    if (BelongsTo(candidate, root) && candidate.GetComponent<Renderer>() == null) candidates.Add(candidate);

            string semanticName = Normalize(bone.ToString());
            string fallback = Normalize(legacyName);
            string[] aliases = Aliases(bone);
            Transform match = null;
            foreach (Transform candidate in candidates)
            {
                string name = Normalize(candidate.name);
                if (name != semanticName && (fallback.Length == 0 || name != fallback) &&
                    Array.IndexOf(aliases, name) < 0) continue;
                // Ambiguous names require an explicit mapping, never hierarchy-order guessing.
                if (match != null) return null;
                match = candidate;
            }
            return match;
        }

        private static bool BelongsTo(Transform bone, Transform root) =>
            bone != null && bone != root && bone.IsChildOf(root);

        private static string Normalize(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            int separator = Math.Max(name.LastIndexOf(':'), name.LastIndexOf('|'));
            if (separator >= 0) name = name.Substring(separator + 1);
            if (name.StartsWith("mixamorig", StringComparison.OrdinalIgnoreCase)) name = name.Substring(9);
            var result = new System.Text.StringBuilder(name.Length);
            foreach (char character in name)
                if (char.IsLetterOrDigit(character)) result.Append(char.ToLowerInvariant(character));
            return result.ToString();
        }

        private static string[] Aliases(HumanBodyBones bone)
        {
            switch (bone)
            {
                case HumanBodyBones.Hips: return new[] { "pelvis" };
                case HumanBodyBones.Spine: return new[] { "spine01" };
                case HumanBodyBones.Chest: return new[] { "spine02" };
                case HumanBodyBones.UpperChest: return new[] { "spine03" };
                case HumanBodyBones.LeftShoulder: return new[] { "claviclel", "lclavicle" };
                case HumanBodyBones.RightShoulder: return new[] { "clavicler", "rclavicle" };
                case HumanBodyBones.LeftUpperArm: return new[] { "upperarml", "leftarm", "shoulderl" };
                case HumanBodyBones.RightUpperArm: return new[] { "upperarmr", "rightarm", "shoulderr" };
                case HumanBodyBones.LeftLowerArm: return new[] { "lowerarml", "leftforearm", "elbowl" };
                case HumanBodyBones.RightLowerArm: return new[] { "lowerarmr", "rightforearm", "elbowr" };
                case HumanBodyBones.LeftHand: return new[] { "handl", "wristl" };
                case HumanBodyBones.RightHand: return new[] { "handr", "wristr" };
                case HumanBodyBones.LeftUpperLeg: return new[] { "thighl", "upperlegl", "leftupleg" };
                case HumanBodyBones.RightUpperLeg: return new[] { "thighr", "upperlegr", "rightupleg" };
                case HumanBodyBones.LeftLowerLeg: return new[] { "calfl", "lowerlegl", "leftleg" };
                case HumanBodyBones.RightLowerLeg: return new[] { "calfr", "lowerlegr", "rightleg" };
                case HumanBodyBones.LeftFoot: return new[] { "footl", "anklel" };
                case HumanBodyBones.RightFoot: return new[] { "footr", "ankler" };
                case HumanBodyBones.LeftToes: return new[] { "toesl", "lefttoebase" };
                case HumanBodyBones.RightToes: return new[] { "toesr", "righttoebase" };
                case HumanBodyBones.LeftIndexProximal: return new[] { "index01l", "leftindex1", "indexfinger01l" };
                case HumanBodyBones.RightIndexProximal: return new[] { "index01r", "rightindex1", "indexfinger01r" };
                case HumanBodyBones.LeftIndexDistal: return new[] { "index03l", "leftindex3", "indexfinger03l" };
                case HumanBodyBones.RightIndexDistal: return new[] { "index03r", "rightindex3", "indexfinger03r" };
                default: return Array.Empty<string>();
            }
        }
    }
}
