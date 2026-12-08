using System;
using System.Collections.Generic;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using ImPossible.Shared.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.CompactDistrict
{
    public enum StreetInteractionTarget { Laundry, Convenience, Mailbox, Apartment, Theatre, RoseRecipient }

    /// <summary>One nearest candidate and one E dispatcher for both street quests.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(150)]
    public sealed class StreetWorldInteractionTags : MonoBehaviour
    {
        [Serializable]
        public sealed class TargetBinding
        {
            public StreetInteractionTarget target;
            [Tooltip("Visual position only. Move this Transform to place the tag beside the object.")]
            public Transform promptAnchor;
        }

        public DistrictPlayerViewMotion exploration;
        public Q1DeliveryController q1;
        public Q2DeliveryController q2;
        public WorldInteractionTagView tagPrefab;
        [SerializeField, Tooltip("Field of View also requires the interaction collider to enter the player camera's view.")]
        private InteractionHintTriggerMode triggerMode = InteractionHintTriggerMode.FieldOfView;
        [Tooltip("Fixed order breaks exact distance ties. Collider and range still come from the quest.")]
        public TargetBinding[] targets = Array.Empty<TargetBinding>();

        private struct Candidate
        {
            public TargetBinding binding;
            public Collider collider;
            public string actionKey;
            public float range;
            public int layers;
            public float distanceSquared;
        }

        private readonly HashSet<string> reportedIssues = new HashSet<string>();
        private readonly InteractionHintVisibility visibility = new InteractionHintVisibility();
        private WorldInteractionTagView tag;
        private TargetBinding selected;
        private Camera sampledCamera;
        private InteractionHintTriggerMode sampledMode;
        private int selectedGeneration;
        public GameObject CaptureHiddenRoot => tag != null ? tag.gameObject : null;

        private bool CanExplore => exploration != null && exploration.CanExplore &&
            q1 != null && q1.isActiveAndEnabled && q1 == exploration.q1 &&
            exploration.player != null && exploration.viewCamera != null;

        private void OnEnable()
        {
            GameSessionState.SessionReset += ResetSelection;
            LocalizationManager.LanguageChanged += RefreshLanguage;
            ClearSelection();
        }

        private void OnDisable()
        {
            GameSessionState.SessionReset -= ResetSelection;
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            ClearSelection();
        }

        private void OnDestroy()
        {
            visibility.Dispose();
            if (tag != null) Destroy(tag.gameObject);
        }

        private void ResetSelection(int _) => ClearSelection();
        private void RefreshLanguage(string _) { if (tag != null) tag.RefreshLanguage(); }

        private void Report(string issue)
        {
            if (reportedIssues.Add(issue)) Debug.LogWarning("Street interaction tag: " + issue, this);
        }

        private bool EnsureView()
        {
            if (tagPrefab == null || !tagPrefab.IsConfigured)
            {
                Report("Assign an Overlay tag prefab with content, visibility, CanvasScaler and both labels.");
                return false;
            }
            if (tag == null)
            {
                tag = Instantiate(tagPrefab, transform);
                // Overlay canvases live at scene root; this selector still owns cleanup.
                tag.transform.SetParent(null, false);
                tag.name = "StreetInteractionTag";
                tag.Hide();
            }
            return true;
        }

        // View motion runs at order 50; sample and place the prompt after the final camera pose.
        private void LateUpdate()
        {
            if (!CanExplore)
            {
                if (exploration == null || exploration.viewCamera == null)
                    Report("Assign exploration feedback and its player camera.");
                ClearSelection();
                return;
            }
            Camera camera = exploration.viewCamera;
            if (triggerMode == InteractionHintTriggerMode.FieldOfView) visibility.Prepare(camera);
            if (selected != null && sampledMode != triggerMode) ClearSelection();

            bool pressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            // Never turn a press on a now-invalid old tag into an interaction with another object.
            if (pressed && selected != null &&
                (sampledCamera != camera || selectedGeneration != GameSessionState.Generation ||
                 !TryCandidate(selected, out _) || tag == null || !tag.IsVisible || !tag.FollowAnchor()))
            {
                ClearSelection();
                return;
            }
            if (!EnsureView())
            {
                ClearSelection();
                return;
            }
            Candidate nearest = default;
            bool found = false;
            if (targets != null)
            {
                foreach (TargetBinding binding in targets)
                {
                    if (!TryCandidate(binding, out Candidate candidate)) continue;
                    if (found && candidate.distanceSquared >= nearest.distanceSquared) continue;
                    nearest = candidate;
                    found = true;
                }
            }
            if (!found)
            {
                ClearSelection();
                return;
            }
            bool displayed = selected == nearest.binding && sampledCamera == camera &&
                selectedGeneration == GameSessionState.Generation && tag.IsVisible;
            selected = nearest.binding;
            sampledCamera = camera;
            sampledMode = triggerMode;
            selectedGeneration = GameSessionState.Generation;
            tag.Show(selected.promptAnchor, camera, nearest.actionKey);
            if (!pressed || !displayed) return;

            // Re-read quest, collider, range and line of sight for the exact displayed candidate.
            if (!CanExplore || !TryCandidate(selected, out Candidate confirmed) || !tag.FollowAnchor())
            {
                ClearSelection();
                return;
            }
            StreetInteractionTarget target = confirmed.binding.target;
            PlayerControlGate gate = exploration.player.ControlGate;
            ClearSelection();
            gate.ConsumeInput();
            if (target == StreetInteractionTarget.RoseRecipient) q2.BeginWorldInteraction();
            else q1.BeginWorldInteraction(ToQ1(target));
        }

        public void ClearSelection()
        {
            selected = null;
            sampledCamera = null;
            if (tag != null) tag.Hide();
        }

        private bool TryCandidate(TargetBinding binding, out Candidate candidate)
        {
            candidate = default;
            if (binding == null) return false;
            if (binding.promptAnchor == null || !binding.promptAnchor.gameObject.activeInHierarchy ||
                binding.promptAnchor.gameObject.scene != gameObject.scene)
            {
                Report(binding.target + ": assign an active prompt anchor in this scene.");
                return false;
            }
            Collider collider;
            string actionKey;
            float range;
            int layers;
            if (binding.target == StreetInteractionTarget.RoseRecipient)
            {
                if (q2 == null || !q2.TryGetWorldInteraction(out collider, out range, out layers)) return false;
                actionKey = "street.action.talk";
            }
            else
            {
                if (q1 == null || !q1.TryGetWorldInteraction(ToQ1(binding.target), out collider, out range, out actionKey))
                    return false;
                layers = ~0;
            }
            Camera camera = exploration.viewCamera;
            Vector3 from = camera.transform.position;
            Vector3 point = collider.ClosestPoint(from);
            float distanceSquared = (point - from).sqrMagnitude;
            if (distanceSquared > range * range) return false;
            if (triggerMode == InteractionHintTriggerMode.FieldOfView && !visibility.Intersects(collider)) return false;
            if (!Unobstructed(collider, from, point, layers)) return false;
            candidate = new Candidate
            {
                binding = binding, collider = collider, range = range, layers = layers,
                actionKey = actionKey, distanceSquared = distanceSquared
            };
            return true;
        }

        private bool Unobstructed(Collider target, Vector3 from, Vector3 point, int layers)
        {
            Vector3 delta = point - from;
            float distance = delta.magnitude;
            if (distance < .0001f) return true;
            RaycastHit[] hits = Physics.RaycastAll(from, delta / distance, distance + .002f,
                layers, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(exploration.player.transform)) continue;
                if (hit.collider == target) return true;
                if (!hit.collider.isTrigger) return false;
            }
            // The end point is on the actual bound collider, not on a possibly remote visual anchor.
            return true;
        }

        private static Q1TargetKind ToQ1(StreetInteractionTarget target)
        {
            switch (target)
            {
                case StreetInteractionTarget.Laundry: return Q1TargetKind.LaundryOwner;
                case StreetInteractionTarget.Convenience: return Q1TargetKind.ConvenienceDoor;
                case StreetInteractionTarget.Mailbox: return Q1TargetKind.Mailbox;
                case StreetInteractionTarget.Apartment: return Q1TargetKind.Door302;
                default: return Q1TargetKind.Theatre;
            }
        }
    }
}

