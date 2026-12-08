using UnityEngine;

namespace ImPossible.Shared.Interaction
{
    /// <summary>Geometry and motion shared by the office and street envelope viewers.</summary>
    public static class EnvelopeInspectionMotion
    {
        public const float Distance = 0.36f;
        public const float DragPixelsPerFlip = 420f;
        public const float SnapDuration = 0.36f;
        public const float MaxTurnDegreesPerSecond = 240f;

        public static Vector3 Position(Transform camera, float distance) => camera.position + camera.forward * distance;

        public static Quaternion AddressFaceRotation(Transform camera) =>
            Quaternion.LookRotation(-camera.up, -camera.forward) * Quaternion.AngleAxis(180f, Vector3.forward);

        public static float DragTarget(float pixels) => Mathf.Clamp(pixels / DragPixelsPerFlip, -1f, 1f) * 180f;
        public static float SnapTarget(float pixels) =>
            Mathf.Abs(pixels) >= DragPixelsPerFlip * 0.5f ? 180f * Mathf.Sign(pixels) : 0f;
        public static float Step(float angle, float target, float deltaTime) =>
            Mathf.MoveTowards(angle, target, MaxTurnDegreesPerSecond * deltaTime);
        public static float SnapTargetAtTime(float start, float target, float elapsed) =>
            Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / SnapDuration)));
        public static Quaternion Rotation(Quaternion start, float angle) =>
            start * Quaternion.AngleAxis(angle, Vector3.forward);
        public static bool WithinClickSlop(Vector2 start, Vector2 pointer, float slop) =>
            (pointer - start).sqrMagnitude <= slop * slop;

        public static bool ContainsPoint(Transform envelope, Camera camera, Vector2 pointer)
        {
            if (envelope == null || camera == null) return false;
            var ray = camera.ScreenPointToRay(pointer);
            foreach (var renderer in envelope.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                var localRay = new Ray(renderer.transform.InverseTransformPoint(ray.origin),
                    renderer.transform.InverseTransformVector(ray.direction));
                if (renderer.localBounds.IntersectRay(localRay)) return true;
            }
            return false;
        }
    }
}
