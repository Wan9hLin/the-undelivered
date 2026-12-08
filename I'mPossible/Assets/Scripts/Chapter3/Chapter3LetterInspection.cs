using ImPossible.Shared;
using ImPossible.Localization;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ImPossible.Chapter3
{
    public enum Chapter3DocumentId { None, BlueHouseLetter }

    /// <summary>Read-only physical documents; no DeliveryTaskId or delivery/session mutations.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-150)]
    public sealed class Chapter3LetterInspection : MonoBehaviour
    {
        public Chapter3Foundation chapter;
        public GameObject blueHouseLetter;
        public CanvasGroup hint;
        public TMP_Text hintText;
        [Header("Saved single-letter Ch2 Hub under UI")]
        public CanvasGroup hub;
        [Tooltip("hubLetterLabel: top line (\"Letter 1\"). hubKeyHint: second line, the place name (kept under its old name for the setup tools). hubStatusLabel: under the envelope.")]
        public TMP_Text hubLetterLabel, hubStatusLabel, hubKeyHint, hubInspectionHint, hubMovementHint;
        public RawImage hubEnvelopePreview;
        [Min(.05f)] public float distance = EnvelopeInspectionMotion.Distance;
        [SerializeField] private Chapter3DocumentId current;
        private enum Phase { Closed, Showing, Dragging, Snapping }
        private Phase phase;
        private ImPossible.CompactDistrict.LetterHubTutorial tutorial;
        private int tutorialGeneration;
        private bool InTutorial => tutorial != null && tutorial.IsActive;
        internal void SetTutorial(ImPossible.CompactDistrict.LetterHubTutorial value)
        { Close(); tutorial = value; tutorialGeneration = chapter != null ? chapter.Generation : -1; }
        private Chapter3Foundation.PresentationLease lease;
        private readonly InspectionInputAdapter input = new InspectionInputAdapter();
        private GameObject rig, shown;
        private Transform savedParent;
        private int savedSibling, blockedFrame;
        private Vector3 savedPosition, savedScale;
        private Quaternion savedRotation, dragStart;
        private Vector2 outsideStart;
        private float dragX, pixels, angle, snapFrom, snapTo, snapTime;
        private bool outside, outsideDragged, releaseRequired, suspended;
        private bool hintOutlineReady;
        private readonly ImPossible.CompactDistrict.LetterHubFade hubFade = new ImPossible.CompactDistrict.LetterHubFade();
        private Graphic cardBackground;
        private Color cardColor;
        private bool cardVisible;
        private RectTransform HubCard => hubLetterLabel != null ? hubLetterLabel.transform.parent as RectTransform : null;
        public bool IsOpen => phase != Phase.Closed && rig != null;
        public Chapter3DocumentId Current => current;

        public string BindingIssue
        {
            get
            {
                if (chapter == null || chapter.ViewCamera == null || hint == null || hintText == null)
                    return "Bind the chapter camera and Ch2 inspection hint UI.";
                if (blueHouseLetter == null) return "Bind the dedicated blue house scene letter, including its attached note.";
                if (hub == null || hubLetterLabel == null || hubStatusLabel == null || hubKeyHint == null ||
                    hubInspectionHint == null || hubMovementHint == null || hubEnvelopePreview == null || hubEnvelopePreview.texture == null)
                    return "Bind the saved single-letter Ch3 Hub and its blue house envelope preview.";
                foreach (var model in new[] { blueHouseLetter })
                    if (model.scene != gameObject.scene || !model.transform.IsChildOf(transform) || model == gameObject ||
                        model.GetComponentsInChildren<Renderer>(true).Length == 0 ||
                        model.GetComponentsInChildren<Collider>(true).Length != 0 ||
                        model.GetComponentsInChildren<Rigidbody>(true).Length != 0 ||
                        model.GetComponentsInChildren<Behaviour>(true).Length != 0)
                        return "Ch3 documents must be dedicated render-only children, without behaviours/physics.";
                return null;
            }
        }

        private void OnEnable()
        {
            if (chapter != null) chapter.ChapterResetting += ResetChapter;
            LocalizationManager.LanguageChanged += RefreshLanguage;
            HideDocuments(); SetHint(false); SetHub(false); RefreshLanguage(null);
        }
        private void LateUpdate()
        {
            bool available = chapter != null && chapter.isActiveAndEnabled && !chapter.IsPaused &&
                !chapter.SceneHandoffPending && string.IsNullOrEmpty(chapter.Diagnostic);
            bool inspectionOrIdle = available && (InTutorial || IsOpen || chapter.OwnedPresentationCount == 0);
            cardVisible = available && !IsOpen && (InTutorial || chapter.CanUseLetterHub);
            SetHub(cardVisible, inspectionOrIdle);
            if (cardBackground == null && HubCard != null && (cardBackground = HubCard.GetComponent<Graphic>()) != null)
                cardColor = cardBackground.color;
            ImPossible.CompactDistrict.LetterHubCards.Hover(cardBackground, cardColor, CardClickable &&
                ImPossible.CompactDistrict.LetterHubCards.PointerOver(HubCard));
        }

        private bool CardClickable => cardVisible && hub != null && hub.alpha > .9f && (!InTutorial || tutorial.CanInspect(1));
        private void ResetChapter(int _) => Close();
        private void Update()
        {
            if (chapter == null) { Close(); return; }
            if (IsOpen && ((InTutorial ? !chapter.IsCurrent(tutorialGeneration) : lease == null || !lease.IsCurrent) || shown == null || !chapter.enabled ||
                chapter.ViewCamera == null || !chapter.ViewCamera.isActiveAndEnabled)) { Close(); return; }
            if (chapter.IsPaused || Time.timeScale <= 0f)
            {
                outside = outsideDragged = false;
                releaseRequired = suspended = true;
                if (rig != null) rig.SetActive(false);
                SetHint(false); return;
            }
            if (rig != null) rig.SetActive(true);
            SetHint(IsOpen);
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (releaseRequired)
            {
                if ((keys == null || !keys.digit1Key.isPressed) &&
                    (mouse == null || !mouse.leftButton.isPressed))
                {
                    releaseRequired = false; blockedFrame = Time.frameCount;
                    if (suspended && phase == Phase.Dragging) BeginSnap();
                    suspended = false;
                }
                return;
            }
            if (Time.frameCount <= blockedFrame || chapter.controlGate != null && chapter.controlGate.InputConsumed) return;
            var requested = keys != null && keys.digit1Key.wasPressedThisFrame ?
                Chapter3DocumentId.BlueHouseLetter : Chapter3DocumentId.None;
            // Clicking the Hub card (cursor shown with Alt, or during the entry tutorial) works like pressing 1.
            if (requested == Chapter3DocumentId.None && !IsOpen && CardClickable &&
                ImPossible.CompactDistrict.LetterHubCards.PressedOn(HubCard))
                requested = Chapter3DocumentId.BlueHouseLetter;
            if (requested != Chapter3DocumentId.None)
            {
                if (InTutorial && !tutorial.CanInspect(1)) return;
                if (IsOpen && current == requested) CloseForPlayer();
                else Open(requested);
                return;
            }
            if (!IsOpen) return;
            if (phase == Phase.Snapping)
            {
                snapTime += Time.deltaTime;
                angle = EnvelopeInspectionMotion.Step(angle,
                    EnvelopeInspectionMotion.SnapTargetAtTime(snapFrom, snapTo, snapTime), Time.deltaTime);
                rig.transform.rotation = EnvelopeInspectionMotion.Rotation(dragStart, angle);
                if (snapTime >= EnvelopeInspectionMotion.SnapDuration && angle == snapTo) phase = Phase.Showing;
                return;
            }
            if (mouse == null) { if (phase == Phase.Dragging) BeginSnap(); return; }
            Vector2 pointer = mouse.position.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (phase == Phase.Showing && mouse.leftButton.wasPressedThisFrame)
            {
                if (overUi) return;
                if (EnvelopeInspectionMotion.ContainsPoint(rig.transform, chapter.ViewCamera, pointer))
                {
                    phase = Phase.Dragging; dragX = pointer.x; pixels = angle = 0f;
                    dragStart = rig.transform.rotation;
                }
                else { outside = true; outsideDragged = false; outsideStart = pointer; }
            }
            if (outside)
            {
                float slop = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 5f;
                outsideDragged |= !EnvelopeInspectionMotion.WithinClickSlop(outsideStart, pointer, slop);
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    bool close = !outsideDragged && !overUi &&
                        !EnvelopeInspectionMotion.ContainsPoint(rig.transform, chapter.ViewCamera, pointer);
                    outside = false;
                    if (close) CloseForPlayer();
                }
                return;
            }
            if (phase != Phase.Dragging) return;
            if (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame) pixels = pointer.x - dragX;
            if (!mouse.leftButton.isPressed) { BeginSnap(); return; }
            angle = EnvelopeInspectionMotion.Step(angle, EnvelopeInspectionMotion.DragTarget(pixels), Time.deltaTime);
            rig.transform.rotation = EnvelopeInspectionMotion.Rotation(dragStart, angle);
        }

        private void BeginSnap()
        { phase = Phase.Snapping; snapFrom = angle; snapTo = EnvelopeInspectionMotion.SnapTarget(pixels); if (Mathf.Abs(snapTo) > 90f) SharedAudioOneShot.Play(this, "letter.flip"); snapTime = 0f; }

        public bool TryOpen(Chapter3DocumentId id) => Open(id);
        private bool Open(Chapter3DocumentId id)
        {
            if (!isActiveAndEnabled || chapter == null ||
                (InTutorial ? !tutorial.CanInspect(1) : !chapter.CanUseLetterHub) ||
                id != Chapter3DocumentId.BlueHouseLetter) return false;
            if (IsOpen) return current == id;
            string issue = BindingIssue;
            if (issue != null) { Debug.LogError("Ch3 letter inspection: " + issue, this); return false; }
            if (!InTutorial)
            {
                var nextLease = chapter.AcquirePresentation(chapter.Generation);
                if (nextLease == null) return false;
                lease = nextLease;
            }
            current = id;
            shown = blueHouseLetter;
            var t = shown.transform;
            savedParent = t.parent; savedSibling = t.GetSiblingIndex();
            savedPosition = t.localPosition; savedRotation = t.localRotation; savedScale = t.localScale;
            rig = new GameObject("Ch3 Document View " + id);
            rig.transform.SetParent(chapter.ViewCamera.transform, false);
            rig.transform.SetPositionAndRotation(EnvelopeInspectionMotion.Position(chapter.ViewCamera.transform, distance),
                EnvelopeInspectionMotion.AddressFaceRotation(chapter.ViewCamera.transform));
            t.SetParent(rig.transform, true);
            t.localPosition = Vector3.zero; t.localRotation = savedRotation;
            shown.SetActive(true);
            phase = Phase.Showing; releaseRequired = true; blockedFrame = Time.frameCount;
            RefreshLanguage(null); SetHint(true);
            if (InTutorial) tutorial.Opened(1);
            input.ConsumeEscape(); chapter.controlGate.ConsumeInput();
            return true;
        }

        private void CloseForPlayer()
        {
            if (!IsOpen) return;
            Close(false);
            if (InTutorial) tutorial.PlayerClosed(1);
        }

        public void Close() => Close(true);
        private void Close(bool cancelled)
        {
            SharedAudioOneShot.StopOwned(this);
            bool wasOpen = IsOpen;
            if (shown != null)
            {
                shown.SetActive(false);
                var t = shown.transform;
                t.SetParent(savedParent, false); t.SetSiblingIndex(savedSibling);
                t.localPosition = savedPosition; t.localRotation = savedRotation; t.localScale = savedScale;
            }
            shown = null;
            if (rig != null) { rig.SetActive(false); Destroy(rig); }
            rig = null; current = Chapter3DocumentId.None; phase = Phase.Closed;
            outside = outsideDragged = suspended = false; releaseRequired = true; blockedFrame = Time.frameCount;
            HideDocuments(); SetHint(false);
            lease?.Dispose(); lease = null;
            input.ConsumeEscape();
            chapter?.controlGate?.ConsumeInput();
            if (cancelled && wasOpen && InTutorial) tutorial.InspectionCancelled();
        }
        private void HideDocuments()
        {
            foreach (var model in new[] { blueHouseLetter })
                if (model != null && model != gameObject && model.transform.IsChildOf(transform)) model.SetActive(false);
        }
        private void RefreshLanguage(string _)
        {
            if (hintText != null) hintText.text = string.Format(LocalizationManager.Get("ch2.letter_inspection.exit_hint"), 1);
            ImPossible.CompactDistrict.LetterHubCards.SplitLabel(LocalizationManager.Get("ch3.hub.letter"), out string title, out string place);
            if (hubLetterLabel != null) hubLetterLabel.text = title;
            if (hubStatusLabel != null) hubStatusLabel.text = LocalizationManager.Get("district.status.pending");
            if (hubKeyHint != null) hubKeyHint.text = place;
            if (hubInspectionHint != null) hubInspectionHint.text = LocalizationManager.Get("ch3.hub.inspect_hint");
            if (hubMovementHint != null) hubMovementHint.text = LocalizationManager.Get("ch3.hub.move_hint");
        }
        private void SetHub(bool visible, bool smooth = false) => hubFade.Apply(hub, visible, smooth);
        private void SetHint(bool visible)
        {
            if (hint == null) return;
            hint.alpha = visible ? 1f : 0f;
            hint.interactable = hint.blocksRaycasts = false;
            hint.gameObject.SetActive(visible);
            // This Canvas starts inactive, so TMP may not have run Awake during our Start.
            // Activate it before touching the material setter and cache TMP's own renderer.
            if (visible && !hintOutlineReady && hintText is TextMeshProUGUI label &&
                label.isActiveAndEnabled && label.fontSharedMaterial != null && label.canvasRenderer != null)
            {
                label.outlineWidth = .16f;
                hintOutlineReady = true;
            }
        }
        private void OnDisable()
        {
            if (chapter != null) chapter.ChapterResetting -= ResetChapter;
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            Close(); SetHub(false);
        }
    }
}
