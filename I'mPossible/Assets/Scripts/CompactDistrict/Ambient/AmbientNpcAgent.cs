using System;
using UnityEngine;

namespace ImPossible.CompactDistrict.Ambient
{
    /// <summary>One resident's independently seeded action state machine; driven only by its manager.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AmbientNpcIdle))]
    public sealed class AmbientNpcAgent : MonoBehaviour
    {
        public enum ActionState { Idle = 0, Turning = 3, Walking = 4, Settling = 5 }

        public AmbientNpcIdle pose;
        public int randomSeed = 101;
        public bool allowWalking = true;
        [Header("Activity area (metres in the initial standing frame; editable in Scene view)")]
        public Vector2 activityAreaCenter;
        public Vector2 activityAreaSize = new Vector2(4.4f, 4.4f);
        [Range(-180f, 180f)] public float activityAreaYaw;
        [Header("Runtime diagnostics")]
        [SerializeField] private ActionState currentAction;
        [SerializeField] private string lastRouteIssue;
        public ActionState CurrentAction => currentAction;
        public string LastRouteIssue => lastRouteIssue;
        public AmbientNpcManager Owner { get; private set; }
        public bool ReservesWalk => currentAction == ActionState.Turning || currentAction == ActionState.Walking;

        private System.Random random;
        private Vector3 home, originalLocalPosition, destination, heading;
        private Quaternion originalLocalRotation;
        private Quaternion homeRotation;
        private float elapsed, duration, cooldown;
        private float walkBlend, stepProgress;
        private float settleStartBlend;
        private bool leftSwing, stepStarted;
        private Vector3 leftFoot, rightFoot, swingFrom, swingTo, leftOffset, rightOffset;
        private Vector3 settleLeft, settleRight;
        private readonly RaycastHit[] groundHits = new RaycastHit[32];
        private readonly RaycastHit[] sweepHits = new RaycastHit[32];
        private readonly Collider[] overlaps = new Collider[32];
        private int lastTickFrame = -1;

        public Vector3 ActivityAreaOrigin => Application.isPlaying && Owner != null ? home : transform.position;
        public Quaternion ActivityAreaRotation =>
            (Application.isPlaying && Owner != null ? homeRotation : Quaternion.Euler(0f, transform.eulerAngles.y, 0f)) *
            Quaternion.Euler(0f, activityAreaYaw, 0f);
        public Matrix4x4 ActivityAreaMatrix => Matrix4x4.TRS(ActivityAreaOrigin, ActivityAreaRotation, Vector3.one);

        public bool ContainsInActivityArea(Vector3 worldPosition, float inset = 0f)
        {
            Vector3 local = Quaternion.Inverse(ActivityAreaRotation) * (worldPosition - ActivityAreaOrigin);
            Vector2 half = activityAreaSize * 0.5f - Vector2.one * Mathf.Max(0f, inset);
            return half.x >= 0f && half.y >= 0f &&
                Mathf.Abs(local.x - activityAreaCenter.x) <= half.x &&
                Mathf.Abs(local.z - activityAreaCenter.y) <= half.y;
        }

        internal bool Attach(AmbientNpcManager manager)
        {
            if (Owner != null) return Owner == manager;
            if (pose == null) pose = GetComponent<AmbientNpcIdle>();
            if (pose == null || !pose.isActiveAndEnabled || !pose.TryAcquireMotion(this)) return false;
            Owner = manager;
            random = new System.Random(randomSeed);
            home = transform.position;
            homeRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            originalLocalPosition = transform.localPosition;
            originalLocalRotation = transform.localRotation;
            cooldown = 0f;
            lastRouteIssue = null;
            walkBlend = 0f;
            SetState(ActionState.Idle, Sample(manager.settings.idleSeconds));
            pose.TryGetFeet(out leftFoot, out rightFoot);
            leftOffset = transform.InverseTransformPoint(leftFoot);
            rightOffset = transform.InverseTransformPoint(rightFoot);
            return true;
        }

        internal void Tick(AmbientNpcManager manager, float delta)
        {
            if (Owner != manager || lastTickFrame == Time.frameCount) return;
            lastTickFrame = Time.frameCount;
            if (pose == null || !pose.isActiveAndEnabled || !pose.TryAcquireMotion(this))
            { Detach(manager); return; }
            // Bound hitch advancement: don't jump a path segment after an Editor stall.
            delta = Mathf.Min(delta, 0.1f);
            elapsed += delta;
            cooldown = Mathf.Max(0f, cooldown - delta);
            var settings = manager.settings;
            switch (currentAction)
            {
                case ActionState.Idle:
                    if (elapsed >= duration) ChooseAction();
                    break;
                case ActionState.Turning:
                    if (!SegmentSafe(transform.position, destination)) { StopWalk(); break; }
                    Quaternion facing = Quaternion.LookRotation(heading, Vector3.up);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, facing,
                        Mathf.Clamp(settings.turnDegreesPerSecond, 30f, 360f) * delta);
                    if (Quaternion.Angle(transform.rotation, facing) < 0.5f)
                    {
                        SetState(ActionState.Walking, 0f);
                        pose.TryGetFeet(out leftFoot, out rightFoot);
                        // Compute standing offsets from the fixed model frame, not a previous stepping pose.
                        leftFoot = transform.TransformPoint(leftOffset);
                        rightFoot = transform.TransformPoint(rightOffset);
                        stepProgress = 0f;
                        leftSwing = true;
                        stepStarted = false;
                    }
                    break;
                case ActionState.Walking:
                    AdvanceWalk(delta);
                    break;
                case ActionState.Settling:
                    float settling = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                    leftFoot = Vector3.Lerp(settleLeft, transform.TransformPoint(leftOffset), settling);
                    rightFoot = Vector3.Lerp(settleRight, transform.TransformPoint(rightOffset), settling);
                    walkBlend = settleStartBlend * (1f - settling);
                    if (elapsed >= duration) { walkBlend = 0f; Rest(); }
                    break;
            }
            pose.SetManagedMotion(this, walkBlend, leftFoot, rightFoot);
        }

        private void ChooseAction()
        {
            var s = Owner.settings;
            float idle = Weight(s.idleWeight);
            float walk = allowWalking && cooldown <= 0f && Owner.CanWalk(this) ? Weight(s.walkWeight) : 0f;
            float choice = (float)random.NextDouble() * (idle + walk);
            if (choice < idle) Rest();
            else if (walk <= 0f || !TryWalk()) Rest();
        }

        private bool TryWalk()
        {
            if (!allowWalking || !Owner.CanWalk(this)) return false;
            var s = Owner.settings;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 candidate = transform.position + direction * Sample(s.walkDistance, 0.2f);
                if (!ContainsInActivityArea(candidate, s.bodyRadius + 0.05f)) continue;
                if (!TryGround(candidate, out Vector3 ground)) continue;
                if (!SegmentSafe(transform.position, ground)) continue;
                heading = direction;
                destination = ground;
                lastRouteIssue = null;
                SetState(ActionState.Turning, 0f);
                return true;
            }
            lastRouteIssue = "No supported, clear straight segment inside the activity area; staying idle.";
            cooldown = Mathf.Max(1f, s.walkCooldown);
            return false;
        }

        private void AdvanceWalk(float delta)
        {
            var s = Owner.settings;
            Vector3 remaining = Vector3.ProjectOnPlane(destination - transform.position, Vector3.up);
            if (remaining.magnitude < 0.015f) { StopWalk(); return; }
            float travel = Mathf.Min(remaining.magnitude, Mathf.Clamp(s.walkSpeed, 0.1f, 1f) * delta);
            Vector3 candidate = transform.position + heading * travel;
            if (!TryGround(candidate, out Vector3 supported) || !SegmentSafe(transform.position, supported))
            { StopWalk(); return; }
            transform.position = supported;
            walkBlend = Mathf.MoveTowards(walkBlend, 1f, delta * 5f);
            float stepLength = Mathf.Clamp(s.stepDistance, 0.1f, 0.45f);
            if (!stepStarted)
            {
                swingFrom = leftSwing ? leftFoot : rightFoot;
                Vector3 offset = leftSwing ? leftOffset : rightOffset;
                swingTo = transform.TransformPoint(offset) + heading * Mathf.Min(Mathf.Max(0f, stepLength - travel), remaining.magnitude);
                float ankleHeight = offset.y * transform.lossyScale.y;
                if (!TryGround(swingTo - Vector3.up * ankleHeight, out Vector3 footGround))
                { StopWalk(); return; }
                swingTo.y = footGround.y + ankleHeight;
                stepStarted = true;
            }
            stepProgress = Mathf.Min(1f, stepProgress + travel / stepLength);
            Vector3 movingFoot = Vector3.Lerp(swingFrom, swingTo, Mathf.SmoothStep(0f, 1f, stepProgress)) +
                Vector3.up * (Mathf.Sin(stepProgress * Mathf.PI) * Mathf.Clamp(s.footLift, 0.01f, 0.15f));
            if (leftSwing) leftFoot = movingFoot; else rightFoot = movingFoot;
            if (stepProgress >= 1f)
            {
                stepProgress = 0f;
                leftSwing = !leftSwing;
                stepStarted = false;
            }
        }

        private void StopWalk()
        {
            cooldown = Mathf.Max(0f, Owner.settings.walkCooldown);
            if (walkBlend > 0f)
            {
                // Land the current swing at the final standing footprint before blending back to idle.
                settleLeft = leftFoot;
                settleRight = rightFoot;
                settleStartBlend = walkBlend;
                SetState(ActionState.Settling, 0.4f);
            }
            else Rest();
        }

        private bool TryGround(Vector3 expected, out Vector3 supported)
        {
            var s = Owner.settings;
            supported = expected;
            int count = Physics.RaycastNonAlloc(expected + Vector3.up * 0.45f, Vector3.down, groundHits,
                0.9f, s.groundMask, QueryTriggerInteraction.Ignore);
            if (count >= groundHits.Length) return false;
            float closest = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = groundHits[i];
                if (Ignore(hit.collider) || Vector3.Angle(hit.normal, Vector3.up) > Mathf.Clamp(s.maxGroundSlope, 0f, 40f)) continue;
                float difference = Mathf.Abs(hit.point.y - expected.y);
                if (difference > Mathf.Clamp(s.maxGroundHeightChange, 0.02f, 0.25f) || difference >= closest) continue;
                closest = difference;
                supported.y = hit.point.y;
                found = true;
            }
            if (!found) lastRouteIssue = "No nearby walkable ground (check Ground Mask and colliders).";
            return found;
        }

        private bool SegmentSafe(Vector3 from, Vector3 to)
        {
            var s = Owner.settings;
            float inset = Mathf.Clamp(s.bodyRadius, 0.1f, 0.5f) + 0.05f;
            if (!ContainsInActivityArea(from, inset) || !ContainsInActivityArea(to, inset))
            { lastRouteIssue = "Outside the activity area. Include the starting NPC and its body clearance."; return false; }
            Vector3 line = to - from;
            int samples = Mathf.Max(1, Mathf.CeilToInt(line.magnitude / 0.12f));
            float radius = Mathf.Clamp(s.bodyRadius, 0.1f, 0.5f);
            for (int i = 0; i <= samples; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, i / (float)samples);
                // Check both sides of the footprint as well as the center, so narrow ledges fail closed.
                Vector3 side = line.sqrMagnitude > 0.000001f ? Vector3.Cross(Vector3.up, line.normalized) * radius : transform.right * radius;
                if (!TryGround(at, out _) || !TryGround(at + side, out _) || !TryGround(at - side, out _)) return false;
            }
            if (!Owner.ClearOfResidents(this, from, to))
            { lastRouteIssue = "Resident or player clearance failed."; return false; }
            Vector3 bottom = from + Vector3.up * (radius + 0.18f);
            Vector3 top = from + Vector3.up * Mathf.Max(radius + 0.18f, s.bodyHeight - radius);
            int overlapsCount = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlaps,
                s.obstacleMask, QueryTriggerInteraction.Ignore);
            if (overlapsCount >= overlaps.Length) return false;
            for (int i = 0; i < overlapsCount; i++)
                if (!Ignore(overlaps[i])) { lastRouteIssue = "Starts inside " + overlaps[i].name; return false; }
            if (line.sqrMagnitude < 0.000001f) return true;
            int hitsCount = Physics.CapsuleCastNonAlloc(bottom, top, radius, line.normalized, sweepHits,
                line.magnitude, s.obstacleMask, QueryTriggerInteraction.Ignore);
            if (hitsCount >= sweepHits.Length) return false;
            for (int i = 0; i < hitsCount; i++)
                if (!Ignore(sweepHits[i].collider))
                { lastRouteIssue = "Blocked by " + sweepHits[i].collider.name; return false; }
            return true;
        }

        private bool Ignore(Collider collider) => collider == null || collider.transform.IsChildOf(transform);

        private void SetState(ActionState state, float seconds)
        {
            currentAction = state;
            elapsed = 0f;
            duration = Mathf.Max(0.1f, seconds);
        }

        private void Rest() => SetState(ActionState.Idle, Sample(Owner.settings.idleSeconds));
        private static float Weight(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Max(0f, value);
        private float Sample(Vector2 range, float minimum = 0.2f)
        {
            float low = Mathf.Max(minimum, Mathf.Min(range.x, range.y));
            float high = Mathf.Max(low, Mathf.Max(range.x, range.y));
            return Mathf.Lerp(low, high, (float)random.NextDouble());
        }

        internal void Detach(AmbientNpcManager manager)
        {
            if (Owner != manager || Owner == null) return;
            transform.localPosition = originalLocalPosition;
            transform.localRotation = originalLocalRotation;
            if (pose != null) pose.ReleaseMotion(this);
            Owner = null;
            walkBlend = 0f;
            currentAction = ActionState.Idle;
        }

        [ContextMenu("Play Mode/Request Straight Walk")]
        private void RequestWalk() { if (CanRequest() && !ReservesWalk) TryWalk(); }
        private bool CanRequest() => Application.isPlaying && Owner != null && Owner.isActiveAndEnabled &&
            !ReservesWalk && currentAction != ActionState.Settling && Time.timeScale > 0f &&
            !CompactDistrictDemoController.PausedFor(this);

        private void OnDisable() { if (Owner != null) Detach(Owner); }
        private void OnValidate()
        {
            activityAreaSize.x = Mathf.Clamp(FiniteOr(activityAreaSize.x, 4.4f), 0.6f, 100f);
            activityAreaSize.y = Mathf.Clamp(FiniteOr(activityAreaSize.y, 4.4f), 0.6f, 100f);
            activityAreaCenter.x = FiniteOr(activityAreaCenter.x, 0f);
            activityAreaCenter.y = FiniteOr(activityAreaCenter.y, 0f);
            activityAreaYaw = FiniteOr(activityAreaYaw, 0f);
        }

        private static float FiniteOr(float value, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
            Matrix4x4 oldMatrix = Gizmos.matrix;
            Gizmos.matrix = ActivityAreaMatrix;
            Gizmos.DrawWireCube(new Vector3(activityAreaCenter.x, 0.04f, activityAreaCenter.y),
                new Vector3(activityAreaSize.x, 0f, activityAreaSize.y));
            Gizmos.matrix = oldMatrix;
            if (Application.isPlaying && ReservesWalk) Gizmos.DrawLine(transform.position, destination);
        }
    }
}
