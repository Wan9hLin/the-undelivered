using UnityEngine;

namespace PostOfficeDemo {
    // Movement is separate from the reusable in-place animation.
    public sealed class DogWalker : MonoBehaviour {
        public Vector3 pointA;
        public Vector3 pointB;
        [Min(0.01f)] public float speed = 0.30f;
        [Min(0.1f)] public float turnSeconds = 1.1f;
        public Animator animator;
        private float startTime;
        private void OnEnable() { startTime = Time.time; }
        private void Update() {
            Evaluate(Time.time - startTime, out var position, out var rotation, out var walking);
            transform.SetPositionAndRotation(position, rotation);
            if (animator) animator.speed = walking ? 1f : 0.55f;
        }
        public void Evaluate(float elapsed, out Vector3 position, out Quaternion rotation, out bool walking) {
            var delta = pointB - pointA;
            var duration = delta.magnitude / Mathf.Max(speed, 0.01f);
            var direction = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.forward;
            var forward = Quaternion.LookRotation(direction, Vector3.up);
            var back = Quaternion.LookRotation(-direction, Vector3.up);
            var t = Mathf.Repeat(elapsed, 2f * (duration + turnSeconds));
            walking = true;
            if (t < duration) { position = Vector3.Lerp(pointA, pointB, t / duration); rotation = forward; }
            else if (t < duration + turnSeconds) {
                position = pointB; rotation = Quaternion.Slerp(forward, back, Mathf.SmoothStep(0, 1, (t-duration)/turnSeconds)); walking = false;
            } else if (t < 2f * duration + turnSeconds) {
                position = Vector3.Lerp(pointB, pointA, (t-duration-turnSeconds)/duration); rotation = back;
            } else {
                position = pointA; rotation = Quaternion.Slerp(back, forward, Mathf.SmoothStep(0, 1, (t-2f*duration-turnSeconds)/turnSeconds)); walking = false;
            }
        }
        private void OnDrawGizmosSelected() {
            Gizmos.color = new Color(1f, .6f, .15f);
            Gizmos.DrawLine(pointA, pointB); Gizmos.DrawWireSphere(pointA, .08f); Gizmos.DrawWireSphere(pointB, .08f);
        }
    }
}
