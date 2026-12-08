using UnityEngine;

namespace ImPossible.Shared.Interaction
{
    public enum InteractionHintTriggerMode
    {
        FieldOfView = 0,
        Distance = 1
    }

    /// <summary>Checks bound collider geometry against the current player camera's clipped viewport.</summary>
    internal sealed class InteractionHintVisibility
    {
        private static readonly Rect FullViewport = new Rect(0f, 0f, 1f, 1f);
        private static readonly int[] FrustumTriangles =
        {
            0, 1, 2, 0, 2, 3, // Near
            4, 6, 5, 4, 7, 6, // Far
            0, 4, 5, 0, 5, 1,
            1, 5, 6, 1, 6, 2,
            2, 6, 7, 2, 7, 3,
            3, 7, 4, 3, 4, 0
        };

        private readonly Plane[] planes = new Plane[6];
        private readonly Vector3[] corners = new Vector3[4];
        private readonly Vector3[] vertices = new Vector3[8];
        private Camera camera;
        private MeshCollider probe;
        private Mesh frustumMesh;
        private Matrix4x4 meshProjection;
        private float meshNear;
        private float meshFar;

        public void Prepare(Camera viewCamera)
        {
            camera = viewCamera != null && viewCamera.isActiveAndEnabled ? viewCamera : null;
            if (camera != null) GeometryUtility.CalculateFrustumPlanes(camera, planes);
        }

        public bool Intersects(Collider target)
        {
            if (camera == null || target == null || !target.enabled || !target.gameObject.activeInHierarchy)
                return false;

            Bounds bounds = target.bounds;
            Vector3 extents = bounds.extents;
            bool fullyInside = true;
            foreach (Plane plane in planes)
            {
                Vector3 normal = plane.normal;
                float radius = Mathf.Abs(normal.x) * extents.x + Mathf.Abs(normal.y) * extents.y +
                    Mathf.Abs(normal.z) * extents.z;
                float distance = plane.GetDistanceToPoint(bounds.center);
                if (distance < -radius) return false;
                if (distance < radius) fullyInside = false;
            }
            if (fullyInside) return true;

            // At a viewport edge the world bounds can overlap even when the actual collider misses.
            UpdateProbeMesh();
            Transform view = camera.transform;
            Transform item = target.transform;
            // ComputePenetration needs enabled colliders. Keep the probe disabled outside this query.
            probe.enabled = true;
            try
            {
                return Physics.ComputePenetration(probe, view.position, view.rotation,
                    target, item.position, item.rotation, out _, out _);
            }
            finally
            {
                probe.enabled = false;
            }
        }

        private void UpdateProbeMesh()
        {
            Matrix4x4 projection = camera.projectionMatrix;
            float near = camera.nearClipPlane;
            float far = camera.farClipPlane;
            if (probe != null && meshProjection.Equals(projection) && meshNear == near && meshFar == far)
                return;

            if (probe == null)
            {
                var owner = new GameObject("Interaction Hint View Frustum") { hideFlags = HideFlags.HideAndDontSave };
                probe = owner.AddComponent<MeshCollider>();
                probe.enabled = false;
                probe.convex = true;
                probe.isTrigger = true;
                probe.excludeLayers = ~0;
                frustumMesh = new Mesh { name = owner.name, hideFlags = HideFlags.HideAndDontSave };
            }

            camera.CalculateFrustumCorners(FullViewport, near, Camera.MonoOrStereoscopicEye.Mono, corners);
            corners.CopyTo(vertices, 0);
            camera.CalculateFrustumCorners(FullViewport, far, Camera.MonoOrStereoscopicEye.Mono, corners);
            corners.CopyTo(vertices, 4);

            // Reuse the cooked geometry across camera movement. Rebuild only when its projection changes.
            probe.sharedMesh = null;
            frustumMesh.Clear();
            frustumMesh.vertices = vertices;
            frustumMesh.triangles = FrustumTriangles;
            probe.sharedMesh = frustumMesh;
            meshProjection = projection;
            meshNear = near;
            meshFar = far;
        }

        public void Dispose()
        {
            if (probe != null) Object.Destroy(probe.gameObject);
            if (frustumMesh != null) Object.Destroy(frustumMesh);
        }
    }
}
