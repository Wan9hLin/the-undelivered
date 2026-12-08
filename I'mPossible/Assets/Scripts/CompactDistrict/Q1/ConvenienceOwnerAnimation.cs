using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.CompactDistrict.Q1
{
    /// <summary>Short doorway walk and relaxed conversation pose for the bound shop owner.</summary>
    [DisallowMultipleComponent]
    public sealed class ConvenienceOwnerAnimation : MonoBehaviour
    {
        [Serializable]
        public sealed class Settings
        {
            [Header("Entrance route (metres)")]
            [Range(0.2f, 2f)] public float insideDistance = 0.65f;
            [Range(-0.5f, 0.5f)] public float doorwaySideOffset;
            [Header("Short walk")]
            [Range(0.2f, 1.2f)] public float walkSpeed = 0.65f;
            [Range(0.1f, 0.35f)] public float stepAdvance = 0.22f;
            [Range(0.01f, 0.12f)] public float footLift = 0.055f;
            [Range(0.2f, 1f)] public float settleSeconds = 0.42f;
            [Range(15f, 360f)] public float turnDegreesPerSecond = 150f;
            [Range(0f, 15f)] public float standingKneeDegrees = 8f;
            [Header("Relaxed hands: offsets from pelvis, as fractions of body height")]
            public Vector3 leftRestHand = new Vector3(-0.145f, -0.05f, 0.025f);
            public Vector3 rightRestHand = new Vector3(0.145f, -0.05f, 0.025f);
            public Vector3 leftWristEuler;
            public Vector3 rightWristEuler;
            [Range(0f, 0.05f)] public float walkingHandSwing = 0.025f;
            [Header("Conversation movement")]
            [Range(0f, 2f)] public float bodySwayDegrees = 0.7f;
            [Range(0f, 2f)] public float headSwayDegrees = 0.4f;
            [Range(2f, 10f)] public float swayPeriodSeconds = 5.2f;
        }

        public enum PoseState { Ready, Exiting, Settling, Talking, OutsideIdle, Interrupted, Unavailable,
            ReturnTurning, Returning, ReturnSettling, Returned }
        public PoseState State { get; private set; }
        public bool IsEntering => controlling && (State == PoseState.Exiting || State == PoseState.Settling);
        public bool IsUnavailable => State == PoseState.Unavailable;
        public bool WasInterrupted => State == PoseState.Interrupted;
        public bool IsControlling => controlling;
        public bool HasReturnedInside => controlling && State == PoseState.Returned;
        public float ReturnTimeoutSeconds => duration + returnTurnSeconds +
            Mathf.Clamp(settings.settleSeconds, 0.2f, 1f) + 3f;
        public float RootGroundClearance => configured
            ? Mathf.Max(leftLeg.FootClearance - leftLeg.FootOffset.y, rightLeg.FootClearance - rightLeg.FootOffset.y) : 0f;

        private Behaviour owner;
        private Transform player, hips, spine, chest, head;
        private Animator animator;
        private RuntimeAnimatorController ownedController;
        // Set when the actor has an NpcClipMotion and an Animator controller: the Animator's idle and walk clips then
        // pose the body and this script keeps the route, turns and timing.
        private NpcClipMotion clipMotion;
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
        private Quaternion walkEndRotation, returnTurnStart, returnTurnTarget;
        private float returnTurnSeconds;
        private bool holdAfterTurn;
        // Clip mode turns at a natural pace; the procedural rate looks slow and mechanical on a clip.
        private float TurnRate => clipMotion != null ? clipMotion.TurnDegreesPerSecond : Mathf.Clamp(settings.turnDegreesPerSecond, 15f, 360f);
        private FootPose returnLeftStart, returnRightStart, returnLeftGround, returnRightGround;
        private FootPose leftFoot, rightFoot, swingFrom, swingTo;
        private bool leftSwing;

        public bool Configure(Behaviour requestOwner, Transform lookTarget, Settings options)
        {
            Release();
            configured = false;
            bones.Clear();
            owner = requestOwner;
            player = lookTarget;
            settings = options ?? new Settings();
            if (owner == null || player == null) return Reject("assign the Q1 owner and player");
            if (!Finite(settings.leftRestHand) || !Finite(settings.rightRestHand) ||
                !Finite(settings.leftWristEuler) || !Finite(settings.rightWristEuler))
                return Reject("hand offsets and wrist adjustments must be finite");
            Animator[] animators = GetComponentsInChildren<Animator>(true);
            if (animators.Length > 1) return Reject("multiple Animators under the shop owner");
            animator = animators.Length == 1 ? animators[0] : null;
            if (GetComponentInChildren<Animation>(true) != null)
                return Reject("a legacy Animation component already controls this actor");
            clipMotion = NpcClipMotion.For(this, animator);
            // The rig is measured in its bind pose; a clip-driven actor may be mid-animation here.
            NpcClipMotion.SavedPose clipPose = clipMotion != null ? clipMotion.EnterBindPose() : null;
            hips = Bone(HumanBodyBones.Hips, "pelvis");
            spine = Bone(HumanBodyBones.Spine, "spine_01");
            chest = Bone(HumanBodyBones.UpperChest, "spine_03") ?? Bone(HumanBodyBones.Chest, "spine_02");
            head = Bone(HumanBodyBones.Head, "head");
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
            if (leftArm == null) missing.Add("upperarm_l -> lowerarm_l -> hand_l");
            if (rightArm == null) missing.Add("upperarm_r -> lowerarm_r -> hand_r");
            if (leftLeg == null) missing.Add("thigh_l -> calf_l -> foot_l");
            if (rightLeg == null) missing.Add("thigh_r -> calf_r -> foot_r");
            if (missing.Count != 0) return Reject("missing or invalid bones: " + string.Join(", ", missing));
            bodyHeight = Vector3.Dot(head.position - (leftLeg.End.position + rightLeg.End.position) * 0.5f, transform.up);
            if (bodyHeight < 0.1f || !UniformScale(transform))
                return Reject("the rig needs a positive upright height and uniform world scale");
            Transform[] driven = { hips, spine, chest, head, leftArm.Upper, leftArm.Lower, leftArm.End,
                rightArm.Upper, rightArm.Lower, rightArm.End, leftLeg.Upper, leftLeg.Lower, leftLeg.End,
                rightLeg.Upper, rightLeg.Lower, rightLeg.End };
            foreach (Transform bone in driven)
            {
                if (!UniformScale(bone)) return Reject("nonuniform bone scale: " + bone.name);
                bones.Add(new BonePose(bone));
            }
            hipsLocalPosition = hips.localPosition;
            rigScale = transform.lossyScale;
            leftArm.CaptureHandFrame(transform, FindNamedBone("index_03_l"));
            rightArm.CaptureHandFrame(transform, FindNamedBone("index_03_r"));
            leftLeg.CaptureFootFrame(transform, Bone(HumanBodyBones.LeftToes, "toes_l"));
            rightLeg.CaptureFootFrame(transform, Bone(HumanBodyBones.RightToes, "toes_r"));
            clipPose?.Restore();
            configured = true;
            State = PoseState.Ready;
            return true;
        }

        // Called while hidden. Position and pose are prepared before the controller shows the actor.
        public bool BeginEntrance(Vector3 start, Vector3 through, Vector3 end, Quaternion endRotation,
            Bounds closedOpening, Transform building)
        {
            Release();
            if (!configured || !enabled || owner == null || !owner.isActiveAndEnabled || player == null || !RigAlive())
                return Reject("the configured actor, component or Q1 owner is unavailable");
            if (!Finite(start) || !Finite(through) || !Finite(end) || !Finite(endRotation * Vector3.forward) ||
                Vector3.Dot(endRotation * Vector3.up, Vector3.up) < 0.98f)
                return Reject("entrance points must be finite and the standing rotation upright");
            inside = start; doorway = through; outside = end; outsideRotation = endRotation;
            walkStart = start; walkThrough = through; walkEnd = end; walkEndRotation = endRotation;
            firstLength = Vector3.Distance(inside, doorway);
            routeLength = firstLength + Vector3.Distance(doorway, outside);
            if (firstLength < 0.05f || routeLength - firstLength < 0.05f || routeLength > 6f)
                return Reject("use distinct indoor, doorway and outside points on a short route");
            Vector3 outward = Vector3.ProjectOnPlane(endRotation * Vector3.forward, Vector3.up).normalized;
            if (Vector3.Dot(inside - doorway, outward) >= -0.02f || Vector3.Dot(outside - doorway, outward) <= 0.02f)
                return Reject("the entrance must start inside the doorway and end on its outside side");
            if (!PrepareOpening(closedOpening, outward, building)) return false;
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
            PrepareWalk();
            transform.SetPositionAndRotation(inside, RouteRotation(0f));
            if (clipMotion == null) RestoreBones();
            leftFoot = FootAt(0f, leftLeg);
            rightFoot = FootAt(0f, rightLeg);
            StartStep();
            ApplyPose();
            return controlling;
        }

        public void BeginConversation()
        {
            if (controlling && State == PoseState.OutsideIdle) State = PoseState.Talking;
        }

        public void EndConversation()
        {
            if (controlling && State == PoseState.Talking) State = PoseState.OutsideIdle;
        }

        public bool BeginReturn() => BeginReturn(true);

        /// <summary>Turns toward the shop and then waits, so its closed door can open before
        /// <see cref="ContinueReturn"/> checks the route and starts the walk.</summary>
        public bool BeginReturnTurn()
        {
            if (!BeginReturn(false)) return false;
            holdAfterTurn = true;
            return true;
        }

        /// <summary>True once a turn started by <see cref="BeginReturnTurn"/> has finished.</summary>
        public bool IsTurnedForReturn => controlling && holdAfterTurn && State == PoseState.ReturnTurning && elapsed >= returnTurnSeconds;

        /// <summary>Starts the walk home after <see cref="BeginReturnTurn"/>, once the doorway is open.</summary>
        public bool ContinueReturn()
        {
            if (!controlling || !holdAfterTurn || State != PoseState.ReturnTurning) return false;
            if (!RouteClear(walkStart, walkThrough) || !RouteClear(walkThrough, walkEnd))
            {
                ReleaseAs(PoseState.Unavailable);
                return false;
            }
            holdAfterTurn = false;
            return true;
        }

        private bool BeginReturn(bool checkRoute)
        {
            if (!controlling || State != PoseState.OutsideIdle || !RigAlive()) return false;
            walkStart = transform.position;
            walkThrough = doorway;
            walkEnd = inside;
            firstLength = Vector3.Distance(walkStart, walkThrough);
            routeLength = firstLength + Vector3.Distance(walkThrough, walkEnd);
            Vector3 inward = Vector3.ProjectOnPlane(walkEnd - walkThrough, Vector3.up);
            walkEndRotation = inward.sqrMagnitude > 0.000001f ? Quaternion.LookRotation(inward) :
                outsideRotation * Quaternion.Euler(0f, 180f, 0f);
            if (checkRoute && (!RouteClear(walkStart, walkThrough) || !RouteClear(walkThrough, walkEnd)))
            {
                ReleaseAs(PoseState.Unavailable);
                return false;
            }
            holdAfterTurn = false;
            returnTurnStart = transform.rotation;
            returnTurnTarget = RouteRotation(0f);
            float turnDegrees = Quaternion.Angle(returnTurnStart, returnTurnTarget);
            returnTurnSeconds = clipMotion != null ? clipMotion.TurnSeconds(turnDegrees) :
                Mathf.Max(0.8f, turnDegrees / Mathf.Clamp(settings.turnDegreesPerSecond, 15f, 360f));
            returnLeftStart = leftFoot;
            returnRightStart = rightFoot;
            // Match the projectionist's two-step pivot instead of twisting planted feet through a half turn.
            Vector3 supportCenter = (leftFoot.Position + rightFoot.Position) * 0.5f;
            Vector3 leftLanding = supportCenter + returnTurnTarget *
                new Vector3(-Mathf.Abs(leftLeg.FootOffset.x), 0f, bodyHeight * 0.12f);
            Vector3 rightLanding = supportCenter + returnTurnTarget *
                new Vector3(Mathf.Abs(rightLeg.FootOffset.x), 0f, 0f);
            returnLeftGround = GroundFoot(leftLanding - returnTurnTarget * leftLeg.FootOffset, returnTurnTarget, leftLeg);
            returnRightGround = GroundFoot(rightLanding - returnTurnTarget * rightLeg.FootOffset, returnTurnTarget, rightLeg);
            PrepareWalk();
            State = PoseState.ReturnTurning;
            elapsed = 0f;
            return true;
        }

        private void PrepareWalk()
        {
            stepIndex = 0;
            float requested = Mathf.Clamp(settings.stepAdvance, 0.1f,
                Mathf.Min(0.35f, Mathf.Min(leftLeg.Reach, rightLeg.Reach) * 0.30f));
            stepCount = Mathf.Max(2, Mathf.CeilToInt(routeLength / requested));
            advance = Mathf.Max(0.001f, routeLength / stepCount);
            float speed = Mathf.Clamp(settings.walkSpeed, 0.2f, 1.2f);
            duration = clipMotion != null ? clipMotion.PlanWalk(routeLength, speed) : Mathf.Max(0.05f, routeLength / speed);
        }

        private void AdvanceReturnTurn()
        {
            float turning = Mathf.Clamp01(elapsed / returnTurnSeconds);
            transform.rotation = Quaternion.Slerp(returnTurnStart, returnTurnTarget, Mathf.SmoothStep(0f, 1f, turning));
            leftFoot = PivotFoot(returnLeftStart, returnLeftGround, turning * 2f);
            rightFoot = PivotFoot(returnRightStart, returnRightGround, turning * 2f - 1f);
            // After BeginReturnTurn, stand facing the shop until ContinueReturn.
            if (turning < 1f || holdAfterTurn) return;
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

        private void LateUpdate()
        {
            if (CompactDistrictDemoController.PausedFor(this)) return;
            if (!controlling) return;
            if (owner == null || !owner.isActiveAndEnabled || player == null || !RigAlive())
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
            if ((transform.position - lastRootPosition).sqrMagnitude > 0.000001f ||
                Quaternion.Angle(transform.rotation, lastRootRotation) > 0.1f ||
                (transform.lossyScale - rigScale).sqrMagnitude > 0.000001f ||
                clipMotion == null && (hips.localPosition - lastHipsLocalPosition).sqrMagnitude > 0.000001f)
            {
                Fail("another writer changed the root, rig scale or pelvis");
                return;
            }
            // In clip mode the Animator (and CharacterGrounding on the pelvis) rewrite the bones every frame.
            if (clipMotion == null)
            {
                foreach (BonePose pose in bones)
                {
                    if (Quaternion.Angle(pose.Bone.localRotation, pose.LastRotation) > 0.1f)
                    {
                        Fail("another writer changed bone " + pose.Bone.name);
                        return;
                    }
                }
            }
            float delta = Mathf.Min(Time.deltaTime, 0.1f);
            clock += delta;
            elapsed += delta;
            if (State == PoseState.Exiting || State == PoseState.Returning) AdvanceWalk();
            else if (State == PoseState.Settling || State == PoseState.ReturnSettling) AdvanceSettle();
            else if (State == PoseState.ReturnTurning) AdvanceReturnTurn();
            else if (State != PoseState.Returned)
            {
                if (State == PoseState.Talking)
                {
                    Vector3 direction = Vector3.ProjectOnPlane(player.position - outside, Vector3.up);
                    if (direction.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation,
                            Quaternion.LookRotation(direction, Vector3.up), TurnRate * delta);
                }
                // Turning rotates the standing frame; breathing never moves the feet.
                leftFoot = GroundFoot(outside, transform.rotation, leftLeg);
                rightFoot = GroundFoot(outside, transform.rotation, rightLeg);
            }
            ApplyPose();
        }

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
            State = State == PoseState.ReturnSettling ? PoseState.Returned : PoseState.OutsideIdle;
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

        private bool RouteClear(Vector3 from, Vector3 to)
        {
            float radius = Mathf.Clamp(bodyHeight * 0.095f, 0.08f, 0.25f);
            Vector3 bottom = from + Vector3.up * (radius + 0.2f);
            Vector3 top = from + Vector3.up * Mathf.Max(radius + 0.2f, bodyHeight);
            foreach (Collider hit in Physics.OverlapCapsule(bottom, top, radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!IgnoreCollider(hit)) return Reject("entrance starts inside obstacle " + hit.name + "; adjust entrance/doorway anchors");
            Vector3 delta = to - from;
            foreach (RaycastHit hit in Physics.CapsuleCastAll(bottom, top, radius, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!IgnoreCollider(hit.collider)) return Reject("entrance crosses obstacle " + hit.collider.name + "; adjust entrance/doorway anchors");
            return true;
        }

        private bool PrepareOpening(Bounds opening, Vector3 outward, Transform building)
        {
            // PolygonTown wraps this shop in a solid box, including the room behind the door.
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
                // Clip mode: the Animator poses the whole body (idle, walk, steps while turning); this script only
                // places and turns the root.
                lastRootPosition = transform.position;
                lastRootRotation = transform.rotation;
                return;
            }
            RestoreBones();
            float bend = Mathf.Clamp(settings.standingKneeDegrees, 0f, 15f) * Mathf.Deg2Rad;
            float drop = Mathf.Max(leftLeg.DropForBend(bend), rightLeg.DropForBend(bend));
            drop = Mathf.Max(drop, Mathf.Max(leftLeg.RequiredDrop(leftFoot.Position), rightLeg.RequiredDrop(rightFoot.Position)));
            if (!Finite(new Vector3(drop, 0f, 0f)) || drop > Mathf.Min(leftLeg.Reach, rightLeg.Reach) * 0.2f)
            {
                Fail("foot placement exceeds leg reach; reduce step size or adjust route height");
                return;
            }
            bool walking = State == PoseState.Exiting || State == PoseState.Returning;
            float stepPhase = distance / Mathf.Max(0.01f, advance) * Mathf.PI;
            hips.position -= Vector3.up * (drop + (walking ? Mathf.Abs(Mathf.Sin(stepPhase)) * bodyHeight * 0.002f : 0f));
            leftLeg.SolveFoot(leftFoot);
            rightLeg.SolveFoot(rightFoot);
            float phase = clock * Mathf.PI * 2f / Mathf.Clamp(settings.swayPeriodSeconds, 2f, 10f);
            bool defaultIdle = State == PoseState.Ready || State == PoseState.OutsideIdle || State == PoseState.Returned;
            float conversation = defaultIdle ? 0f : State == PoseState.Talking ? 1f : 0.35f;
            float bodyAmount = Mathf.Clamp(settings.bodySwayDegrees, 0f, 2f) * conversation;
            float bodySway = Mathf.Sin(phase) * bodyAmount;
            if (walking) bodySway += Mathf.Sin(stepPhase) * 0.7f;
            Offset(spine, new Vector3(bodySway * 0.2f, 0f, bodySway));
            Offset(chest, new Vector3(Mathf.Sin(phase * 0.83f) * bodyAmount * 0.2f, -bodySway * 0.3f, 0f));
            Offset(head, new Vector3(Mathf.Sin(phase * 1.17f) *
                Mathf.Clamp(settings.headSwayDegrees, 0f, 2f) * conversation, 0f, 0f));
            if (defaultIdle) NpcBreathing.Apply(transform, spine, chest, head, clock, NpcBreathing.PhaseFromSeed(GetInstanceID()));
            float swingAmount = walking ? 1f : State == PoseState.Settling || State == PoseState.ReturnSettling
                ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Clamp(settings.settleSeconds, 0.2f, 1f))) : 0f;
            float armSwing = Mathf.Sin(stepPhase) * Mathf.Clamp(settings.walkingHandSwing, 0f, 0.05f) * swingAmount;
            PoseArm(leftArm, settings.leftRestHand - Vector3.forward * armSwing, -1f, settings.leftWristEuler);
            PoseArm(rightArm, settings.rightRestHand + Vector3.forward * armSwing, 1f, settings.rightWristEuler);
            foreach (BonePose pose in bones) pose.LastRotation = pose.Bone.localRotation;
            lastHipsLocalPosition = hips.localPosition;
            lastRootPosition = transform.position;
            lastRootRotation = transform.rotation;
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

        private void ReleaseAs(PoseState next)
        {
            if (controlling)
            {
                controlling = false;
                // A clip-driven actor goes straight back to its Animator pose.
                if (clipMotion == null) RestoreBones();
                transform.SetPositionAndRotation(originalPosition, originalRotation);
                clipMotion?.EndControl();
                if (animator != null) animator.enabled = animatorWasEnabled;
            }
            holdAfterTurn = false;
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
            Debug.LogWarning("Convenience owner animation unavailable: " + reason + ". Existing Q1 dialogue remains available.", this);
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
            if (animator != null && animator.avatar != null && animator.avatar.isValid && animator.isHuman)
            {
                Transform bone = animator.GetBoneTransform(id);
                if (bone != null && bone.IsChildOf(transform)) return bone;
            }
            return FindNamedBone(fallback);
        }

        private Transform FindNamedBone(string boneName)
        {
            foreach (Transform candidate in GetComponentsInChildren<Transform>(true))
                if (candidate.name == boneName) return candidate;
            return null;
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
            private readonly Vector3 lowerHingeAxis;
            private Vector3 footForward;
            private Quaternion handBasisInverse;

            public Limb(Transform upper, Transform lower, Transform end, Vector3 restBend)
            {
                Upper = upper; Lower = lower; End = end;
                upperLength = Vector3.Distance(upper.position, lower.position);
                lowerLength = Vector3.Distance(lower.position, end.position);
                Vector3 upperDirection = (lower.position - upper.position).normalized;
                Vector3 lowerDirection = (end.position - lower.position).normalized;
                Vector3 hinge = Vector3.Cross(upperDirection, lowerDirection);
                if (hinge.sqrMagnitude < 0.000001f) hinge = Vector3.Cross(upperDirection, restBend);
                lowerHingeAxis = lower.InverseTransformDirection(hinge.normalized);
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

            public void CaptureHandFrame(Transform actor, Transform finger)
            {
                Vector3 fingerWorld = finger != null ? finger.position - End.position : End.position - Lower.position;
                Vector3 palmWorld = Vector3.ProjectOnPlane(-actor.up, fingerWorld);
                if (palmWorld.sqrMagnitude < 0.001f) palmWorld = Vector3.ProjectOnPlane(actor.forward, fingerWorld);
                handBasisInverse = Quaternion.Inverse(Quaternion.LookRotation(
                    End.InverseTransformDirection(fingerWorld.normalized), End.InverseTransformDirection(palmWorld.normalized)));
            }

            public Quaternion HandRotation(Transform actor, Vector3 fingers, Vector3 palm)
                => actor.rotation * Quaternion.LookRotation(fingers, palm) * handBasisInverse;

            public void PoseHand(Quaternion desired)
            {
                Vector3 forearm = (End.position - Lower.position).normalized;
                Quaternion basis = Quaternion.Inverse(handBasisInverse);
                Vector3 current = Vector3.ProjectOnPlane(End.rotation * (basis * Vector3.up), forearm);
                Vector3 wanted = Vector3.ProjectOnPlane(desired * (basis * Vector3.up), forearm);
                if (current.sqrMagnitude > 0.000001f && wanted.sqrMagnitude > 0.000001f)
                    Lower.rotation = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(current, wanted, forearm), -90f, 90f), forearm) * Lower.rotation;
                End.rotation = Quaternion.RotateTowards(End.rotation, desired, 45f);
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
}
