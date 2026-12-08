using System;
using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using ImPossible.CompactDistrict.Q1;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace ImPossible.CompactDistrict
{
    /// <summary>Compact letter-card helpers shared by the Ch2 and Ch3 Hubs.</summary>
    internal static class LetterHubCards
    {
        private static readonly Color HoverLift = new Color(.07f, .07f, .06f, .2f);

        /// <summary>"Letter 1 · Old Central Theatre" becomes a title line and a place line.</summary>
        public static void SplitLabel(string label, out string title, out string place)
        {
            label ??= string.Empty;
            int split = label.IndexOf('·');
            title = (split < 0 ? label : label.Substring(0, split)).Trim();
            place = split < 0 ? string.Empty : label.Substring(split + 1).Trim();
        }

        /// <summary>Cards answer the pointer only while the cursor is free (Alt peek, entry tutorial).</summary>
        public static bool PointerOver(RectTransform rect)
        {
            var mouse = Mouse.current;
            if (rect == null || mouse == null || Cursor.lockState == CursorLockMode.Locked || !rect.gameObject.activeInHierarchy)
                return false;
            var canvas = rect.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            canvas = canvas.rootCanvas;
            Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(rect, mouse.position.ReadValue(), eventCamera);
        }

        public static bool PressedOn(RectTransform rect) =>
            Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && PointerOver(rect);

        public static void Hover(UnityEngine.UI.Graphic background, Color baseColor, bool hovered)
        {
            if (background == null) return;
            Color target = hovered
                ? new Color(Mathf.Min(1f, baseColor.r + HoverLift.r), Mathf.Min(1f, baseColor.g + HoverLift.g),
                    Mathf.Min(1f, baseColor.b + HoverLift.b), Mathf.Min(1f, baseColor.a + HoverLift.a))
                : baseColor;
            background.color = Color.Lerp(background.color, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }
    }

    /// <summary>Both chapters fade letter Hub visibility without restarting an in-flight transition.</summary>
    internal sealed class LetterHubFade
    {
        private const float Duration = .25f;
        private CanvasGroup current;
        private float from, target, elapsed;

        public void Apply(CanvasGroup group, bool visible, bool smooth)
        {
            if (group == null) return;
            float destination = visible ? 1f : 0f;
            if (current != group)
            {
                current = group;
                from = target = group.alpha;
                elapsed = Duration;
            }
            group.interactable = group.blocksRaycasts = false;
            if (!smooth)
            {
                group.alpha = from = target = destination;
                elapsed = Duration;
                return;
            }
            if (!Mathf.Approximately(target, destination))
            {
                from = group.alpha;
                target = destination;
                elapsed = 0f;
            }
            elapsed = Mathf.Min(Duration, elapsed + Time.deltaTime);
            group.alpha = Mathf.Lerp(from, target, Mathf.SmoothStep(0f, 1f, elapsed / Duration));
        }
    }

    /// <summary>Shared, entry-local tutorial. Owns input until the authored Hub finishes docking.</summary>
    internal sealed class LetterHubTutorial
    {
        private enum Phase { Closed, WaitingOpen, Viewing, ReadyNext, Docking, Faulted }
        private Phase phase;
        private PlayerControlGate gate;
        private PlayerControlGate.Lease lease;
        private CanvasGroup hub;
        private RectTransform rect;
        private TMP_Text prompt, nextLabel;
        private UnityEngine.UI.Button next;
        private UnityEngine.EventSystems.EventTrigger pointer;
        private UnityEngine.EventSystems.EventTrigger.Entry pointerDown;
        private Func<bool> valid, blocked;
        private Action finished, confirmed, closeInspection;
        private Vector2 dockPosition;
        private Vector3 dockScale;
        private float scale, duration, elapsed;
        private int step, count, blockedFrame;
        private bool layoutSaved, armed, pressed;
        public bool IsActive => phase != Phase.Closed;
        public bool IsViewing => phase == Phase.Viewing;
        public int ExpectedNumber => step + 1;
        public bool CanInspect(int number) => IsActive && (phase == Phase.WaitingOpen || phase == Phase.Viewing) &&
            number == ExpectedNumber && CanInput;
        private bool CanInput => gate != null && !gate.InputConsumed && Time.frameCount > blockedFrame &&
            Time.timeScale > 0f && valid != null && valid() && blocked != null && !blocked() &&
            !gate.HasBlockingOwnerExcept(lease, ControlChannels.All);

        public void Begin(PlayerControlGate inputGate, CanvasGroup content, UnityEngine.UI.Button nextButton,
            TMP_Text buttonLabel, TMP_Text instruction, int letterCount, float enlargedScale, float dockSeconds,
            Func<bool> isValid, Func<bool> isBlocked, Action onFinished, Action onConfirmed, Action cancelInspection)
        {
            Cancel();
            gate = inputGate; hub = content; next = nextButton; prompt = instruction; nextLabel = buttonLabel;
            valid = isValid; blocked = isBlocked; finished = onFinished; confirmed = onConfirmed;
            closeInspection = cancelInspection; count = letterCount; step = 0; elapsed = 0f;
            scale = enlargedScale; duration = Mathf.Max(.1f, dockSeconds);
            lease = gate != null ? gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free) : null;
            gate?.ConsumeInput(); blockedFrame = Time.frameCount;
            rect = hub != null ? hub.transform as RectTransform : null;
            if (rect == null || rect.parent is not RectTransform || next == null || prompt == null ||
                nextLabel == null || next.transform.parent != rect.parent || count < 1 || lease == null)
            {
                phase = Phase.Faulted;
                if (next != null) next.gameObject.SetActive(false);
                Debug.LogError("Letter Hub tutorial: bind the saved Hub, sibling Next and independent instruction text. Use the existing chapter menu to recover; no tutorial completion was recorded.");
                return;
            }
            Canvas.ForceUpdateCanvases();
            dockPosition = rect.anchoredPosition; dockScale = rect.localScale; layoutSaved = true;
            phase = Phase.WaitingOpen;
            next.onClick.AddListener(ClickNext);
            pointer = next.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            if (pointer == null) pointer = next.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            pointerDown = new UnityEngine.EventSystems.EventTrigger.Entry
            { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
            pointerDown.callback.AddListener(PressNext);
            pointer.triggers.Add(pointerDown);
            LocalizationManager.LanguageChanged += RefreshLanguage;
            RefreshLanguage(null); RefreshDisplay(); Layout(0f);
        }

        public void Opened(int number)
        {
            if (phase != Phase.WaitingOpen || number != ExpectedNumber) return;
            phase = Phase.Viewing; gate?.ConsumeInput(); RefreshDisplay();
        }

        public void PlayerClosed(int number)
        {
            if (phase != Phase.Viewing || number != ExpectedNumber) return;
            step++;
            phase = step == count ? Phase.ReadyNext : Phase.WaitingOpen;
            armed = pressed = false; blockedFrame = Time.frameCount;
            gate?.ConsumeInput(); RefreshLanguage(null); RefreshDisplay();
        }

        // System cleanup is not a completed practice. If the view is interrupted, retry this same letter.
        public void InspectionCancelled()
        {
            if (phase != Phase.Viewing) return;
            phase = Phase.WaitingOpen; armed = pressed = false; blockedFrame = Time.frameCount;
            gate?.ConsumeInput(); RefreshDisplay();
        }

        public void Tick()
        {
            if (!IsActive) return;
            if (valid == null || !valid()) { Cancel(); return; }
            if (phase == Phase.Faulted) return;
            if (rect == null || next == null || prompt == null)
            {
                closeInspection?.Invoke(); phase = Phase.Faulted;
                Debug.LogError("Letter Hub tutorial: saved UI lost during entry; use the chapter menu to restart.");
                return;
            }
            if (!CanInput)
            {
                armed = pressed = false; next.interactable = false;
                return;
            }
            if (phase == Phase.Docking)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Layout(Mathf.SmoothStep(0f, 1f, t));
                if (t < 1f) return;
                var callback = finished;
                Cancel(); callback?.Invoke();
                return;
            }
            Layout(0f);
            if (phase == Phase.ReadyNext)
            {
                if (Mouse.current != null && !Mouse.current.leftButton.isPressed) armed = true;
                next.interactable = armed;
            }
        }

        private void PressNext(UnityEngine.EventSystems.BaseEventData data)
        {
            pressed = phase == Phase.ReadyNext && armed && CanInput &&
                data is UnityEngine.EventSystems.PointerEventData p &&
                p.button == UnityEngine.EventSystems.PointerEventData.InputButton.Left;
        }
        private void ClickNext()
        {
            bool accept = phase == Phase.ReadyNext && pressed && armed && CanInput;
            pressed = false;
            if (!accept) return;
            phase = Phase.Docking; gate.ConsumeInput(); RefreshDisplay(); confirmed?.Invoke();
        }
        private void RefreshLanguage(string _)
        {
            if (prompt != null) prompt.text = string.Format(LocalizationManager.Get("chapter.tutorial.open_letter"), ExpectedNumber);
            if (nextLabel != null) nextLabel.text = LocalizationManager.Get("district.hub.continue");
        }
        private void RefreshDisplay()
        {
            if (next != null) { next.interactable = false; next.gameObject.SetActive(phase == Phase.ReadyNext); }
            if (prompt != null) prompt.gameObject.SetActive(phase == Phase.WaitingOpen);
            if (hub != null) hub.interactable = hub.blocksRaycasts = false;
        }
        private void Layout(float progress)
        {
            var parent = (RectTransform)rect.parent;
            Vector2 size = rect.rect.size;
            float fit = Mathf.Min((parent.rect.width - 48f) / Mathf.Max(1f, size.x * Mathf.Abs(dockScale.x)),
                (parent.rect.height - 128f) / Mathf.Max(1f, size.y * Mathf.Abs(dockScale.y)));
            Vector3 enlarged = dockScale * Mathf.Min(Mathf.Max(1.01f, scale), Mathf.Max(.1f, fit));
            Vector2 anchor = parent.rect.min + Vector2.Scale(parent.rect.size, rect.anchorMin);
            Vector2 centered = parent.rect.center - anchor - Vector2.Scale(rect.rect.center, (Vector2)enlarged);
            rect.anchoredPosition = Vector2.Lerp(centered, dockPosition, progress);
            rect.localScale = Vector3.Lerp(enlarged, dockScale, progress);
            var below = new Vector3(parent.rect.center.x, parent.rect.center.y - size.y * Mathf.Abs(enlarged.y) * .5f - 36f, 0f);
            next.transform.localPosition = below;
            prompt.transform.localPosition = below;
        }
        public void Cancel()
        {
            phase = Phase.Closed;
            closeInspection?.Invoke(); closeInspection = null;
            if (layoutSaved && rect != null) { rect.anchoredPosition = dockPosition; rect.localScale = dockScale; }
            layoutSaved = false;
            if (next != null) { next.onClick.RemoveListener(ClickNext); next.interactable = false; next.gameObject.SetActive(false); }
            if (pointer != null && pointerDown != null) pointer.triggers.Remove(pointerDown);
            if (prompt != null) prompt.gameObject.SetActive(false);
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            gate?.ConsumeInput(); lease?.Dispose(); lease = null;
            gate = null; valid = blocked = null; finished = confirmed = null;
            armed = pressed = false;
        }


    }

    public sealed class DistrictDeliveryHub : MonoBehaviour
    {
        [Serializable]
        private sealed class LetterCard
        {
            public DeliveryTaskId id;
            [Tooltip("Top line, e.g. \"Letter 1\".")] public TextMeshProUGUI letterLabel;
            [Tooltip("Under the envelope: Pending until the Delivered stamp lands.")] public TextMeshProUGUI statusLabel;
            [FormerlySerializedAs("keyHint"), Tooltip("Second line: the place name.")] public TextMeshProUGUI placeLabel;
            [Tooltip("Optional Delivered stamp, hidden while pending. With a text child it is stamped as its own object " +
                "(e.g. over the card centre); without one the status line turns into the stamp inside this frame.")]
            public RectTransform stampFrame;

            public LetterCard(DeliveryTaskId task) { id = task; }
        }

        private enum CardPhase { Shown, StampQueued, Stamping, Gone }

        /// <summary>Runtime look of one saved card, captured once so a run reset restores the authored card.</summary>
        private sealed class CardState
        {
            public CardPhase phase;
            public float time;
            public bool stamped;
            public RectTransform root;
            public CanvasGroup group;
            public UnityEngine.UI.LayoutElement layout;
            public UnityEngine.UI.Graphic background;
            public UnityEngine.UI.Graphic[] frame;
            public Color[] frameColors;
            public TextMeshProUGUI stampText;
            public Color backgroundColor, statusColor;
            public float minHeight, preferredHeight;
        }

        // Pending fades, the stamp drops and settles, holds, then the card fades and its row closes.
        private const float PendingOut = .12f, StampDrop = .2f, StampSettle = .16f, CardFade = .45f, RowCollapse = .3f;
        private const float StampAngle = -8f, StampStartScale = 2f;
        private static readonly Color StampInk = new Color(.86f, .28f, .22f, 1f);
        private CardState[] states;
        private bool cardsVisible;

        [Header("Saved scene Hub (no runtime UI generation)")]
        [SerializeField] private Q1DeliveryController owner;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private LetterCard[] cards =
        {
            new LetterCard(DeliveryTaskId.Q1),
            new LetterCard(DeliveryTaskId.RoseBadge)
        };

        private SharedGameSession session;
        private bool subscribed;
        private bool bindingsValid;
        private bool bindingsDirty;
        private string reportedIssue;

        [Header("Street entry presentation")]
        [SerializeField] private TextMeshProUGUI continueHint;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private TMP_Text tutorialHint;
        [SerializeField, Min(1.01f)] private float entryScale = 1.6f;
        [SerializeField, Min(0.1f)] private float dockDuration = 0.6f;
        [Header("Delivered stamp")]
        [Tooltip("Seconds the Delivered stamp stays after the Delivery successful button before the card fades out.")]
        [SerializeField, Min(0f)] private float deliveredHold = 4f;
        private readonly LetterHubTutorial tutorial = new LetterHubTutorial();
        private readonly LetterHubFade hubFade = new LetterHubFade();
        public bool IsEntryBusy => tutorial.IsActive;
        internal LetterHubTutorial Tutorial => tutorial;
        public event Action EntryConfirmed;

        public void BeginEntry(PlayerControlGate gate, DistrictStampedLetterInspectionController inspection, Action finished)
        {
            CancelEntry();
            ValidateBindings();
            if (!bindingsValid)
            {
                Debug.LogError("DistrictDeliveryHub: invalid base Hub; using the existing entry recovery.", this);
                gate?.ConsumeInput(); finished?.Invoke(); return;
            }
            Refresh();
            int generation = ImPossible.Shared.Session.GameSessionState.Generation;
            if (inspection != null) inspection.SetTutorial(tutorial);
            tutorial.Begin(gate, content, continueButton, continueHint, tutorialHint, 2, entryScale, dockDuration,
                () => bindingsValid && isActiveAndEnabled && owner != null && owner.CanRunEntryTutorial &&
                    generation == ImPossible.Shared.Session.GameSessionState.Generation,
                () => CompactDistrictDemoController.BlocksInputFor(this), finished,
                () => EntryConfirmed?.Invoke(), () => { if (inspection != null) inspection.Close(); });
            if (inspection == null) Debug.LogError("DistrictDeliveryHub: bind the existing stamped letter inspection controller; tutorial cannot complete.", this);
            SetVisible(true);
        }

        public void CancelEntry() => tutorial.Cancel();

        /// <summary>Shows every card that is still pending. Delivered cards stay gone without replaying the stamp.</summary>
        public void ShowBothCards()
        {
            if (cards == null) return;
            if (Application.isPlaying)
            {
                if (bindingsDirty) ValidateBindings();
                SyncCards(true);
                Refresh();
                return;
            }
            foreach (var card in cards)
                if (card?.letterLabel != null) card.letterLabel.transform.parent.gameObject.SetActive(true);
        }

        /// <summary>Display number of the pending card clicked this frame, or 0.</summary>
        internal int PressedCardNumber()
        {
            if (!Application.isPlaying || !bindingsValid || states == null || !cardsVisible || content.alpha < .9f) return 0;
            for (int i = 0; i < cards.Length; i++)
                if (Clickable(i) && LetterHubCards.PressedOn(states[i].root))
                    return DistrictDeliveryCatalog.DisplayNumber(cards[i].id);
            return 0;
        }

        private bool Clickable(int index)
        {
            if (states[index].phase != CardPhase.Shown || !DistrictDeliverySession.CanInspect(cards[index].id)) return false;
            return !tutorial.IsActive || tutorial.CanInspect(DistrictDeliveryCatalog.DisplayNumber(cards[index].id));
        }

        public void Configure(Q1DeliveryController controller)
        {
            owner = controller;
            ValidateBindings();
            SyncCards(true);
            Refresh();
            UpdateVisibility();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            session = SharedGameSession.Ensure();
            if (!subscribed)
            {
                session.State.Changed += StateChanged;
                session.RunReset += ResetCards;
                session.RunResetting += CancelEntry;
                LocalizationManager.LanguageChanged += LanguageChanged;
                subscribed = true;
            }
            ValidateBindings();
            SyncCards(true);
            Refresh();
            UpdateVisibility();
        }

        // Inspector edits are validated on the main thread, not in the serialization callback.
        private void OnValidate() { bindingsDirty = true; }

        private void ValidateBindings()
        {
            bindingsDirty = false;
            string issue = BindingIssue();
            bindingsValid = issue == null;
            if (issue != null && issue != reportedIssue)
                Debug.LogWarning("DistrictDeliveryHub: " + issue + " Assign the saved scene UI; no replacement Hub was generated.", this);
            reportedIssue = issue;
            if (!bindingsValid) SetVisible(false);
        }

        private string BindingIssue()
        {
            if (owner == null) return "Owner is missing.";
            if (content == null) return "Hub Content CanvasGroup is missing.";
            if (content.transform == transform || !content.transform.IsChildOf(transform))
                return "Hub Content must be a child of the Hub behaviour, so hiding it cannot disable the behaviour.";
            if (cards == null || cards.Length != DistrictDeliveryCatalog.Active.Count) return "Cards must contain exactly Cinema Q1 and RoseBadge Q2.";
            for (int i = 0; i < cards.Length; i++)
            {
                LetterCard card = cards[i];
                if (card == null || card.id != DistrictDeliveryCatalog.Active[i]) return "Card " + (i + 1) + " has an incorrect QID.";
                if (card.letterLabel == null) return card.id + " Letter Label is missing.";
                if (card.statusLabel == null) return card.id + " Status Label is missing.";
                if (card.placeLabel == null) return card.id + " Place Label is missing.";
                if (!card.letterLabel.transform.IsChildOf(content.transform) ||
                    !card.statusLabel.transform.IsChildOf(content.transform) || !card.placeLabel.transform.IsChildOf(content.transform))
                    return card.id + " labels must belong to Hub Content.";
                if (card.letterLabel == card.statusLabel || card.letterLabel == card.placeLabel || card.statusLabel == card.placeLabel)
                    return card.id + " needs separate title, status and place labels.";
                Transform cardRoot = card.letterLabel.transform.parent;
                if (!(cardRoot is RectTransform) || cardRoot == content.transform)
                    return card.id + " labels must sit on their own card under Hub Content.";
                if (card.statusLabel.transform.parent != cardRoot || card.placeLabel.transform.parent != cardRoot ||
                    card.stampFrame != null && card.stampFrame.parent != cardRoot)
                    return card.id + " labels and stamp frame must belong to the same card.";
                for (int previous = 0; previous < i; previous++)
                    if (cards[previous].letterLabel.transform.parent == cardRoot)
                        return card.id + " must not share another card's labels.";
            }
            return null;
        }

        private void Refresh()
        {
            if (continueHint != null) continueHint.text = LocalizationManager.Get("district.hub.continue");
            if (bindingsDirty) ValidateBindings();
            if (!bindingsValid) return;
            for (int i = 0; i < cards.Length; i++)
            {
                LetterCard card = cards[i];
                DeliveryStatus status = DistrictDeliverySession.Status(card.id);
                // A delivered card keeps saying Pending until the player actually sees the stamp land.
                if (status == DeliveryStatus.Delivered && states != null && !states[i].stamped) status = DeliveryStatus.Pending;
                string statusKey = status == DeliveryStatus.Delivered ? "district.status.delivered" :
                    status == DeliveryStatus.AwaitingReturn ? "district.status.return" :
                    status == DeliveryStatus.NotDelivered ? "district.status.not_delivered" : "district.status.pending";
                LetterHubCards.SplitLabel(LocalizationManager.Get(DistrictDeliveryCatalog.ContentPrefix(card.id) + ".label"),
                    out string title, out string place);
                card.letterLabel.text = title;
                card.placeLabel.text = place;
                card.statusLabel.text = LocalizationManager.Get(statusKey);
                if (states != null && i < states.Length && states[i].stampText != null)
                    states[i].stampText.text = LocalizationManager.Get("district.status.delivered");
            }
        }

        private void StateChanged(string _)
        {
            SyncCards(false);
            Refresh();
        }

        private void ResetCards()
        {
            SyncCards(true);
            Refresh();
        }

        private void LanguageChanged(string _) => Refresh();

        private void LateUpdate()
        {
            if (bindingsDirty)
            {
                ValidateBindings();
                SyncCards(true);
                Refresh();
            }
            UpdateVisibility();
            UpdateCards();
            tutorial.Tick();
        }

        private bool HasRemainingCards
        {
            get
            {
                if (states == null) return true;
                foreach (var state in states) if (state.phase != CardPhase.Gone) return true;
                return false;
            }
        }

        private void EnsureStates()
        {
            if (states != null && states.Length == cards.Length)
            {
                bool same = true;
                for (int i = 0; i < cards.Length; i++) same &= states[i].root == cards[i].letterLabel.transform.parent;
                if (same) return;
            }
            states = new CardState[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var root = (RectTransform)cards[i].letterLabel.transform.parent;
                var state = new CardState
                {
                    root = root,
                    group = root.GetComponent<CanvasGroup>(),
                    layout = root.GetComponent<UnityEngine.UI.LayoutElement>(),
                    background = root.GetComponent<UnityEngine.UI.Graphic>(),
                    frame = cards[i].stampFrame != null
                        ? cards[i].stampFrame.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)
                        : Array.Empty<UnityEngine.UI.Graphic>(),
                    stampText = cards[i].stampFrame != null
                        ? cards[i].stampFrame.GetComponentInChildren<TextMeshProUGUI>(true) : null,
                    statusColor = cards[i].statusLabel.color
                };
                state.frameColors = new Color[state.frame.Length];
                for (int f = 0; f < state.frame.Length; f++) state.frameColors[f] = state.frame[f].color;
                if (state.group == null) Debug.LogWarning("DistrictDeliveryHub: add a CanvasGroup to " + root.name + " so its card can fade out.", root);
                else state.group.interactable = state.group.blocksRaycasts = false;
                if (state.background != null) state.backgroundColor = state.background.color;
                if (state.layout != null) { state.minHeight = state.layout.minHeight; state.preferredHeight = state.layout.preferredHeight; }
                states[i] = state;
                RestoreShown(i);
            }
        }

        /// <summary>Immediate sync shows pending cards and drops delivered ones. Otherwise a new delivery queues its stamp.</summary>
        private void SyncCards(bool immediate)
        {
            if (!Application.isPlaying || !bindingsValid) return;
            EnsureStates();
            for (int i = 0; i < cards.Length; i++)
            {
                CardState state = states[i];
                bool delivered = DistrictDeliverySession.Status(cards[i].id) == DeliveryStatus.Delivered;
                if (!delivered) { if (state.phase != CardPhase.Shown) RestoreShown(i); }
                else if (immediate) { if (state.phase != CardPhase.Gone) SetGone(i, false); }
                else if (state.phase == CardPhase.Shown) { state.phase = CardPhase.StampQueued; state.time = 0f; }
            }
        }

        private void RestoreShown(int index)
        {
            CardState state = states[index];
            state.phase = CardPhase.Shown; state.time = 0f; state.stamped = false;
            state.root.gameObject.SetActive(true);
            state.root.localScale = Vector3.one;
            if (state.group != null) state.group.alpha = 1f;
            if (state.layout != null) { state.layout.minHeight = state.minHeight; state.layout.preferredHeight = state.preferredHeight; }
            if (state.background != null) state.background.color = state.backgroundColor;
            ApplyStamp(index, 0f, 1f, 0f, false);
            ApplyPending(index, 1f, 1f);
        }

        // The last card keeps its row so the whole Hub fades out in one piece instead of shrinking first.
        private void SetGone(int index, bool keepRow)
        {
            CardState state = states[index];
            state.phase = CardPhase.Gone; state.stamped = true;
            state.root.localScale = Vector3.one;
            if (keepRow) { if (state.group != null) state.group.alpha = 0f; return; }
            state.root.gameObject.SetActive(false);
            if (state.layout != null) { state.layout.minHeight = state.minHeight; state.layout.preferredHeight = state.preferredHeight; }
        }

        private void ApplyPending(int index, float alpha, float scale)
        {
            RectTransform label = cards[index].statusLabel.rectTransform;
            Color color = states[index].statusColor;
            color.a *= alpha;
            label.localRotation = Quaternion.identity;
            label.localScale = new Vector3(scale, scale, 1f);
            cards[index].statusLabel.color = color;
        }

        private void ApplyStamp(int index, float alpha, float scale, float angle, bool visible)
        {
            LetterCard card = cards[index];
            CardState state = states[index];
            var rotation = Quaternion.Euler(0f, 0f, angle);
            var size = new Vector3(scale, scale, 1f);
            if (state.stampText == null)
            {
                // Layouts without their own stamp text turn the status line itself into the stamp.
                card.statusLabel.rectTransform.localRotation = rotation;
                card.statusLabel.rectTransform.localScale = size;
                card.statusLabel.color = new Color(StampInk.r, StampInk.g, StampInk.b, alpha);
            }
            if (card.stampFrame == null) return;
            card.stampFrame.gameObject.SetActive(visible);
            card.stampFrame.localRotation = rotation;
            card.stampFrame.localScale = size;
            for (int i = 0; i < state.frame.Length; i++)
            {
                Color color = state.frameColors[i];
                color.a *= alpha;
                state.frame[i].color = color;
            }
        }

        private void UpdateCards()
        {
            if (!Application.isPlaying || !bindingsValid || states == null) return;
            // Stamps only advance while the player can actually see the Hub, so none is missed behind a story.
            bool presenting = cardsVisible && content.alpha > .98f && !tutorial.IsActive;
            for (int i = 0; i < cards.Length; i++)
            {
                CardState state = states[i];
                if (state.phase == CardPhase.StampQueued && presenting) { state.phase = CardPhase.Stamping; state.time = 0f; }
                if (state.phase == CardPhase.Stamping && presenting) AnimateStamp(i, Time.deltaTime);
                if (state.phase == CardPhase.Shown)
                    LetterHubCards.Hover(state.background, state.backgroundColor,
                        cardsVisible && content.alpha > .9f && Clickable(i) && LetterHubCards.PointerOver(state.root));
            }
        }

        private void AnimateStamp(int index, float deltaTime)
        {
            CardState state = states[index];
            state.time += deltaTime;
            float t = state.time;
            if (t < PendingOut)
            {
                float fade = t / PendingOut;
                ApplyPending(index, 1f - fade, 1f - .15f * fade);
                return;
            }
            if (!state.stamped)
            {
                state.stamped = true;
                // A separate stamp lands over the card, so the Pending line under the envelope stays cleared.
                if (state.stampText != null) ApplyPending(index, 0f, 1f);
                Refresh();
            }
            float stamp = t - PendingOut;
            if (stamp < StampDrop)
            {
                float k = stamp / StampDrop, fall = k * k * k;
                ApplyStamp(index, Mathf.Clamp01(k * 2.5f), Mathf.Lerp(StampStartScale, .9f, fall),
                    Mathf.Lerp(-18f, StampAngle, fall), true);
                return;
            }
            if (stamp < StampDrop + StampSettle)
            {
                float k = (stamp - StampDrop) / StampSettle;
                ApplyStamp(index, 1f, Mathf.Lerp(.9f, 1f, 1f - (1f - k) * (1f - k)), StampAngle, true);
                state.root.localScale = Vector3.one * (1f + .04f * Mathf.Sin(Mathf.PI * k));
                return;
            }
            ApplyStamp(index, 1f, 1f, StampAngle, true);
            state.root.localScale = Vector3.one;

            float landed = PendingOut + StampDrop + StampSettle;
            // The hold counts from the Delivery successful button, so the stamp stays while that popup is read.
            if (owner != null && owner.IsDeliverySuccessOpen) { state.time = landed; return; }
            float leave = landed + deliveredHold;
            if (t < leave) return;
            bool last = true;
            for (int i = 0; i < states.Length; i++) last &= i == index || states[i].phase == CardPhase.Gone;
            if (last) { SetGone(index, true); return; }
            if (t < leave + CardFade)
            {
                if (state.group != null) state.group.alpha = 1f - Mathf.SmoothStep(0f, 1f, (t - leave) / CardFade);
                return;
            }
            if (state.group != null) state.group.alpha = 0f;
            float collapse = Mathf.Clamp01((t - leave - CardFade) / RowCollapse);
            if (state.layout != null)
            {
                float height = Mathf.Lerp(state.preferredHeight, 0f, Mathf.SmoothStep(0f, 1f, collapse));
                state.layout.minHeight = Mathf.Min(state.minHeight, height);
                state.layout.preferredHeight = height;
            }
            if (collapse >= 1f) SetGone(index, false);
        }

        private void UpdateVisibility()
        {
            bool available = bindingsValid && isActiveAndEnabled && owner != null && owner.isActiveAndEnabled &&
                DistrictDeliverySession.BagEquipped && !StreetChapterTwoIntroController.BlocksFor(this);
            if (available)
                foreach (var inspection in FindObjectsByType<ObjectInspectionPresenter>(FindObjectsSortMode.None))
                    if (inspection.gameObject.scene == gameObject.scene && inspection.IsOpen) { available = false; break; }
            if (available)
                foreach (var sequence in FindObjectsByType<SharedSequencePresenter>(FindObjectsSortMode.None))
                    if (sequence.gameObject.scene == gameObject.scene && sequence.IsPlaying) { available = false; break; }
            bool readingLetter = tutorial.IsViewing;
            if (available && !readingLetter)
                foreach (var inspection in FindObjectsByType<DistrictStampedLetterInspectionController>(FindObjectsSortMode.None))
                    if (inspection.gameObject.scene == gameObject.scene && inspection.IsOpen) { readingLetter = true; break; }
            cardsVisible = available && !readingLetter;
            // Inspection fades in either tutorial or exploration. Capture/story/lifecycle hiding stays immediate.
            // Once every letter is delivered the whole Hub fades away for good.
            SetVisible(cardsVisible && HasRemainingCards, available);
        }

        private void SetVisible(bool visible, bool smooth = false) => hubFade.Apply(content, visible, smooth);

        private void OnDisable()
        {
            if (!Application.isPlaying && !subscribed) return;
            CancelEntry();
            if (subscribed)
            {
                if (session != null)
                {
                    session.State.Changed -= StateChanged;
                    session.RunReset -= ResetCards;
                    session.RunResetting -= CancelEntry;
                }
                LocalizationManager.LanguageChanged -= LanguageChanged;
                subscribed = false;
            }
            session = null;
            SetVisible(false);
        }
    }
}
