using UnityEngine;

namespace ImPossible.CompactDistrict.Q1
{
    public enum Q1TargetKind { Mailbox, Theatre, LaundryOwner, Door302, ConvenienceDoor }

    /// <summary>Small scene marker; all quest decisions remain with Q1DeliveryController.</summary>
    public sealed class Q1InteractionTarget : MonoBehaviour
    {
        public Q1TargetKind kind;
    }
}
