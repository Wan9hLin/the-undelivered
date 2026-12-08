using System;
using System.Collections;
using System.Collections.Generic;
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Shared;
using ImPossible.Shared.Dialogue;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ImPossible.Chapter3
{
    /// <summary>S08 uses the same doorway actor and conversation presentation as Ch2's convenience store.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-200)]
    public sealed class Chapter3BlueHouseInvestigation : MonoBehaviour
    {
        public static IReadOnlyList<int> ConversationLineNumbers { get; } =
            Array.AsReadOnly(new[] { 1, 2, 4, 5, 6, 7, 8, 9 });

        public Chapter3Foundation chapter;
        public Chapter3LetterInspection letters;
        public Chapter3InteractionTarget houseTarget, residentTarget;
        public Transform houseDoor, doorAnchor, residentInside, residentDoorway, residentStand, residentFacing, playerStand;
        [Range(1f, 120f)] public float doorOpeningDegrees = 95f;
        public ConvenienceOwnerAnimation residentAnimation;
        public ConvenienceOwnerAnimation.Settings animationSettings = new ConvenienceOwnerAnimation.Settings();
        public DialogueSequencePlayer dialogue;
        public SubtitlePresenter subtitles;
        public CanvasGroup conversation;
        public TMP_Text speaker, body, nextLabel;
        public Button nextButton;
        [SerializeField] private DistrictConversationPanel conversationPanel = new DistrictConversationPanel();
        [Min(.5f)] public float leaveDistance = 5f;
        [Tooltip("Height above the resident's standing point that the player's view aims at while talking. " +
            "Lower values tilt the view down and raise her head in the frame.")]
        [Range(.5f, 2f)] public float conversationAimHeight = 1.3f;
        public DialogueLine[] lines = Array.Empty<DialogueLine>();
        [SerializeField] private bool blueHouseChecked, islandClueHeard;
        [SerializeField] private int currentLine = -1, completionNotifications;
        [SerializeField, TextArea] private string diagnostic;
        private enum Phase { Closed, Knocking, Entering, Talking, Returning }
        private Phase phase;
        private SharedGameSession session;
        private Chapter3Foundation.PresentationLease lease;
        private Coroutine routine;
        private Quaternion closedDoorRotation;
        private int operation, run;
        private bool active, inputReleased, actorStarted, poseCaptured;
        private string owner;
        private readonly InspectionInputAdapter input = new InspectionInputAdapter();
        public bool IsTalking => phase == Phase.Talking;
        public bool BlueHouseChecked => blueHouseChecked;
        public bool IslandClueHeard => islandClueHeard;
        public int CurrentLine => currentLine;
        public string Diagnostic => diagnostic;
        public event Action<int> IslandClueCompleted;
        /// <summary>Successful conversation, resident return and door close have all finished.</summary>
        public event Action<int> InteractionCompleted;

        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += CancelForSession;
            if (chapter != null)
            {
                chapter.InteractionRequested += HandleInteraction;
                chapter.ChapterResetting += ResetChapter;
            }
            if (houseDoor != null) { closedDoorRotation = houseDoor.localRotation; poseCaptured = true; }
            if (chapter != null && conversationPanel != null && conversationPanel.Configure(chapter.controlGate))
            {
                subtitles.Bind("ch3-house", body);
                dialogue.Configure(subtitles);
                dialogue.ConfigureConversationText(value => conversationPanel.SetText(dialogue, value));
            }
            SyncState(); RestoreHome();
        }

        public string BindingIssue()
        {
            if (chapter == null || letters == null || houseTarget == null || residentTarget == null ||
                houseTarget.chapter != chapter || houseTarget.targetId != Chapter3TargetId.BlueHouse ||
                residentTarget.chapter != chapter || residentTarget.targetId != Chapter3TargetId.BlueHouseResident)
                return "Bind this chapter, its blue house door and resident targets.";
            if (houseDoor == null || houseTarget.interactionCollider == null ||
                houseTarget.interactionCollider.transform != houseDoor || !houseDoor.IsChildOf(chapter.blueHouse))
                return "Bind the existing Bluehouse hinged door and its BoxCollider.";
            if (doorAnchor == null || residentInside == null || residentDoorway == null || residentStand == null ||
                residentFacing == null || playerStand == null || residentAnimation == null ||
                residentAnimation.transform != chapter.blueHouseResident)
                return "Bind independent indoor, doorway, outside and player standing anchors and the Ch2 doorway actor.";
            if (dialogue == null || subtitles == null || conversation == null || speaker == null || body == null ||
                nextButton == null || nextLabel == null || conversationPanel == null)
                return "Bind the Ch2 NPC subtitle prefab and its shared conversation panel references.";
            if (lines == null || lines.Length != ConversationLineNumbers.Count)
                return "Expected eight blue house dialogue lines.";
            for (int i = 0; i < ConversationLineNumbers.Count; i++)
            {
                int lineIndex = ConversationLineNumbers[i] - 1;
                if (lines[i] == null || lines[i].textKey != "S08-HOUSE-" + (lineIndex + 1).ToString("00") ||
                    lines[i].cueId != "house-line-" + lineIndex) return "Check house dialogue order and cue IDs.";
            }
            return letters.BindingIssue;
        }

        private void HandleInteraction(Chapter3InteractionTarget target, int generation)
        {
            if (target != houseTarget || active) return;
            diagnostic = BindingIssue();
            if (!string.IsNullOrEmpty(diagnostic) || !conversationPanel.IsConfigured)
            { Debug.LogError("Ch3 blue house: " + (diagnostic ?? "Conversation panel is not configured."), this); return; }
            letters.Close(); run = generation;
            lease = chapter.AcquirePresentation(run, SharedCursorPolicy.Preserve);
            if (lease == null) return;
            active = true; inputReleased = false; actorStarted = false; phase = Phase.Knocking;
            int token = ++operation;
            owner = "Ch3House_" + GetInstanceID() + "_" + token;
            routine = StartCoroutine(Visit(token));
        }

        private bool Valid(int token) => active && token == operation && chapter != null && chapter.IsCurrent(run) &&
            lease != null && lease.IsCurrent && houseDoor != null && chapter.blueHouseResident != null;
        private bool InRange => chapter != null && chapter.ViewCamera != null && doorAnchor != null &&
            Vector3.Distance(chapter.ViewCamera.transform.position, doorAnchor.position) <= leaveDistance;
        private bool CanAdvance(int token) => Valid(token) && phase == Phase.Talking && !chapter.IsPaused &&
            Time.timeScale > 0f && inputReleased && InRange && residentAnimation != null && residentAnimation.IsControlling;

        private IEnumerator Visit(int token)
        {
            float elapsed = 0f;
            while (Valid(token))
            {
                if (!chapter.IsPaused && Time.timeScale > 0f)
                {
                    if (chapter.Player.StepToConversationPoint(playerStand)) break;
                    elapsed += Time.deltaTime;
                    if (elapsed > 6f) { Fail("Could not reach the blue house player standing point."); yield break; }
                }
                yield return null;
            }
            if (!Valid(token)) yield break;
            chapter.audioFeedback?.PlayKnock(houseDoor);
            yield return WaitActive(.65f, token);
            if (!Valid(token)) yield break;
            Physics.SyncTransforms();
            Bounds opening = houseTarget.interactionCollider.bounds;
            Vector3 front = residentFacing.forward;
            Vector3 width = opening.center - houseDoor.position;
            float direction = Vector3.Dot(Vector3.Cross(width, front), Vector3.up) >= 0f ? -1f : 1f;
            Quaternion openRotation = Quaternion.Inverse(houseDoor.parent.rotation) *
                Quaternion.AngleAxis(doorOpeningDegrees * direction, Vector3.up) * houseDoor.rotation;
            chapter.audioFeedback?.PlayOpen(houseDoor);
            yield return RotateDoor(openRotation, token);
            if (!Valid(token)) yield break;
            if (!residentAnimation.Configure(this, chapter.Player.transform, animationSettings))
            { Fail("The resident rig could not use the Ch2 convenience-store animation."); yield break; }
            Physics.SyncTransforms();
            if (!residentAnimation.BeginEntrance(residentInside.position, residentDoorway.position,
                residentStand.position, residentFacing.rotation, opening, chapter.blueHouse))
            { Fail("The resident entrance route is blocked or misses the door opening at " +
                doorOpeningDegrees + " degrees; check the preceding animation warning for the obstacle or opening constraint."); yield break; }
            actorStarted = true; phase = Phase.Entering;
            chapter.blueHouseResident.gameObject.SetActive(true);
            while (Valid(token) && residentAnimation.IsEntering) yield return null;
            if (!Valid(token)) yield break;
            if (!residentAnimation.IsControlling || residentAnimation.IsUnavailable || residentAnimation.WasInterrupted)
            { Fail("The resident entrance was interrupted."); yield break; }
            chapter.audioFeedback?.PlayClose(houseDoor);
            yield return RotateDoor(closedDoorRotation, token);
            if (!Valid(token)) yield break;
            residentAnimation.BeginConversation(); phase = Phase.Talking;
            bool done = false;
            dialogue.Play(lines, "ch3-house", owner, cue => { if (Valid(token)) OnCue(cue); },
                () => { if (Valid(token) && currentLine == 8) done = true; },
                () => { if (Valid(token)) Cancel(); },
                new DialogueSequencePlayer.AdvanceInput(chapter.controlGate, () => CanAdvance(token), true));
            while (Valid(token) && !done)
            {
                if (!dialogue.IsPlaying) { Fail("The house conversation ended before its final line."); yield break; }
                yield return null;
            }
            if (!Valid(token)) yield break;
            RecordComplete();
            if (!Valid(token)) yield break;
            conversationPanel.Hide(dialogue); residentAnimation.EndConversation(); phase = Phase.Returning;
            chapter.audioFeedback?.PlayOpen(houseDoor);
            yield return RotateDoor(openRotation, token);
            if (!Valid(token)) yield break;
            Physics.SyncTransforms();
            if (!residentAnimation.BeginReturn()) { Fail("The resident return route is unavailable."); yield break; }
            elapsed = 0f;
            while (Valid(token) && residentAnimation.IsControlling && !residentAnimation.HasReturnedInside)
            {
                if (!chapter.IsPaused) elapsed += Time.deltaTime;
                if (elapsed > residentAnimation.ReturnTimeoutSeconds) { Fail("The resident return timed out."); yield break; }
                yield return null;
            }
            if (!Valid(token)) yield break;
            if (!residentAnimation.HasReturnedInside) { Fail("The resident return was interrupted."); yield break; }
            residentAnimation.Release(); actorStarted = false;
            chapter.blueHouseResident.gameObject.SetActive(false);
            chapter.audioFeedback?.PlayClose(houseDoor);
            yield return RotateDoor(closedDoorRotation, token);
            if (!Valid(token)) yield break;
            int completedRun = run;
            routine = null; Cancel();
            InteractionCompleted?.Invoke(completedRun);
        }

        private IEnumerator WaitActive(float seconds, int token)
        {
            float elapsed = 0f;
            while (Valid(token) && elapsed < seconds)
            { if (!chapter.IsPaused) elapsed += Time.deltaTime; yield return null; }
        }
        private IEnumerator RotateDoor(Quaternion rotation, int token)
        {
            if (!Valid(token)) yield break;
            Quaternion from = houseDoor.localRotation;
            float elapsed = 0f;
            while (Valid(token) && elapsed < .45f)
            {
                if (!chapter.IsPaused)
                { elapsed += Time.deltaTime; houseDoor.localRotation = Quaternion.Slerp(from, rotation, Mathf.Clamp01(elapsed / .45f)); }
                yield return null;
            }
            if (Valid(token)) { houseDoor.localRotation = rotation; Physics.SyncTransforms(); }
        }
        private void Update()
        {
            if (!active) return;
            if (!Valid(operation) || !InRange || actorStarted && (!residentAnimation.IsControlling || residentAnimation.WasInterrupted))
            { Cancel(); return; }
            if (chapter.IsPaused || Time.timeScale <= 0f) { inputReleased = false; return; }
            var keys = Keyboard.current; var mouse = Mouse.current;
            var cancelKey = keys == null ? null : chapter.UsesEscapePause ? keys.backspaceKey : keys.escapeKey;
            if (!inputReleased && (keys == null || !keys.eKey.isPressed &&
                (!chapter.UsesEscapePause || !cancelKey.isPressed)) && (mouse == null || !mouse.leftButton.isPressed))
                inputReleased = true;
            if (cancelKey == null || !cancelKey.wasPressedThisFrame || InspectionInputAdapter.EscapeConsumedThisFrame ||
                chapter.UsesEscapePause && (!inputReleased || chapter.controlGate.InputConsumed)) return;
            input.ConsumeEscape();
            Cancel();
        }
        private void LateUpdate()
        {
            if (active && Valid(operation) && !chapter.IsPaused && chapter.blueHouseResident.gameObject.activeInHierarchy)
                chapter.Player.AimConversationAt(residentStand.position + Vector3.up * conversationAimHeight);
            conversationPanel?.Refresh(dialogue, CanAdvance(operation));
        }
        private void OnCue(string cue)
        {
            if (cue.StartsWith("house-line-", StringComparison.Ordinal)) int.TryParse(cue.Substring(11), out currentLine);
        }
        private void RecordComplete()
        {
            bool first = !islandClueHeard;
            blueHouseChecked = islandClueHeard = true;
            session.State.TrySetBool(SharedStateStore.BlueHouseChecked, true);
            session.State.TrySetBool(SharedStateStore.IslandClueHeard, true);
            if (first) { ++completionNotifications; IslandClueCompleted?.Invoke(run); }
        }
        private void Fail(string issue)
        { diagnostic = issue; Debug.LogError("Ch3 blue house: " + issue, this); Cancel(); }
        public void Cancel()
        {
            ++operation; active = false; phase = Phase.Closed; currentLine = -1; inputReleased = false;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            if (dialogue != null) dialogue.Cancel();
            conversationPanel?.Hide(dialogue);
            if (subtitles != null && owner != null) subtitles.ClearNow("ch3-house", owner);
            chapter?.audioFeedback?.StopDoor(houseDoor);
            if (residentAnimation != null) residentAnimation.Release();
            actorStarted = false; RestoreHome();
            lease?.Dispose(); lease = null; owner = null;
        }
        private void RestoreHome()
        {
            if (chapter != null && chapter.blueHouseResident != null && residentInside != null && residentFacing != null)
            {
                chapter.blueHouseResident.SetPositionAndRotation(residentInside.position, residentFacing.rotation);
                chapter.blueHouseResident.gameObject.SetActive(false);
            }
            if (houseDoor != null && poseCaptured) houseDoor.localRotation = closedDoorRotation;
        }
        private void ResetChapter(int _)
        {
            Cancel(); blueHouseChecked = islandClueHeard = false; completionNotifications = 0;
            // This notification also means normal scene unload. Only the chapter's explicit restart
            // clears persistent clue state; presentation cleanup must preserve it for PostOffice.
        }
        private void CancelForSession() { Cancel(); blueHouseChecked = islandClueHeard = false; }
        private void SyncState()
        {
            session.State.TryGetBool(SharedStateStore.BlueHouseChecked, out blueHouseChecked);
            session.State.TryGetBool(SharedStateStore.IslandClueHeard, out islandClueHeard);
        }
        private void OnDisable()
        {
            if (chapter != null) { chapter.InteractionRequested -= HandleInteraction; chapter.ChapterResetting -= ResetChapter; }
            if (session != null) session.RunResetting -= CancelForSession;
            Cancel();
        }
    }
}
