using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.Chapter3
{
    public enum Chapter3TargetId { BlueHouse, BlueHouseResident, FerryTimetable, FerryTicketSeller }

    /// <summary>Identity and explicit existing-collider binding; no story progression.</summary>
    [DisallowMultipleComponent]
    public sealed class Chapter3InteractionTarget : MonoBehaviour
    {
        public Chapter3Foundation chapter;
        public Chapter3TargetId targetId;
        public Collider interactionCollider;
        public Transform promptAnchor;
        // Retained for existing scene/setup serialization. Range now uses the collider's closest point.
        [HideInInspector]
        public Transform rangeAnchor;
        public string actionKey = "street.action.inspect";
        [Min(.1f)] public float maxDistance = 3f;
        public bool available = true;

        public string BindingIssue
        {
            get
            {
                if (chapter == null || chapter.gameObject.scene != gameObject.scene) return "Assign the scene's Chapter3Foundation.";
                if (interactionCollider == null || !interactionCollider.enabled || interactionCollider.isTrigger ||
                    !interactionCollider.transform.IsChildOf(transform) ||
                    interactionCollider.GetComponentInParent<Chapter3InteractionTarget>(true) != this)
                    return "Assign this target's enabled, non-trigger existing Collider (including its child hierarchy).";
                if (promptAnchor == null || promptAnchor.gameObject.scene != gameObject.scene)
                    return "Assign a prompt anchor in this scene.";
                if (maxDistance <= 0f || string.IsNullOrWhiteSpace(actionKey)) return "Assign a positive range and action localization key.";
                return null;
            }
        }

        private bool HasRequiredClue
        {
            get
            {
                if (targetId != Chapter3TargetId.FerryTimetable && targetId != Chapter3TargetId.FerryTicketSeller)
                    return true;
                var session = SharedGameSession.Instance;
                return session != null && session.State != null &&
                    session.State.TryGetBool(SharedStateStore.IslandClueHeard, out bool heard) && heard;
            }
        }

        public bool IsAvailable => available && HasRequiredClue && isActiveAndEnabled && gameObject.activeInHierarchy &&
            interactionCollider != null && interactionCollider.gameObject.activeInHierarchy &&
            promptAnchor != null && promptAnchor.gameObject.activeInHierarchy && BindingIssue == null;
    }
}
