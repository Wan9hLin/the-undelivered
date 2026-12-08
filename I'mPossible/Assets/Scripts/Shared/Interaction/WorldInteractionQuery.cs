using System;
using UnityEngine;

namespace ImPossible.Shared.Interaction
{
    public enum WorldQueryMode { Pointer, Center }

    /// <summary>Ray selection without scene-specific target or quest rules.</summary>
    public static class WorldInteractionQuery
    {
        public static bool TryFind<T>(Camera camera, WorldQueryMode mode, Vector2 pointer,
            float maxDistance, LayerMask layers, Predicate<T> accepts, out T target,
            out Collider hitCollider, float centerAngleDegrees = 5f,
            Predicate<Collider> acceptsCollider = null) where T : Component
        {
            target = null;
            hitCollider = null;
            if (camera == null || maxDistance <= 0f) return false;
            if (mode == WorldQueryMode.Center)
            {
                float nearest = float.PositiveInfinity;
                Vector3 origin = camera.transform.position;
                foreach (Collider collider in Physics.OverlapSphere(origin, maxDistance, layers,
                             QueryTriggerInteraction.Ignore))
                {
                    if (acceptsCollider != null && !acceptsCollider(collider)) continue;
                    T candidate = collider.GetComponentInParent<T>();
                    if (candidate == null || !candidate.gameObject.activeInHierarchy ||
                        (accepts != null && !accepts(candidate))) continue;
                    if (!TrySelectionPoint(collider, origin, camera.transform.forward, maxDistance, out Vector3 point)) continue;
                    Vector3 delta = point - origin;
                    float distance = delta.magnitude;
                    if (distance <= 0.01f || distance > maxDistance || distance >= nearest ||
                        Vector3.Angle(camera.transform.forward, delta) > centerAngleDegrees) continue;
                    // Check the exact visible line to the candidate. A nearer wall wins.
                    if (!Physics.Raycast(origin, delta / distance, out RaycastHit visible,
                            distance + 0.02f, layers, QueryTriggerInteraction.Ignore) ||
                        visible.collider.GetComponentInParent<T>() != candidate ||
                        (acceptsCollider != null && !acceptsCollider(visible.collider))) continue;
                    nearest = distance;
                    target = candidate;
                    hitCollider = collider;
                }
                return target != null;
            }
            Vector2 screen = mode == WorldQueryMode.Center
                ? new Vector2(camera.pixelWidth * 0.5f, camera.pixelHeight * 0.5f) : pointer;
            Ray ray = camera.ScreenPointToRay(screen);
            var hits = Physics.RaycastAll(ray, maxDistance, layers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (acceptsCollider != null && !acceptsCollider(hit.collider)) continue;
                T candidate = hit.collider.GetComponentInParent<T>();
                if (candidate != null && candidate.gameObject.activeInHierarchy &&
                    (accepts == null || accepts(candidate)))
                {
                    target = candidate;
                    hitCollider = hit.collider;
                    return true;
                }
                // Office pointer picking historically skips untargeted desk geometry.
            }
            return false;
        }

        private static bool TrySelectionPoint(Collider collider, Vector3 origin, Vector3 forward,
            float maxDistance, out Vector3 point)
        {
            Vector3 probe = origin + forward * maxDistance;
            if (collider is BoxCollider || collider is SphereCollider || collider is CapsuleCollider ||
                collider is MeshCollider mesh && mesh.convex)
            {
                point = collider.ClosestPoint(probe);
                return true;
            }
            // Concave meshes and terrain do not support Collider.ClosestPoint. Require an actual
            // surface hit; the AABB is only an aiming aid, never a substitute for visible geometry.
            if (collider.Raycast(new Ray(origin, forward), out RaycastHit hit, maxDistance))
            { point = hit.point; return true; }
            Vector3 direction = collider.bounds.ClosestPoint(probe) - origin;
            if (direction.sqrMagnitude > .000001f &&
                collider.Raycast(new Ray(origin, direction.normalized), out hit, maxDistance))
            { point = hit.point; return true; }
            point = default;
            return false;
        }
    }
}
