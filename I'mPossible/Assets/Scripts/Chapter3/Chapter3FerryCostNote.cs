using System;
using ImPossible.CompactDistrict;
using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Dialogue;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.Chapter3
{
    /// <summary>Two sources converge on continuous cost and home notes. Never buys a ticket or chooses an ending.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-175)]
    public sealed class Chapter3FerryCostNote : MonoBehaviour
    {
        public Chapter3Foundation chapter;
        public Chapter3BlueHouseInvestigation investigation;
        public Chapter3LetterInspection letters;
        public Chapter3InteractionTarget timetableTarget, ticketSellerTarget;
        public Transform ticketLookAnchor, ticketConversationFacing;
        public DialogueSequencePlayer dialogue;
        public SubtitlePresenter subtitles;
        [SerializeField] private DistrictConversationPanel ticketPanel = new DistrictConversationPanel();
        public CanvasGroup timetable;
        public TMP_Text timetableTitle, timetableBody, timetableCloseLabel, noteCloseLabel, ticketNextLabel;
        // Keep old serialized bindings only to hide the retired custom subtitle bar in existing scenes.
        [HideInInspector] public CanvasGroup monologue;
        [HideInInspector] public TMP_Text monologueBody;
        public UnityEngine.UI.Button timetableClose, noteClose;
        public Chapter3NoteView noteView;
        [Tooltip("Disable only for the task-5 DEV endpoint preview; normal play installs the PostOffice receiver.")]
        public bool installPostOfficeEndingReceiver = true;
        public DialogueLine[] ticketLines = Array.Empty<DialogueLine>();
        public Chapter3NoteDefinition costNote = Chapter3NoteDefinition.FerryCost();
        // NPC panel pagination owns its eight-second timer; retain the old serialized value for compatibility.
        [HideInInspector] public float secondsPerThought = 4.5f;
        [Min(0f)] public float timetableMinimumSeconds = 1f;
        private enum Phase { Closed, Timetable, TicketSeller, Writing, Completed, WritingHome, DockingFirstNote }
        [SerializeField] private Phase phase;
        [SerializeField] private bool firstNoteCompleted;
        [SerializeField] private bool homeNoteStarted, homeNoteCompleted;
        [SerializeField] private int readyNotifications;
        [SerializeField] private int currentTicketLine = -1, completionNotifications;
        [SerializeField, TextArea] private string diagnostic;
        private SharedGameSession session;
        private Chapter3Foundation.PresentationLease lease;
        private readonly InspectionInputAdapter input = new InspectionInputAdapter();
        private Chapter3InteractionTarget source;
        private int operation, run, sessionRun, openedFrame;
        private float timetableElapsed;
        private bool inputReleased, sellerPoseCaptured;
        private Quaternion sellerRotation;
        private string owner;
        private readonly Chapter3NoteDefinition homeNote = Chapter3NoteDefinition.HomeConsequence();
        public bool FirstNoteCompleted => firstNoteCompleted;
        public Chapter3NoteSnapshot CompletedNote { get; private set; }
        public bool HomeNoteStarted => homeNoteStarted;
        public bool HomeNoteCompleted => homeNoteCompleted;
        public Chapter3NoteSnapshot CompletedHomeNote { get; private set; }
        public int CompletionNotifications => completionNotifications;
        public int ReadyNotifications => readyNotifications;
        public string Diagnostic => diagnostic;
        /// <summary>Observational milestone; the same presentation docks the first note, then starts the home note.</summary>
        public event Action<int, Chapter3NoteSnapshot> FirstNoteFinished;
        /// <summary>Acquire the comparison's lease, then call ReleaseCompletedPresentation(generation) in this callback.</summary>
        public event Action<int, Chapter3NoteSnapshot, Chapter3NoteSnapshot> BothNotesReady;

        private void OnEnable()
        {
            session = SharedGameSession.Ensure(); session.RunResetting += ResetSession;
            if (chapter != null)
            { chapter.InteractionRequested += HandleInteraction; chapter.ChapterResetting += ResetChapter; }
            if (dialogue != null && subtitles != null)
            {
                dialogue.Configure(subtitles);
                dialogue.ConfigureConversationText(value => ticketPanel.SetText(dialogue,
                    IsWritingNote && !string.IsNullOrEmpty(value) ? "<color=#7DD3FC>me</color>: " + value : value));
            }
            ticketPanel?.Configure(chapter != null ? chapter.controlGate : null);
            if (timetableClose != null) timetableClose.onClick.AddListener(CloseTimetable);
            if (noteClose != null) noteClose.onClick.AddListener(DismissCompletedNote);
            LocalizationManager.LanguageChanged += RefreshLanguage;
            HideViews(); RefreshLanguage(null);
            // Bind the final stage from the scene's existing references; no scene migration or duplicate text data.
            var finalChoice = GetComponent<Chapter3FinalChoice>();
            if (finalChoice == null) finalChoice = gameObject.AddComponent<Chapter3FinalChoice>();
            finalChoice.notes = this;
            if (finalChoice.isActiveAndEnabled) finalChoice.Bind(this);
            if (installPostOfficeEndingReceiver)
            {
                var receiver = GetComponent<Chapter3PostOfficeEndingReceiver>();
                if (receiver == null) receiver = gameObject.AddComponent<Chapter3PostOfficeEndingReceiver>();
                receiver.choice = finalChoice;
                if (receiver.isActiveAndEnabled) receiver.Bind(finalChoice);
            }
        }

        public string BindingIssue()
        {
            if (chapter == null || investigation == null || investigation.chapter != chapter || letters == null ||
                timetableTarget == null || ticketSellerTarget == null || timetableTarget.chapter != chapter ||
                ticketSellerTarget.chapter != chapter || timetableTarget.targetId != Chapter3TargetId.FerryTimetable ||
                ticketSellerTarget.targetId != Chapter3TargetId.FerryTicketSeller ||
                !chapter.ContainsTarget(timetableTarget) || !chapter.ContainsTarget(ticketSellerTarget))
                return "Bind this chapter, blue-house clue owner, TimeSign target and ticket seller target.";
            if (timetableTarget.name != "TimeSign" || timetableTarget.BindingIssue != null || ticketSellerTarget.BindingIssue != null)
                return "Bind SeashoreEnvironment/TimeSign (saved parent may be SeashoreEnviroment) and each source's existing Collider.";
            if (ticketLookAnchor == null || ticketConversationFacing == null ||
                !ticketLookAnchor.IsChildOf(ticketSellerTarget.transform))
                return "Bind the ticket seller's look and conversation-facing anchors.";
            if (dialogue == null || subtitles == null || ticketPanel == null || timetable == null ||
                timetableTitle == null || timetableBody == null || timetableCloseLabel == null ||
                timetableClose == null || noteClose == null || noteCloseLabel == null || ticketNextLabel == null || noteView == null)
                return "Bind the Ch2 ticket conversation, timetable, subtitle and shared note UI.";
            if (ticketLines == null || ticketLines.Length != 7) return "Expected seven S08-TICKET lines.";
            for (int i = 0; i < ticketLines.Length; i++)
                if (ticketLines[i] == null || ticketLines[i].textKey != "S08-TICKET-" + (i + 1).ToString("00") ||
                    ticketLines[i].cueId != "ticket-" + i) return "Check ticket text keys and cue order.";
            if (costNote == null || costNote.id != "ferry-cost" || costNote.entries == null || costNote.entries.Length != 5)
                return "Bind the five independently localized ferry-cost note entries.";
            var expected = Chapter3NoteDefinition.FerryCost();
            for (int i = 0; i < 5; i++)
                if (costNote.entries[i] == null || costNote.entries[i].id != expected.entries[i].id ||
                    costNote.entries[i].cueId != expected.entries[i].cueId ||
                    costNote.entries[i].subtitleKey != expected.entries[i].subtitleKey ||
                    costNote.entries[i].textKey != expected.entries[i].textKey)
                    return "Check the S08-GO-01 through 05 subtitle-to-note cue mapping.";
            if (noteView.BindingIssue != null) return noteView.BindingIssue;
            if (costNote.titleKey != expected.titleKey || noteView.rows.Length < 5) return "Bind the note title and five rows.";
            return null;
        }

        private bool Valid(int token) => token == operation && phase != Phase.Closed && chapter != null &&
            chapter.IsCurrent(run) && session != null && session.RunGeneration == sessionRun && lease != null && lease.IsCurrent;
        private bool CanAdvance(int token) => Valid(token) && !chapter.IsPaused && Time.timeScale > 0f && inputReleased;
        private bool IsWritingNote => phase == Phase.Writing || phase == Phase.WritingHome;
        private bool CanClose => CanAdvance(operation) && Time.frameCount > openedFrame &&
            chapter.controlGate != null && !chapter.controlGate.InputConsumed;

        private void HandleInteraction(Chapter3InteractionTarget target, int generation)
        {
            if (phase != Phase.Closed || target != timetableTarget && target != ticketSellerTarget) return;
            diagnostic = BindingIssue();
            if (!string.IsNullOrEmpty(diagnostic) || !ticketPanel.IsConfigured)
            { Debug.LogError("Ch3 ferry: " + (diagnostic ?? "Ticket conversation panel is not configured."), this); return; }
            run = generation; sessionRun = session.RunGeneration;
            lease = chapter.AcquirePresentation(run, SharedCursorPolicy.Free);
            if (lease == null) return;
            letters.Close(); source = target; currentTicketLine = -1;
            owner = "Ch3Ferry_" + GetInstanceID() + "_" + ++operation;
            inputReleased = false; openedFrame = Time.frameCount;
            if (target == timetableTarget)
            {
                phase = Phase.Timetable; timetableElapsed = 0f; Show(timetable, true);
            }
            else
            {
                phase = Phase.TicketSeller;
                sellerRotation = ticketSellerTarget.transform.rotation; sellerPoseCaptured = true;
                int token = operation;
                dialogue.Play(ticketLines, "ch3-ticket", owner,
                    cue => { if (Valid(token) && cue.StartsWith("ticket-", StringComparison.Ordinal))
                        int.TryParse(cue.Substring(7), out currentTicketLine); },
                    () => { if (Valid(token) && currentTicketLine == 6) CompleteQuery(token); },
                    () => { if (Valid(token)) Cancel(); },
                    new DialogueSequencePlayer.AdvanceInput(chapter.controlGate,
                        () => CanAdvance(token) && phase == Phase.TicketSeller, true));
            }
        }

        public void CloseTimetable()
        {
            if (phase != Phase.Timetable || !CanClose || timetableElapsed < timetableMinimumSeconds) return;
            chapter.controlGate.ConsumeInput(); CompleteQuery(operation);
        }
        // Both sources finish here. Early queries are intentionally not cached for a later clue.
        private void CompleteQuery(int token)
        {
            if (!Valid(token) || chapter.IsPaused ||
                !(phase == Phase.Timetable && source == timetableTarget || phase == Phase.TicketSeller && source == ticketSellerTarget)) return;
            Show(timetable, false); ticketPanel.Hide(dialogue); RestoreSeller();
            if (!investigation.IslandClueHeard || homeNoteCompleted) { Cancel(); return; }
            // A cancelled second note can be retried without losing or replaying the first snapshot.
            if (firstNoteCompleted)
            {
                if (IsSnapshotCurrent(CompletedNote)) BeginHomeNote(token); else Cancel();
                return;
            }
            PlayNote(costNote, Phase.Writing, token);
        }

        private void PlayNote(Chapter3NoteDefinition content, Phase writingPhase, int token)
        {
            phase = writingPhase; inputReleased = false; openedFrame = Time.frameCount;
            noteView.Begin(content, run, keepDockedNote: writingPhase == Phase.WritingHome);
            Show(monologue, false); noteClose.gameObject.SetActive(false);
            // Both monologues use the saved NPC prefab and its existing Next / automatic pagination.
            dialogue.Play(content.CreateLines(secondsPerThought), "ch3-go", owner,
                cue => { if (Valid(token) && phase == writingPhase && !noteView.WriteCue(cue, run))
                    Fail("Out-of-order " + content.id + " cue: " + cue); },
                () => { if (writingPhase == Phase.Writing) CompleteNote(token); else CompleteHomeNote(token); },
                () => { if (Valid(token)) Cancel(); },
                new DialogueSequencePlayer.AdvanceInput(chapter.controlGate,
                    () => CanAdvance(token) && phase == writingPhase, buttonOnly: true),
                canLeaveLine: index => Valid(token) && phase == writingPhase && !chapter.IsPaused &&
                    Time.timeScale > 0f && noteView.IsEntryWritten(index));
        }

        private void BeginHomeNote(int token)
        {
            if (!Valid(token) || !IsSnapshotCurrent(CompletedNote) || homeNoteCompleted ||
                phase == Phase.WritingHome || phase == Phase.DockingFirstNote) return;
            if (!noteView.BeginDocking(CompletedNote, run)) { Fail("Cannot dock the completed first note."); return; }
            phase = Phase.DockingFirstNote; homeNoteStarted = false;
            inputReleased = false; openedFrame = Time.frameCount;
        }

        private void CompleteNote(int token)
        {
            if (!Valid(token) || phase != Phase.Writing || firstNoteCompleted || !noteView.IsComplete) return;
            CompletedNote = noteView.CaptureSnapshot(sessionRun); firstNoteCompleted = true; completionNotifications++;
            // Keep this lease continuously: no world-input gap or continue button between the notes.
            BeginHomeNote(token);
            var handlers = FirstNoteFinished;
            var snapshot = CompletedNote;
            int finishedGeneration = run;
            if (handlers != null) foreach (Action<int, Chapter3NoteSnapshot> handler in handlers.GetInvocationList())
            {
                if (!IsSnapshotCurrent(snapshot)) break;
                try { handler(finishedGeneration, snapshot); } catch (Exception ex) { Debug.LogException(ex, this); }
            }
        }

        private void CompleteHomeNote(int token)
        {
            if (!Valid(token) || phase != Phase.WritingHome || homeNoteCompleted ||
                !IsSnapshotCurrent(CompletedNote) || !noteView.IsComplete) return;
            CompletedHomeNote = noteView.CaptureSnapshot(sessionRun); homeNoteCompleted = true; readyNotifications++;
            phase = Phase.Completed; Show(monologue, false);
            inputReleased = false; openedFrame = Time.frameCount; noteClose.gameObject.SetActive(true);
            var handlers = BothNotesReady;
            var first = CompletedNote; var second = CompletedHomeNote;
            int finishedGeneration = run;
            if (handlers != null) foreach (Action<int, Chapter3NoteSnapshot, Chapter3NoteSnapshot> handler in handlers.GetInvocationList())
            {
                if (!AreNotesCurrent(first, second)) break;
                try { handler(finishedGeneration, first, second); } catch (Exception ex) { Debug.LogException(ex, this); }
            }
        }

        public bool IsSnapshotCurrent(Chapter3NoteSnapshot snapshot) => firstNoteCompleted && snapshot != null &&
            ReferenceEquals(snapshot, CompletedNote) && chapter != null && chapter.IsCurrent(snapshot.Generation) &&
            session != null && session.RunGeneration == snapshot.SessionGeneration;

        public bool AreNotesCurrent(Chapter3NoteSnapshot first, Chapter3NoteSnapshot second) =>
            homeNoteCompleted && IsSnapshotCurrent(first) && second != null && ReferenceEquals(second, CompletedHomeNote) &&
            second.Generation == first.Generation && second.SessionGeneration == first.SessionGeneration;

        public bool ReleaseCompletedPresentation(int expectedGeneration)
        {
            if (phase != Phase.Completed || !AreNotesCurrent(CompletedNote, CompletedHomeNote) ||
                expectedGeneration != run || !Valid(operation)) return false;
            Cancel(); return true;
        }
        public void DismissCompletedNote()
        { if (phase == Phase.Completed && CanClose) ReleaseCompletedPresentation(run); }

        private void Update()
        {
            if (phase == Phase.Closed) return;
            if (!Valid(operation) || source == null || !source.IsAvailable || dialogue == null || !dialogue.isActiveAndEnabled ||
                noteView == null || !noteView.isActiveAndEnabled ||
                phase == Phase.TicketSeller && (ticketLookAnchor == null || ticketConversationFacing == null))
            { Cancel(); return; }
            if (chapter.IsPaused || Time.timeScale <= 0f)
            {
                inputReleased = false; Show(timetable, false); Show(monologue, false); noteView.SetVisible(false);
                if (timetableClose != null) timetableClose.interactable = false;
                if (noteClose != null) noteClose.interactable = false;
                return;
            }
            if (phase == Phase.DockingFirstNote)
            {
                if (!noteView.HasDockedNote) { Fail("Completed first-note paper was lost during docking."); return; }
                if (noteView.DockingComplete)
                {
                    homeNoteStarted = true;
                    PlayNote(homeNote, Phase.WritingHome, operation);
                }
            }
            Show(timetable, phase == Phase.Timetable); Show(monologue, false);
            noteView.SetVisible(IsWritingNote || phase == Phase.DockingFirstNote || phase == Phase.Completed);
            if (phase == Phase.Timetable) timetableElapsed += Time.deltaTime;
            var keys = Keyboard.current; var mouse = Mouse.current;
            var cancelKey = keys == null ? null : chapter.UsesEscapePause ? keys.backspaceKey : keys.escapeKey;
            if (!inputReleased && (keys == null || !keys.eKey.isPressed && !keys.escapeKey.isPressed && !cancelKey.isPressed) &&
                (mouse == null || !mouse.leftButton.isPressed))
            { inputReleased = true; openedFrame = Time.frameCount; }
            timetableClose.interactable = phase == Phase.Timetable && CanClose && timetableElapsed >= timetableMinimumSeconds;
            noteClose.interactable = phase == Phase.Completed && CanClose;
            if (keys == null || !CanClose) return;
            if (phase == Phase.Timetable)
            {
                if (keys.eKey.wasPressedThisFrame || !chapter.UsesEscapePause && cancelKey.wasPressedThisFrame)
                    CloseTimetable();
            }
            else if (cancelKey.wasPressedThisFrame)
            {
                input.ConsumeEscape();
                if (chapter.UsesEscapePause && phase == Phase.Completed) DismissCompletedNote();
                else Cancel();
            }
        }
        private void LateUpdate()
        {
            if (phase == Phase.TicketSeller && CanAdvance(operation))
            {
                chapter.Player.AimConversationAt(ticketLookAnchor.position);
                // A runtime-only turn; the saved placement and collision settings remain untouched.
                Vector3 direction = Vector3.ProjectOnPlane(chapter.Player.transform.position - ticketConversationFacing.position, Vector3.up);
                if (direction.sqrMagnitude > .001f) ticketSellerTarget.transform.rotation = Quaternion.RotateTowards(
                    ticketSellerTarget.transform.rotation, Quaternion.LookRotation(direction), 150f * Time.deltaTime);
            }
            ticketPanel?.Refresh(dialogue, (phase == Phase.TicketSeller || IsWritingNote) && CanAdvance(operation));
        }
        private void RestoreSeller()
        {
            if (sellerPoseCaptured && ticketSellerTarget != null) ticketSellerTarget.transform.rotation = sellerRotation;
            sellerPoseCaptured = false;
        }
        private static void Show(CanvasGroup group, bool visible)
        { if (group != null) { group.alpha = visible ? 1f : 0f; group.interactable = group.blocksRaycasts = visible; } }
        private void HideViews()
        {
            Show(timetable, false); Show(monologue, false); ticketPanel?.Hide(dialogue);
            if (noteView != null) noteView.Clear();
            if (noteClose != null) noteClose.gameObject.SetActive(false);
        }
        private void Fail(string issue) { diagnostic = issue; Debug.LogError("Ch3 ferry: " + issue, this); Cancel(); }
        public void Cancel()
        {
            ++operation; phase = Phase.Closed; inputReleased = false;
            if (dialogue != null) dialogue.Cancel();
            if (subtitles != null && owner != null) subtitles.ClearNow("ch3-go", owner);
            HideViews(); RestoreSeller(); lease?.Dispose(); lease = null; source = null; owner = null;
        }
        private void ResetChapter(int _) => ResetSession();
        private void ResetSession()
        {
            Cancel(); firstNoteCompleted = homeNoteStarted = homeNoteCompleted = false;
            CompletedNote = CompletedHomeNote = null;
            completionNotifications = readyNotifications = 0; currentTicketLine = -1;
        }
        private void RefreshLanguage(string _)
        {
            if (timetableTitle != null) timetableTitle.text = LocalizationManager.Get("ch3.ferry.timetable.title");
            if (timetableBody != null) timetableBody.text = LocalizationManager.Get("ch3.ferry.timetable.body");
            bool escapePauses = chapter != null && chapter.UsesEscapePause;
            if (timetableCloseLabel != null) timetableCloseLabel.text = LocalizationManager.Get(
                escapePauses ? "ch3.ferry.close.e" : "ch3.ferry.close");
            if (noteCloseLabel != null) noteCloseLabel.text = LocalizationManager.Get(
                escapePauses ? "ch3.note.close.backspace" : "ch3.note.close");
        }
        private void OnDisable()
        {
            if (chapter != null)
            { chapter.InteractionRequested -= HandleInteraction; chapter.ChapterResetting -= ResetChapter; }
            if (session != null) session.RunResetting -= ResetSession;
            if (timetableClose != null) timetableClose.onClick.RemoveListener(CloseTimetable);
            if (noteClose != null) noteClose.onClick.RemoveListener(DismissCompletedNote);
            LocalizationManager.LanguageChanged -= RefreshLanguage; ResetSession();
        }
    }
}
