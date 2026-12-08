using UnityEngine;

namespace ImPossible.Seashore
{
    [DisallowMultipleComponent]
    public sealed class BoatBob : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float heaveMeters = 0.1f;
        [SerializeField, Min(0f)] private float rollDegrees = 1f;
        [SerializeField, Min(0f)] private float pitchDegrees = 0.5f;
        [SerializeField, Min(0.1f)] private float periodSeconds = 6f;
        [SerializeField, Range(0f, 1f)] private float phaseOffset;

        private Vector3 restLocalPosition;
        private Quaternion restLocalRotation;

        private void OnEnable()
        {
            restLocalPosition = transform.localPosition;
            restLocalRotation = transform.localRotation;
        }

        private void LateUpdate()
        {
            float phase = (Time.time / Mathf.Max(periodSeconds, 0.1f) + phaseOffset) * 2f * Mathf.PI;
            float heave = heaveMeters * Mathf.Sin(phase);
            float roll = rollDegrees * Mathf.Sin(phase + 1.1f);
            float pitch = pitchDegrees * Mathf.Sin(phase - 0.7f);

            // The imported hulls are Z-up, with local X across the beam and Y along the hull.
            var hullTilt = Quaternion.Euler(pitch, roll, 0f);
            Vector3 worldOffset = Vector3.up * heave;
            Transform parent = transform.parent;
            Vector3 localOffset = parent ? parent.InverseTransformVector(worldOffset) : worldOffset;
            transform.SetLocalPositionAndRotation(restLocalPosition + localOffset, restLocalRotation * hullTilt);
        }

        private void OnDisable()
        {
            transform.SetLocalPositionAndRotation(restLocalPosition, restLocalRotation);
        }
    }
}
