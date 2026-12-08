using UnityEngine;

namespace ImPossible.TownArt
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TownArtTramShuttle : MonoBehaviour
    {
        [SerializeField] private Transform endpointA;
        [SerializeField] private Transform endpointB;
        [SerializeField, Min(0.01f)] private float speed = 2f;

        private Rigidbody body;
        private Vector3 start;
        private Vector3 direction;
        private float length;
        private float travelled;

        private void OnEnable()
        {
            if (!endpointA || !endpointB)
                return;

            start = endpointA.position;
            Vector3 route = endpointB.position - start;
            length = route.magnitude;
            if (length <= 0.001f)
                return;

            direction = route / length;
            travelled = 0f;
            body = GetComponent<Rigidbody>();
            body.position = start;
        }

        private void FixedUpdate()
        {
            if (!body)
                return;

            travelled = Mathf.Repeat(travelled + speed * Time.fixedDeltaTime, 2f * length);
            body.MovePosition(start + direction * Mathf.PingPong(travelled, length));
        }

        private void OnDisable()
        {
            body = null;
        }
    }
}
