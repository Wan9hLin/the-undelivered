using UnityEngine;

namespace ImPossible.CompactDistrict
{
    /// <summary>Fixed-facing shuttle with finite-route player detection and surface-gap stopping.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class StreetTramPatrol : MonoBehaviour
    {
        [Header("Route (markers must be outside the moving hierarchy)")]
        public Transform endpointA;
        public Transform endpointB;
        public CharacterController player;
        public BoxCollider vehicleBody;

        [Header("World metres / seconds")]
        [Min(0.01f)] public float speed = 2f;
        [Min(0f)] public float stopDistance = 2f;
        [Range(0f, 0.1f)] public float releaseMargin = 0.1f;

        public enum PatrolState { InvalidConfiguration, MovingToA, MovingToB, WaitingForPlayer }

        [Header("Runtime observation (do not edit)")]
        [SerializeField] private PatrolState state;
        [SerializeField] private float playerSurfaceGap;

        public PatrolState State => state;
        public float PlayerSurfaceGap => playerSurfaceGap;
        public string LastError { get; private set; }

        private const float GeometryTolerance = 0.001f;
        private Rigidbody motionBody;
        private bool initialized, towardB = true, waiting;
        private Vector3 start, finish, routeDirection;
        private Quaternion facing;
        private float routeLength, progress;

        private void OnEnable()
        {
            motionBody = GetComponent<Rigidbody>();
            if (vehicleBody == null) vehicleBody = GetComponent<BoxCollider>();
            if (!Application.isPlaying || player != null) return;

            // Resolve only an unambiguous player in this scene, once per enable.
            CompactDistrictTestPlayer match = null;
            foreach (var candidate in FindObjectsByType<CompactDistrictTestPlayer>(FindObjectsSortMode.None))
            {
                if (candidate.gameObject.scene != gameObject.scene) continue;
                if (match != null) return;
                match = candidate;
            }
            if (match != null) player = match.GetComponent<CharacterController>();
        }

        private void FixedUpdate()
        {
            if (!Application.isPlaying || Time.timeScale <= 0f) return;
            string issue = ConfigurationIssue();
            if (issue != null)
            {
                state = PatrolState.InvalidConfiguration;
                if (LastError != issue) Debug.LogWarning("Tram patrol: " + issue, this);
                LastError = issue;
                return;
            }
            LastError = null;

            if (!initialized)
            {
                start = endpointA.position;
                finish = endpointB.position;
                routeLength = Vector3.Distance(start, finish);
                routeDirection = (finish - start) / routeLength;
                facing = motionBody.rotation;
                progress = 0f;
                towardB = true;
                waiting = false;
                motionBody.position = start;
                initialized = true;
            }

            float remaining = towardB ? routeLength - progress : progress;
            if (remaining <= 0.00001f && !waiting)
            {
                towardB = !towardB;
                waiting = false;
                remaining = routeLength;
            }

            Vector3 direction = towardB ? routeDirection : -routeDirection;
            Vector3 position = start + routeDirection * progress;
            Geometry geometry = BuildGeometry(position, facing, direction);
            playerSurfaceGap = geometry.Gap(0f, Vector3.zero);

            // Waiting is latched: moving farther down the same lane is not giving way.
            bool blocked = InForwardCorridor(geometry, direction, remaining, waiting ? releaseMargin : 0f);
            if (waiting && blocked)
            {
                state = PatrolState.WaitingForPlayer;
                return;
            }
            waiting = false;

            float step = Mathf.Min(speed * Time.fixedDeltaTime, remaining);
            if (blocked) step = SafeAdvance(geometry, step, out waiting);
            state = waiting ? PatrolState.WaitingForPlayer :
                towardB ? PatrolState.MovingToB : PatrolState.MovingToA;

            progress = Mathf.Clamp(progress + (towardB ? step : -step), 0f, routeLength);
            Vector3 next = start + routeDirection * progress;
            motionBody.MovePosition(next);
            playerSurfaceGap = geometry.Gap(step, Vector3.zero);
        }

        private bool InForwardCorridor(Geometry geometry, Vector3 direction, float remaining, float margin)
        {
            Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
            Vector3 extraHalf = Abs(Quaternion.Inverse(facing) * side) * margin;
            if (geometry.Gap(0f, extraHalf) <= GeometryTolerance) return true;

            // Ignore a capsule entirely behind the current trailing face.
            float playerFront = Mathf.Max(Vector3.Dot(geometry.from, geometry.direction),
                Vector3.Dot(geometry.to, geometry.direction)) + geometry.radius;
            float rear = -Vector3.Dot(Abs(geometry.direction), geometry.half);
            if (playerFront < rear) return false;

            // Extend only longitudinally at the target, never two metres across the sidewalk.
            return geometry.MinimumGap(remaining + stopDistance, extraHalf, out _) <= GeometryTolerance;
        }

        private float SafeAdvance(Geometry geometry, float step, out bool mustWait)
        {
            float limit = stopDistance + GeometryTolerance;
            mustWait = true;
            if (geometry.Gap(0f, Vector3.zero) <= limit) return 0f;

            // Minimise over the WHOLE step; testing only its end can tunnel past a player.
            if (geometry.MinimumGap(step, Vector3.zero, out float minimumAt) > limit)
            {
                mustWait = false;
                return step;
            }

            float safe = 0f, unsafeAt = minimumAt;
            for (int i = 0; i < 28; i++)
            {
                float mid = (safe + unsafeAt) * 0.5f;
                if (geometry.Gap(mid, Vector3.zero) > limit) safe = mid;
                else unsafeAt = mid;
            }
            return safe;
        }

        private Geometry BuildGeometry(Vector3 rootPosition, Quaternion rotation, Vector3 direction)
        {
            Vector3 scale = Abs(player.transform.lossyScale);
            float radius = player.radius * Mathf.Max(scale.x, scale.z);
            float halfSegment = Mathf.Max(0f, player.height * scale.y * 0.5f - radius);
            Vector3 center = player.transform.TransformPoint(player.center);
            Vector3 up = player.transform.up * halfSegment;
            Quaternion inverse = Quaternion.Inverse(rotation);
            Vector3 boxCenter = rootPosition + rotation * vehicleBody.center;
            return new Geometry
            {
                from = inverse * (center - up - boxCenter),
                to = inverse * (center + up - boxCenter),
                half = vehicleBody.size * 0.5f,
                direction = inverse * direction,
                radius = radius
            };
        }

        private string ConfigurationIssue()
        {
            if (endpointA == null || endpointB == null) return "Bind Endpoint A and Endpoint B.";
            if (endpointA.IsChildOf(transform) || endpointB.IsChildOf(transform))
                return "Route endpoints must not be children of TramMotion.";
            if (!Finite(endpointA.position) || !Finite(endpointB.position) ||
                !Finite((endpointB.position - endpointA.position).sqrMagnitude) ||
                (endpointB.position - endpointA.position).sqrMagnitude < 0.0001f)
                return "Route endpoints must be finite and at least 1 cm apart.";
            if (!Finite(speed) || speed <= 0f || !Finite(stopDistance) || stopDistance < 0f ||
                !Finite(releaseMargin) || releaseMargin < 0f || releaseMargin > 0.1f)
                return "Use a positive finite speed, non-negative stop distance, and 0–0.1m release margin.";
            if (motionBody == null || !motionBody.isKinematic || motionBody.useGravity)
                return "TramMotion needs a kinematic Rigidbody without gravity.";
            if ((transform.lossyScale - Vector3.one).sqrMagnitude > 0.000001f)
                return "Keep TramMotion at world scale (1,1,1); scale only the visual Tram child.";
            if (vehicleBody == null || vehicleBody.transform != transform ||
                vehicleBody.attachedRigidbody != motionBody || !vehicleBody.enabled || vehicleBody.isTrigger ||
                !Finite(vehicleBody.center) || !Finite(vehicleBody.size) ||
                vehicleBody.size.x <= 0f || vehicleBody.size.y <= 0f || vehicleBody.size.z <= 0f)
                return "Bind an enabled, solid BoxCollider on TramMotion with a valid size.";
            if (player == null || !player.enabled || !player.gameObject.activeInHierarchy ||
                player.gameObject.scene != gameObject.scene || player.transform.IsChildOf(transform))
                return "Bind the active player CharacterController in this scene.";
            Vector3 scale = Abs(player.transform.lossyScale);
            if (!Finite(player.transform.position) || !Finite(player.center) || !Finite(scale) ||
                !Finite(player.radius) || player.radius <= 0f || !Finite(player.height) || player.height <= 0f ||
                Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z)) <= 0f)
                return "The player's capsule dimensions and transform must be valid and finite.";
            return null;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
        private static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

        // All points are in the unscaled body's orientation; subtracting direction * travel
        // evaluates the capsule against a translated box without moving any scene object.
        private struct Geometry
        {
            public Vector3 from, to, half, direction;
            public float radius;

            public float Gap(float travel, Vector3 extraHalf) =>
                Mathf.Max(0f, ClosestResidual(travel, extraHalf).magnitude - radius);

            public float MinimumGap(float travel, Vector3 extraHalf, out float minimumAt)
            {
                float low = 0f, high = travel;
                // Squared segment-to-box distance is convex under translation. Its derivative
                // is -2 dot(direction, residual), so bisection finds the minimum even if a
                // very large step ends on the far side of the capsule.
                for (int i = 0; i < 28; i++)
                {
                    float mid = (low + high) * 0.5f;
                    Vector3 residual = ClosestResidual(mid, extraHalf);
                    if (Vector3.Dot(direction, residual) > 0f) low = mid;
                    else high = mid;
                }
                minimumAt = (low + high) * 0.5f;
                float gap = Gap(minimumAt, extraHalf);
                float initial = Gap(0f, extraHalf), final = Gap(travel, extraHalf);
                if (initial < gap) { gap = initial; minimumAt = 0f; }
                if (final < gap) { gap = final; minimumAt = travel; }
                return gap;
            }

            private Vector3 ClosestResidual(float travel, Vector3 extraHalf)
            {
                Vector3 a = from - direction * travel;
                Vector3 delta = to - from;
                Vector3 extent = half + extraHalf;
                float low = 0f, high = 1f;
                // Point-to-box squared distance along the capsule's segment is also convex.
                for (int i = 0; i < 24; i++)
                {
                    float mid = (low + high) * 0.5f;
                    Vector3 residual = PointResidual(a + delta * mid, extent);
                    if (Vector3.Dot(delta, residual) < 0f) low = mid;
                    else high = mid;
                }
                return PointResidual(a + delta * ((low + high) * 0.5f), extent);
            }

            private static Vector3 PointResidual(Vector3 point, Vector3 extent) => point - new Vector3(
                Mathf.Clamp(point.x, -extent.x, extent.x),
                Mathf.Clamp(point.y, -extent.y, extent.y),
                Mathf.Clamp(point.z, -extent.z, extent.z));
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (endpointA == null || endpointB == null) return;
            Transform selected = UnityEditor.Selection.activeTransform;
            if (selected == null || (selected != transform && !selected.IsChildOf(transform) &&
                selected != endpointA && selected != endpointB &&
                selected != endpointA.parent && selected != endpointB.parent)) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(endpointA.position, endpointB.position);
            Gizmos.DrawWireSphere(endpointA.position, 0.25f);
            Gizmos.DrawWireSphere(endpointB.position, 0.25f);
            UnityEditor.Handles.Label(endpointA.position + Vector3.up * 0.4f, "Tram A");
            UnityEditor.Handles.Label(endpointB.position + Vector3.up * 0.4f, "Tram B");
            BoxCollider box = vehicleBody != null ? vehicleBody : GetComponent<BoxCollider>();
            if (box == null) return;
            Vector3 destination = Application.isPlaying && initialized ?
                (towardB ? finish : start) : endpointB.position;
            Vector3 current = Application.isPlaying && initialized ?
                start + routeDirection * progress : transform.position;
            Quaternion rotation = Application.isPlaying && initialized ? facing : transform.rotation;
            Vector3 direction = (destination - current).normalized;
            Vector3 end = destination + direction * Mathf.Max(0f, stopDistance);
            Gizmos.matrix = Matrix4x4.TRS(current, rotation, Vector3.one);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(box.center, box.size);
            Vector3 offset = Quaternion.Inverse(rotation) * (end - current);
            Gizmos.color = new Color(1f, 0.55f, 0f);
            Gizmos.DrawWireCube(box.center + offset, box.size);
            // Join corresponding corners to show the actual finite swept volume.
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = box.center + Vector3.Scale(box.size * 0.5f, new Vector3(x, y, z));
                        Gizmos.DrawLine(corner, corner + offset);
                    }
            Gizmos.matrix = Matrix4x4.identity;
            float nose = Vector3.Dot(Abs(Quaternion.Inverse(rotation) * direction), box.size * 0.5f);
            Vector3 front = current + rotation * box.center + direction * nose;
            Gizmos.color = Color.red;
            Gizmos.DrawLine(front, front + direction * Mathf.Max(0f, stopDistance));
            UnityEditor.Handles.Label(front + direction * Mathf.Max(0f, stopDistance), "Stop gap " + stopDistance.ToString("F2") + "m");
        }
#endif
    }
}
