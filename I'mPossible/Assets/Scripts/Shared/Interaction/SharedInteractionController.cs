using ImPossible.Localization;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ImPossible.Shared
{
    [DefaultExecutionOrder(-300)]
    public sealed class SharedInteractionController : MonoBehaviour
    {
        public Camera view;
        public PlayerControlGate gate;
        public ObjectInspectionPresenter inspection;
        public GameObject inspectionPanel;
        public TMP_Text inspectionText;
        public RawImage stillImage;
        private SharedInspectableTarget hovered, active;
        private PlayerControlGate.Lease lease;
        private SharedGameSession session;
        public bool IsInspecting => active != null;
        private void Awake()
        {
            if (view == null) view = Camera.main;
            if (gate == null) gate = GetComponent<PlayerControlGate>();
            if (inspection == null) inspection = gameObject.AddComponent<ObjectInspectionPresenter>();
            if (view == null || gate == null) { Debug.LogError("Shared inspection needs Camera and PlayerControlGate.", this); enabled = false; }
            if (inspectionPanel != null) inspectionPanel.SetActive(false);
        }
        private void OnEnable() { session = SharedGameSession.Ensure(); session.RunResetting += Cancel; LocalizationManager.LanguageChanged += Refresh; }
        private void OnDisable() { if (session != null) session.RunResetting -= Cancel; LocalizationManager.LanguageChanged -= Refresh; Cancel(); }
        private void Update()
        {
            if (active != null)
            {
                if (gate.HasBlockingOwnerExcept(lease, ControlChannels.Interact)) return;
                bool close = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
                if (close) { gate.ConsumeInput(); inspection.RequestClose(); }
                return;
            }
            if (!gate.Allows(ControlChannels.Interact) || gate.InputConsumed) { Hover(null); return; }
            WorldInteractionQuery.TryFind<SharedInspectableTarget>(view, WorldQueryMode.Center, Vector2.zero, 20f, ~0, Accepts, out var candidate, out _, 45f);
            Hover(candidate);
            if (candidate != null && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())) Open(candidate);
        }
        private bool Accepts(SharedInspectableTarget target)
        {
            if (!target.isActiveAndEnabled) return false;
            var collider = target.GetComponentInChildren<Collider>();
            var offset = collider == null ? Vector3.positiveInfinity : collider.bounds.center - view.transform.position;
            return offset.magnitude <= target.distance && Vector3.Angle(view.transform.forward, offset) <= target.viewAngle;
        }
        private void Hover(SharedInspectableTarget value) { if (hovered == value) return; if (hovered != null) hovered.Highlight(false); hovered = value; if (hovered != null) hovered.Highlight(true); }
        public bool Open(SharedInspectableTarget target)
        {
            if (active != null || target == null || !gate.Allows(ControlChannels.Interact)) return false;
            Hover(null); gate.ConsumeInput(); active = target; lease = gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
            var visual = target.visual != null ? target.visual : target.transform;
            if (target.fixedObject || target.still != null)
            {
                inspection.OpenFixed(visual.gameObject, view, target.inspectionDistance, target.minimumSeconds, null, Complete);
                if (inspection.ActiveProxy != null)
                {
                    foreach (var collider in inspection.ActiveProxy.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                    if (target.still != null) inspection.ActiveProxy.SetActive(false);
                }
            }
            else inspection.OpenMovable(visual, view.transform.position + view.transform.forward * target.inspectionDistance, view.transform.rotation, 0.25f, target.minimumSeconds, null, Complete);
            if (stillImage != null) { stillImage.texture = target.still; stillImage.gameObject.SetActive(target.still != null); }
            if (inspectionPanel != null) inspectionPanel.SetActive(true);
            Refresh(null); return true;
        }
        private void Refresh(string _) { if (inspectionText != null) inspectionText.text = active == null || string.IsNullOrEmpty(active.textKey) ? "" : LocalizationManager.Get(active.textKey); }
        private void Complete() => Close(true);
        public void Cancel() { if (inspection != null) inspection.Cancel(); Close(false); Hover(null); }
        private void Close(bool completed)
        {
            if (active == null) return;
            var target = active; active = null;
            if (inspectionPanel != null) inspectionPanel.SetActive(false);
            lease?.Dispose(); lease = null; gate.ConsumeInput();
            if (target != null) target.Finish(completed);
        }
    }
}
