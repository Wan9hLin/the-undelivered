using UnityEngine;

namespace ImPossible.CompactDistrict
{
    /// <summary>Uses scene references without creating or positioning any delivery models.</summary>
    internal sealed class DistrictDoorPresentation
    {
        public readonly GameObject Actor, Letter;
        public readonly Transform Door, Anchor;
        private readonly Quaternion closedRotation;
        private readonly Vector3 hingeAxis;
        private readonly bool actorWasActive, letterWasActive;

        public DistrictDoorPresentation(Transform anchor, Transform door, GameObject actor,
            GameObject letter, Vector3 axis)
        {
            Anchor = anchor; Door = door; Actor = actor; Letter = letter;
            closedRotation = door.localRotation;
            hingeAxis = axis.normalized;
            actorWasActive = actor.activeSelf;
            letterWasActive = letter != null && letter.activeSelf;
            Reset();
        }

        public void SetAngle(float angle)
        {
            if (Door != null) Door.localRotation = closedRotation * Quaternion.AngleAxis(angle, hingeAxis);
        }
        public void Reset()
        {
            SetAngle(0); if (Actor != null) Actor.SetActive(false);
            if (Letter != null) Letter.SetActive(false);
        }
        public void Restore()
        {
            SetAngle(0); if (Actor != null) Actor.SetActive(actorWasActive);
            if (Letter != null) Letter.SetActive(letterWasActive);
        }

        // Readable memo proxies remain part of the inspection UI, not placed street models.
        public static GameObject Primitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name;
            go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            var tint = new MaterialPropertyBlock(); tint.SetColor("_BaseColor", color); tint.SetColor("_Color", color);
            go.GetComponent<Renderer>().SetPropertyBlock(tint);
            return go;
        }
    }
}
