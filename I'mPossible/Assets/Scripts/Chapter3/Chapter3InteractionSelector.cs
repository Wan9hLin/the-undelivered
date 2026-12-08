using System;
using ImPossible.CompactDistrict;
using ImPossible.Localization;
using ImPossible.Shared.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.Chapter3
{
    /// <summary>The displayed candidate is also the only candidate an E press can dispatch.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(150)]
    public sealed class Chapter3InteractionSelector : MonoBehaviour
    {
        public Chapter3Foundation chapter;
        public WorldInteractionTagView tagPrefab;
        [SerializeField, Tooltip("Field of View also requires the interaction collider to enter the player camera's view.")]
        private InteractionHintTriggerMode triggerMode = InteractionHintTriggerMode.FieldOfView;
        [Tooltip("Occlusion layers. Candidates come from this chapter's registered interaction colliders.")]
        public LayerMask queryLayers = ~0;
        private readonly InteractionHintVisibility visibility = new InteractionHintVisibility();
        private WorldInteractionTagView tagView;
        private Chapter3InteractionTarget selected;
        private Camera sampledCamera;
        private InteractionHintTriggerMode sampledMode;
        private int sampledGeneration, selectedFrame;

        public Chapter3InteractionTarget Selected => selected;
        public bool HasConfiguredView => tagPrefab != null && tagPrefab.IsConfigured;

        private void OnEnable() => LocalizationManager.LanguageChanged += RefreshLanguage;
        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            ClearSelection();
        }
        private void OnDestroy()
        {
            visibility.Dispose();
            if (tagView != null) Destroy(tagView.gameObject);
        }
        private void RefreshLanguage(string _) { if (tagView != null) tagView.RefreshLanguage(); }

        private void LateUpdate()
        {
            if (chapter == null || !chapter.CanExplore || !HasConfiguredView)
            { ClearSelection(); return; }
            if (triggerMode == InteractionHintTriggerMode.FieldOfView) visibility.Prepare(chapter.ViewCamera);

            bool pressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (!TrySelect(out var candidate)) { ClearSelection(); return; }

            // A changed mode, camera, run, or candidate never inherits a press from the previous prompt.
            bool sameSelection = selected == candidate && sampledCamera == chapter.ViewCamera &&
                sampledGeneration == chapter.Generation && sampledMode == triggerMode;
            bool stable = sameSelection && Time.frameCount > selectedFrame &&
                tagView != null && tagView.IsVisible;
            if (!sameSelection)
            {
                selected = candidate;
                sampledCamera = chapter.ViewCamera;
                sampledMode = triggerMode;
                sampledGeneration = chapter.Generation;
                selectedFrame = Time.frameCount;
            }
            if (tagView == null)
            {
                tagView = Instantiate(tagPrefab, transform);
                tagView.transform.SetParent(null, false);
                tagView.name = "Ch3 Interaction Tag";
            }
            tagView.Show(selected.promptAnchor, sampledCamera, selected.actionKey);
            if (!pressed || !stable) return;

            var confirmed = selected;
            int generation = sampledGeneration;
            // Confirm the exact collider and all availability rules immediately before dispatch.
            if (!TrySelect(out candidate) || candidate != confirmed || !tagView.FollowAnchor())
            { ClearSelection(); return; }
            ClearSelection();
            chapter.TryRequestInteraction(confirmed, generation);
        }

        private bool TrySelect(out Chapter3InteractionTarget target)
        {
            target = null;
            if (chapter == null || !chapter.CanExplore) return false;
            Vector3 from = chapter.ViewCamera.transform.position;
            float nearestDistanceSquared = float.PositiveInfinity;
            foreach (var item in chapter.Targets)
            {
                if (!Eligible(item)) continue;
                Vector3 point = item.interactionCollider.ClosestPoint(from);
                float distanceSquared = (point - from).sqrMagnitude;
                if (distanceSquared > item.maxDistance * item.maxDistance ||
                    distanceSquared >= nearestDistanceSquared)
                    continue;
                if (triggerMode == InteractionHintTriggerMode.FieldOfView && !visibility.Intersects(item.interactionCollider))
                    continue;
                if (!Unobstructed(item.interactionCollider, from, point)) continue;
                // Exact ties keep the chapter's explicit binding order, just like the Ch2 selector.
                nearestDistanceSquared = distanceSquared;
                target = item;
            }
            return target != null;
        }

        private bool Unobstructed(Collider target, Vector3 from, Vector3 point)
        {
            Vector3 delta = point - from;
            float distance = delta.magnitude;
            if (distance < .0001f) return true;
            RaycastHit[] hits = Physics.RaycastAll(from, delta / distance, distance + .002f,
                queryLayers, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(chapter.Player.transform)) continue;
                if (hit.collider == target) return true;
                if (!hit.collider.isTrigger) return false;
            }
            // The endpoint belongs to the bound collider; a visual anchor never defines line of sight.
            return true;
        }

        private bool Eligible(Chapter3InteractionTarget target) => target != null &&
            target.chapter == chapter && chapter.ContainsTarget(target) && target.IsAvailable;

        public void ClearSelection()
        {
            selected = null;
            sampledCamera = null;
            if (tagView != null) tagView.Hide();
        }
    }
}
