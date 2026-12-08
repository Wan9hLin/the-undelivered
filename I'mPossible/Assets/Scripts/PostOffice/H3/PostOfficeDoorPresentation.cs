using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Turns the authored leaf and knob around a world-up hinge, retaining the frame.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeDoorPresentation : MonoBehaviour
    {
        public Transform leaf, knob, hinge;
        public Collider closedDoorCollision;
        public float openDegrees = 90f;
        private Vector3 leafPosition, knobPosition;
        private Quaternion leafRotation, knobRotation;
        private bool captured;
        private bool collisionWasEnabled;

        private void Awake() => Capture();
        private void Capture()
        {
            if (captured || leaf == null || knob == null || hinge == null || closedDoorCollision == null) return;
            leafPosition = leaf.localPosition; leafRotation = leaf.localRotation;
            knobPosition = knob.localPosition; knobRotation = knob.localRotation;
            collisionWasEnabled = closedDoorCollision.enabled;
            captured = true;
        }
        public void Open()
        {
            Capture();
            if (!captured) return;
            Restore();
            var turn = Quaternion.AngleAxis(openDegrees, Vector3.up);
            Turn(leaf, turn); Turn(knob, turn);
            closedDoorCollision.enabled = false;
            Physics.SyncTransforms();
        }
        private void Turn(Transform part, Quaternion turn)
        {
            part.SetPositionAndRotation(hinge.position + turn * (part.position - hinge.position), turn * part.rotation);
        }
        public void Restore()
        {
            if (!captured) return;
            if (leaf != null) { leaf.localPosition = leafPosition; leaf.localRotation = leafRotation; }
            if (knob != null) { knob.localPosition = knobPosition; knob.localRotation = knobRotation; }
            if (closedDoorCollision != null) closedDoorCollision.enabled = collisionWasEnabled;
        }
        private void OnDisable() => Restore();
    }
}
