using System;
using ImPossible.CompactDistrict;
using ImPossible.Localization;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ImPossible.Chapter3
{
    /// <summary>Owns comparison through black-screen handoff. Does not play or complete either ending.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-160)]
    public sealed class Chapter3FinalChoice : MonoBehaviour
    {
        public Chapter3FerryCostNote notes;
        [Min(.1f)] public float fadeSeconds = .6f;
        [Header("Comparison entrance")]
        [Min(.1f)] public float comparisonMoveSeconds = .9f;
        [Min(.05f)] public float comparisonButtonsFadeSeconds = .2f;
        public sealed class Submission
        {
            public Chapter3FinalRoute Route { get; }
            public int Generation { get; }
            public int SessionGeneration { get; }
            // Historical diagnostics only. The receiver maps Route to the PostOffice ending enum.
            public string VideoId => Route == Chapter3FinalRoute.FERRY ? "V10_A" : "V10_B";
            internal Submission(Chapter3FinalRoute route, int generation, int sessionGeneration)
            { Route = route; Generation = generation; SessionGeneration = sessionGeneration; }
        }
        public event Action<Submission> ChoiceCommitted;
        /// <summary>After fade. A receiver must synchronously TryClaimPresentation; otherwise DEV placeholder stays locked.</summary>
        public event Action<Submission> EndingRequested;
        public Submission Committed { get; private set; }
        public bool IsAwaitingEnding => phase == Phase.AwaitingEnding;
        public int CommitCount { get; private set; }
        public string Diagnostic { get; private set; } = "";
        private enum Phase { Closed, Comparing, Fading, AwaitingEnding, Claimed, Arranging }
        private Phase phase;
        private SharedGameSession session;
        private Chapter3Foundation chapter;
        private Chapter3Foundation.PresentationLease lease;
        private Chapter3NoteSnapshot first, second;
        private GameObject canvas;
        private CanvasGroup root;
        private CanvasGroup leftButtonGroup, rightButtonGroup;
        private RectTransform leftPaper, rightPaper, leftButtonRect, rightButtonRect;
        private TMP_Text leftTitle, rightTitle, placeholder;
        private TMP_Text[] leftRows, rightRows;
        private Chapter3FinalChoiceButton leftButton, rightButton;
        private TMP_Text leftLabel, rightLabel;
        private UnityEngine.UI.Image black, backdrop;
        private Vector2 paperSize;
        private struct PaperPose { public Vector2 position; public Vector3 scale; }
        private PaperPose leftStart, rightStart;
        private Color backdropStart;
        private bool subscribed, armed;
        private int releaseFrame, generation, sessionGeneration;
        private float fadeElapsed, comparisonElapsed;

        private bool Current => subscribed && chapter != null && chapter.IsCurrent(generation) &&
            session != null && session.RunGeneration == sessionGeneration && notes != null && notes.isActiveAndEnabled &&
            notes.AreNotesCurrent(first, second);
        public bool CanSelect => isActiveAndEnabled && phase == Phase.Comparing && Current && lease != null && lease.IsCurrent &&
            !chapter.IsPaused && Time.timeScale > 0f && armed && Time.frameCount > releaseFrame &&
            chapter.controlGate != null && !chapter.controlGate.InputConsumed;

        private void OnEnable() { if (notes != null) Bind(notes); }
        public void Bind(Chapter3FerryCostNote source)
        {
            if (subscribed && notes == source) return;
            Unbind(); notes = source;
            if (!isActiveAndEnabled || notes == null || notes.chapter == null) return;
            chapter = notes.chapter; session = SharedGameSession.Ensure();
            notes.BothNotesReady += BeginComparison;
            chapter.ChapterResetting += ResetChapter;
            session.RunResetting += ResetRun;
            LocalizationManager.LanguageChanged += RefreshLanguage;
            subscribed = true;
            session.State.BeginChapter3FinalChoice(chapter.Generation, session.RunGeneration);
            // Supports re-enabling the receiver while the source is still holding its completed presentation.
            if (notes.AreNotesCurrent(notes.CompletedNote, notes.CompletedHomeNote))
                BeginComparison(chapter.Generation, notes.CompletedNote, notes.CompletedHomeNote);
        }

        private void BeginComparison(int run, Chapter3NoteSnapshot go, Chapter3NoteSnapshot home)
        {
            if (phase != Phase.Closed || !subscribed || notes == null || !notes.AreNotesCurrent(go, home) || go.Generation != run) return;
            session.State.BeginChapter3FinalChoice(run, session.RunGeneration);
            if (go.Id != "ferry-cost" || home.Id != "home-consequence" || go.Entries.Count != 5 || home.Entries.Count != 5 ||
                session.State.FinalRoute != Chapter3FinalRoute.UNSET) return;
            string issue = notes.noteView != null ? notes.noteView.BindingIssue : "Missing shared note view.";
            if (issue == null && notes.noteView.rows.Length < 5) issue = "Bind all five shared note rows.";
            if (issue != null) { Diagnostic = issue; Debug.LogError("Ch3 choice: " + issue, this); return; }
            generation = run; sessionGeneration = session.RunGeneration; first = go; second = home;
            lease = chapter.AcquirePresentation(run, SharedCursorPolicy.Free);
            if (lease == null) return;
            try
            {
                BuildView();
                RefreshLanguage(null);
                // Sample both existing papers while the writing canvas and its docked first note still exist.
                Canvas.ForceUpdateCanvases();
                leftStart = CapturePaperPose(notes.noteView.DockedPaper != null
                    ? notes.noteView.DockedPaper : notes.noteView.paper.rectTransform);
                rightStart = CapturePaperPose(notes.noteView.paper.rectTransform);
                var previousBackdrop = notes.noteView.root.GetComponent<UnityEngine.UI.Image>();
                backdropStart = previousBackdrop != null ? previousBackdrop.color : new Color(0f, 0f, 0f, .48f);
            }
            catch { Cancel(); throw; }
            // The new lease exists before the old one is released, with no exploration frame between them.
            if (!notes.ReleaseCompletedPresentation(run)) { Cancel(); return; }
            phase = Phase.Arranging; comparisonElapsed = 0f; Diagnostic = ""; Disarm();
            SetRoot(true); Layout();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void BuildView()
        {
            if (canvas != null) return;
            canvas = DistrictDeliveryUI.Canvas(transform, "Ch3 Final Choice (Runtime)", 110, true);
            root = canvas.AddComponent<CanvasGroup>();
            backdrop = canvas.AddComponent<UnityEngine.UI.Image>();
            backdrop.color = new Color(0f, 0f, 0f, .65f); backdrop.raycastTarget = true;
            leftPaper = CopyPaper("FerryNote", out leftTitle, out leftRows);
            rightPaper = CopyPaper("HomeNote", out rightTitle, out rightRows);
            paperSize = notes.noteView.paper.rectTransform.rect.size;
            paperSize.y = paperSize.x * notes.noteView.paper.texture.height / notes.noteView.paper.texture.width;
            leftButton = CreateButton("FerryButton", Chapter3FinalRoute.FERRY, out leftLabel);
            rightButton = CreateButton("HomeButton", Chapter3FinalRoute.HOME, out rightLabel);
            leftButtonRect = (RectTransform)leftButton.transform; rightButtonRect = (RectTransform)rightButton.transform;
            leftButtonGroup = leftButton.gameObject.AddComponent<CanvasGroup>();
            rightButtonGroup = rightButton.gameObject.AddComponent<CanvasGroup>();
            foreach (var group in new[] { leftButtonGroup, rightButtonGroup })
            { group.alpha = 0f; group.interactable = group.blocksRaycasts = false; }
            var veil = DistrictDeliveryUI.Rect(canvas.transform, "EndingFade", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            veil.anchorMax = Vector2.one; veil.offsetMin = veil.offsetMax = Vector2.zero;
            black = veil.gameObject.AddComponent<UnityEngine.UI.Image>(); black.color = new Color(0, 0, 0, 0);
            black.raycastTarget = false;
            placeholder = DistrictDeliveryUI.Text(veil, "DevelopmentEndpoint", 26f);
            CopyFont(placeholder); placeholder.alignment = TextAlignmentOptions.Center;
            placeholder.gameObject.SetActive(false); SetRoot(false);
        }
        private RectTransform CopyPaper(string name, out TMP_Text heading, out TMP_Text[] rows)
        {
            var template = notes.noteView;
            var sourceTexts = template.paper.GetComponentsInChildren<TMP_Text>(true);
            var copy = Instantiate(template.paper.gameObject, canvas.transform, false);
            copy.name = name; copy.SetActive(true);
            var rect = (RectTransform)copy.transform;
            var aspect = copy.GetComponent<UnityEngine.UI.AspectRatioFitter>(); if (aspect != null) aspect.enabled = false;
            var texts = copy.GetComponentsInChildren<TMP_Text>(true);
            heading = texts[Array.IndexOf(sourceTexts, template.title)];
            rows = new TMP_Text[5];
            for (int i = 0; i < rows.Length; i++) rows[i] = texts[Array.IndexOf(sourceTexts, template.rows[i])];
            foreach (var graphic in copy.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) graphic.raycastTarget = false;
            foreach (var text in texts)
            {
                text.gameObject.SetActive(true); text.maxVisibleCharacters = int.MaxValue;
                text.enableAutoSizing = true; text.fontSizeMax = text.fontSize; text.fontSizeMin = text.fontSize * .6f;
                text.textWrappingMode = TextWrappingModes.Normal; text.overflowMode = TextOverflowModes.Overflow;
            }
            return rect;
        }
        private Chapter3FinalChoiceButton CreateButton(string name, Chapter3FinalRoute route, out TMP_Text label)
        {
            var rect = DistrictDeliveryUI.Rect(canvas.transform, name, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(450, 64), Vector2.zero);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = Color.white;
            var button = rect.gameObject.AddComponent<Chapter3FinalChoiceButton>();
            button.owner = this; button.targetGraphic = image;
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = new Color(.13f, .18f, .22f, 1f);
            colors.highlightedColor = new Color(.32f, .43f, .50f, 1f);
            colors.pressedColor = new Color(.08f, .12f, .16f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(.10f, .13f, .16f, .85f);
            colors.colorMultiplier = 1f; colors.fadeDuration = .12f;
            button.colors = colors; button.interactable = false;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(() => Commit(route));
            label = DistrictDeliveryUI.Text(rect, "Label", 24f); CopyFont(label);
            label.alignment = TextAlignmentOptions.Center; label.enableAutoSizing = true;
            label.fontSizeMin = 18f; label.fontSizeMax = 24f; return button;
        }
        private void CopyFont(TMP_Text text)
        { text.font = notes.noteView.title.font; text.fontSharedMaterial = notes.noteView.title.fontSharedMaterial; }
        private PaperPose CapturePaperPose(RectTransform source)
        {
            var parent = (RectTransform)canvas.transform;
            var corners = new Vector3[4]; source.GetWorldCorners(corners);
            var sourceCanvas = source.GetComponentInParent<Canvas>();
            Camera camera = sourceCanvas != null && sourceCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? sourceCanvas.worldCamera : null;
            var local = new Vector2[4];
            for (int i = 0; i < corners.Length; i++)
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
                    RectTransformUtility.WorldToScreenPoint(camera, corners[i]), null, out local[i]);
            // Convert via screen coordinates so the two canvases may use different CanvasScaler settings.
            return new PaperPose
            {
                position = (local[0] + local[2]) * .5f - parent.rect.center,
                scale = new Vector3(Vector2.Distance(local[0], local[3]) / Mathf.Max(1f, paperSize.x),
                    Vector2.Distance(local[0], local[1]) / Mathf.Max(1f, paperSize.y), 1f)
            };
        }
        private static float EntranceEase(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }
        private void Layout()
        {
            if (canvas == null) return;
            var area = ((RectTransform)canvas.transform).rect;
            float gap = 28f, margin = 24f, buttonHeight = 64f;
            float columnWidth = (area.width - margin * 2f - gap) * .5f;
            float scale = Mathf.Min(columnWidth / Mathf.Max(1f, paperSize.x),
                (area.height - margin * 2f - buttonHeight - 20f) / Mathf.Max(1f, paperSize.y));
            scale = Mathf.Max(.01f, scale);
            float width = paperSize.x * scale, height = paperSize.y * scale;
            float x = (columnWidth + gap) * .5f;
            bool arranging = phase == Phase.Arranging;
            float move = arranging ? EntranceEase(comparisonElapsed / Mathf.Max(.1f, comparisonMoveSeconds)) : 1f;
            float buttons = arranging ? Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01((comparisonElapsed - Mathf.Max(.1f, comparisonMoveSeconds)) /
                    Mathf.Max(.05f, comparisonButtonsFadeSeconds))) : 1f;
            backdrop.color = Color.Lerp(backdropStart, new Color(0f, 0f, 0f, .65f), move);
            for (int i = 0; i < 2; i++)
            {
                float center = i == 0 ? -x : x;
                var paper = i == 0 ? leftPaper : rightPaper;
                paper.anchorMin = paper.anchorMax = paper.pivot = new Vector2(.5f, .5f);
                var start = i == 0 ? leftStart : rightStart;
                paper.sizeDelta = paperSize;
                paper.localScale = Vector3.Lerp(start.scale, Vector3.one * scale, move);
                paper.anchoredPosition = Vector2.Lerp(start.position,
                    new Vector2(center, (buttonHeight + 20f) * .5f), move);
                var button = i == 0 ? leftButtonRect : rightButtonRect;
                button.sizeDelta = new Vector2(width, buttonHeight);
                button.anchoredPosition = new Vector2(center, -height * .5f - 10f);
                var group = i == 0 ? leftButtonGroup : rightButtonGroup;
                group.alpha = buttons;
                group.interactable = group.blocksRaycasts = phase == Phase.Comparing;
            }
        }

        private void Disarm()
        { armed = false; releaseFrame = Time.frameCount; leftButton?.Disarm(); rightButton?.Disarm(); }
        private void Update()
        {
            if (phase == Phase.Closed) return;
            if (!Current) { Cancel(); return; }
            if (chapter.IsPaused || Time.timeScale <= 0f)
            { Disarm(); SetRoot(false); return; }
            SetRoot(phase != Phase.Claimed);
            if (phase == Phase.Arranging)
            {
                comparisonElapsed += Time.deltaTime;
                if (comparisonElapsed < Mathf.Max(.1f, comparisonMoveSeconds) + Mathf.Max(.05f, comparisonButtonsFadeSeconds)) return;
                phase = Phase.Comparing;
                Disarm(); // Release any click held during the animation before accepting a new selection.
            }
            var keys = Keyboard.current; var mouse = Mouse.current;
            if (!armed && (mouse == null || !mouse.leftButton.isPressed) &&
                (keys == null || !keys.eKey.isPressed && !keys.escapeKey.isPressed && !keys.tabKey.isPressed) &&
                !chapter.controlGate.InputConsumed) { armed = true; releaseFrame = Time.frameCount; }
            bool selectable = CanSelect;
            if (leftButton != null) leftButton.interactable = rightButton.interactable = selectable;
            if (phase != Phase.Fading) return;
            fadeElapsed += Time.deltaTime;
            black.color = new Color(0, 0, 0, Mathf.Clamp01(fadeElapsed / Mathf.Max(.1f, fadeSeconds)));
            if (fadeElapsed < Mathf.Max(.1f, fadeSeconds)) return;
            // Keep the black cover while the sea tail finishes; loading would destroy its scene source.
            if (SharedAudioManager.IsFadingOut(gameObject.scene, "ch3.sea")) return;
            phase = Phase.AwaitingEnding;
            var request = Committed;
            Notify(EndingRequested, request);
            if (IsCurrent(request) && phase == Phase.AwaitingEnding)
            {
                Diagnostic = "DEV endpoint: no ending receiver claimed " + request.Route + ".";
                RefreshLanguage(null); placeholder.gameObject.SetActive(true);
                Debug.LogWarning("Ch3 choice: " + Diagnostic + " World remains locked; Tab opens Restart.", this);
            }
        }
        private void LateUpdate() { if (phase != Phase.Closed) Layout(); }
        private void Commit(Chapter3FinalRoute route)
        {
            if (!CanSelect || Committed != null) return;
            // Lock locally before shared-state callbacks can re-enter this controller.
            phase = Phase.Fading; Disarm(); leftButton.interactable = rightButton.interactable = false;
            var request = new Submission(route, generation, sessionGeneration); Committed = request;
            black.raycastTarget = true; chapter.controlGate.ConsumeInput();
            if (!session.State.TryCommitFinalChoice(route))
            { if (IsCurrent(request)) { Diagnostic = "Final choice state was already committed; restart the chapter.";
                phase = Phase.AwaitingEnding; black.color = Color.black; placeholder.text = Diagnostic; placeholder.gameObject.SetActive(true); } return; }
            if (!IsCurrent(request)) return;
            CommitCount++; fadeElapsed = 0f;
            Debug.Log("Ch3 choice committed: " + route + "; generation=" + generation +
                "; session=" + sessionGeneration + "; commits=" + CommitCount + ".", this);
            Notify(ChoiceCommitted, request);
        }
        public bool IsCurrent(Submission request) => request != null && ReferenceEquals(request, Committed) && Current &&
            request.Generation == generation && request.SessionGeneration == sessionGeneration;
        public bool TryClaimPresentation(Submission request, out Chapter3Foundation.PresentationLease ownedLease)
        {
            ownedLease = null;
            if (!IsCurrent(request) || phase != Phase.AwaitingEnding || chapter.IsPaused || lease == null || !lease.IsCurrent) return false;
            ownedLease = lease; lease = null; phase = Phase.Claimed; SetRoot(false);
            return true;
        }
        private void Notify(Action<Submission> handlers, Submission request)
        {
            if (handlers == null) return;
            foreach (Action<Submission> handler in handlers.GetInvocationList())
            {
                if (!IsCurrent(request)) break;
                try { handler(request); } catch (Exception ex) { Debug.LogException(ex, this); }
            }
        }
        private void SetRoot(bool visible)
        { if (root != null) { root.alpha = visible ? 1f : 0f; root.interactable = root.blocksRaycasts = visible; } }
        private void RefreshLanguage(string _)
        {
            if (canvas == null || first == null || second == null) return;
            Fill(first, leftTitle, leftRows); Fill(second, rightTitle, rightRows);
            leftLabel.text = LocalizationManager.Get("ch3.choice.ferry"); rightLabel.text = LocalizationManager.Get("ch3.choice.home");
            if (Committed != null) placeholder.text = LocalizationManager.Get("ch3.choice.dev") + "\n" +
                (Committed.Route == Chapter3FinalRoute.FERRY ? leftLabel.text : rightLabel.text);
        }
        private static void Fill(Chapter3NoteSnapshot snapshot, TMP_Text title, TMP_Text[] rows)
        {
            title.text = LocalizationManager.Get(snapshot.TitleKey);
            for (int i = 0; i < rows.Length; i++) rows[i].text = "•  " + LocalizationManager.Get(snapshot.Entries[i].TextKey);
        }
        private void ResetChapter(int _) => ResetRun();
        private void ResetRun()
        {
            // ChapterResetting also fires during normal unload. Persistent state belongs to explicit
            // Foundation.RestartChapter / SharedStateStore.Reset, never to presentation disposal.
            Cancel(); CommitCount = 0; Diagnostic = "";
        }
        private void Cancel()
        {
            phase = Phase.Closed; Committed = null; first = second = null; Disarm();
            lease?.Dispose(); lease = null;
            if (canvas != null) { canvas.SetActive(false); Destroy(canvas); }
            canvas = null; root = null; leftButton = rightButton = null;
            leftButtonGroup = rightButtonGroup = null;
            black = backdrop = null; placeholder = null; comparisonElapsed = 0f;
        }
        private void Unbind()
        {
            if (subscribed)
            {
                if (notes != null) notes.BothNotesReady -= BeginComparison;
                if (chapter != null) chapter.ChapterResetting -= ResetChapter;
                if (session != null) session.RunResetting -= ResetRun;
                LocalizationManager.LanguageChanged -= RefreshLanguage;
            }
            subscribed = false; Cancel();
        }
        private void OnDisable() => Unbind();
    }
}
