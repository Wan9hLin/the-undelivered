using UnityEngine;

namespace ImPossible.CompactDistrict
{
    public enum DistrictDoorTargetKind { Door, Recipient, Stamp, Bag, Memo }

    public sealed class DistrictDoorInteractionTarget : MonoBehaviour
    {
        public MonoBehaviour owner;
        public DistrictDoorTargetKind kind;
    }
}
