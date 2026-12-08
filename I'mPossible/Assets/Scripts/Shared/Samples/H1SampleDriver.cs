using System;
using System.Collections.Generic;
using ImPossible.CompactDistrict;
using ImPossible.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace ImPossible.Shared.Samples
{
    /// <summary>Development sample only. Never attach to PostOffice or CompactDistrict.</summary>
    public sealed class H1SampleDriver : MonoBehaviour
    {
        public bool continuation;
        public CompactDistrictTestPlayer player;
        public Transform spawn;
        public PlayerControlGate gate;
        public SharedInteractionController interaction;
        public SharedInspectableTarget mailbox;
        public InteractionZone dialogueZone, dwellZone;
        public SharedDialogueAdapter dialogue;
        public SharedDialogueDefinition conversation, replayConversation;
        public ImPossible.Shared.Dialogue.SubtitlePresenter subtitles;
        public TMP_Text dialogueText, stateText;
        public SharedSequencePresenter sequence;
        public SharedSequenceDefinition video, still;
        public SharedAudioRouter audioRouter;
        public ConditionalWorldMarker nextTarget;
        private SharedGameSession session;
        private IDisposable hiddenMarker;
        private PlayerControlGate.Lease debugLease, overlapLease;
        private bool toolsVisible;
        private readonly Queue<string> log = new Queue<string>();
        public int Preparations { get; private set; }
        public int SequenceCompletions { get; private set; }
        public int SequenceCancellations { get; private set; }
        public int InspectionCompletions { get; private set; }
        public IReadOnlyCollection<string> EventLog => log;

        private void OnEnable()
        {
            session = SharedGameSession.Ensure(); session.RunReset += ResetSample;
            if (mailbox != null) mailbox.Completed += Inspected;
            if (dialogueZone != null) { dialogueZone.Entered += Entered; dialogueZone.Exited += Exited; }
            if (dwellZone != null) dwellZone.Dwelled += Dwelled;
            if (dialogue != null) { dialogue.Started += DialogueStarted; dialogue.Completed += DialogueCompleted; dialogue.Interrupted += DialogueInterrupted; }
            if (sequence != null) { sequence.Started += VideoStarted; sequence.Completed += VideoCompleted; sequence.Cancelled += VideoCancelled; }
        }
        private void Start()
        {
            session.EnterSegment("H1_SAMPLE", continuation ? "CONTINUATION" : "MAIN");
            if (dialogue != null)
            {
                subtitles.Bind(dialogue.channel, dialogueText);
                dialogue.player.Configure(subtitles, audioRouter.CreateVoiceSource(dialogue.transform));
            }
            Record("Sample ready. F1 opens development tools. No sound clips assigned.");
        }
        private void OnDisable()
        {
            if (session != null) session.RunReset -= ResetSample;
            if (mailbox != null) mailbox.Completed -= Inspected;
            if (dialogueZone != null) { dialogueZone.Entered -= Entered; dialogueZone.Exited -= Exited; }
            if (dwellZone != null) dwellZone.Dwelled -= Dwelled;
            if (dialogue != null) { dialogue.Started -= DialogueStarted; dialogue.Completed -= DialogueCompleted; dialogue.Interrupted -= DialogueInterrupted; }
            if (sequence != null) { sequence.Started -= VideoStarted; sequence.Completed -= VideoCompleted; sequence.Cancelled -= VideoCancelled; }
            hiddenMarker?.Dispose(); hiddenMarker = null;
            debugLease?.Dispose(); debugLease = null; overlapLease?.Dispose(); overlapLease = null;
        }
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                toolsVisible = !toolsVisible;
                debugLease?.Dispose(); debugLease = toolsVisible ? gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free) : null;
                gate.ConsumeInput();
            }
            if (stateText != null)
            {
                session.State.TryGetBool(SharedStateStore.MailboxSeen, out bool read);
                session.State.TryGetBool(SharedStateStore.TutorialDone, out bool tutorial);
                session.State.TryGetBool("FLAG_Q1_COMPLETE", out bool target);
                stateText.text = LocalizationManager.Get("OST_H1_SAMPLE_INSTRUCTIONS") +
                    "\nRun " + session.RunGeneration + " | Mailbox=" + read + " | Tutorial=" + tutorial + " | Target=" + target;
            }
        }
        public void Record(string message)
        {
            string entry = Time.time.ToString("F2") + " " + message;
            log.Enqueue(entry); while (log.Count > 14) log.Dequeue();
            Debug.Log("[H1 Sample] " + entry, this);
        }
        private void Inspected(SharedInspectableTarget target)
        { InspectionCompletions++; session.State.TrySetBool(SharedStateStore.MailboxSeen, true); Record("Inspection completed: " + target.targetId); }
        private void Entered(InteractionZone zone) { Record("Entered " + zone.triggerId); PlayDialogue(); }
        private void Exited(InteractionZone zone) { Record("Exited " + zone.triggerId); if (dialogue.IsPlaying) dialogue.Interrupt("zone exit"); }
        private void Dwelled(InteractionZone zone) => Record("Dwelled " + zone.triggerId + " without gaze condition");
        private void DialogueStarted(string id) { hiddenMarker?.Dispose(); hiddenMarker = nextTarget.HideTemporarily(); Record("Dialogue started " + id); }
        private void DialogueCompleted(string id) { hiddenMarker?.Dispose(); hiddenMarker = null; Record("Dialogue completed " + id); }
        private void DialogueInterrupted(string id) { hiddenMarker?.Dispose(); hiddenMarker = null; Record("Dialogue interrupted " + id); }
        private void VideoStarted(string id) => Record("Sequence started " + id);
        private void VideoCompleted(string id) { SequenceCompletions++; Record("Sequence completed " + id); }
        private void VideoCancelled(string id) { SequenceCancellations++; Record("Sequence cancelled " + id); }
        public void PlayDialogue() { session.State.TrySetBool("FLAG_Q1_COMPLETE", true); dialogue.Play(conversation); }
        public void InterruptAndReplay() { dialogue.Interrupt("immediate replay"); dialogue.Play(replayConversation); }
        public SharedSequencePresenter.Run PlaySequence(bool showStill = false)
        { return sequence.Play(showStill ? still : video, () => { Preparations++; Record("BeforeReveal (cover still present)"); }); }
        public void NewRun() => session.BeginNewRun();
        private void ResetSample()
        {
            hiddenMarker?.Dispose(); hiddenMarker = null;
            debugLease?.Dispose(); debugLease = null; overlapLease?.Dispose(); overlapLease = null; toolsVisible = false;
            Preparations = SequenceCompletions = SequenceCancellations = InspectionCompletions = 0;
            if (player != null) player.ResetPose(spawn);
            Record("New run " + session.RunGeneration + "; state and old runs cleared");
        }
        public void GoToOtherScene()
        {
#if UNITY_EDITOR
            string destination = continuation ? "Assets/Scenes/H1SharedGameplaySample.unity" : "Assets/Scenes/H1SharedGameplayContinuation.unity";
            EditorSceneManager.LoadSceneInPlayMode(destination, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Record("This development example uses Editor scene paths. Configure production loading in the consumer scene.");
#endif
        }
        private void OnGUI()
        {
            if (!toolsVisible) return;
            GUILayout.BeginArea(new Rect(12, 12, 430, Screen.height - 24), GUI.skin.box);
            GUILayout.Label("H1 DEVELOPMENT TOOLS — F1 closes");
            if (GUILayout.Button("New run (clear flags and old playback)")) NewRun();
            if (GUILayout.Button(continuation ? "Return to sample (same run)" : "Continuation (same run)")) GoToOtherScene();
            if (GUILayout.Button("EN / ZH")) LocalizationManager.SetLanguage(LocalizationManager.CurrentLanguage == "en" ? "zh" : "en");
            if (!continuation)
            {
                if (GUILayout.Button("Automatic dialogue / 1.5s + 3s gaps")) PlayDialogue();
                if (GUILayout.Button("Interrupt, then immediately replay")) InterruptAndReplay();
                if (GUILayout.Button("Interrupt only (0.3s clear)")) dialogue.Interrupt("development request");
                if (GUILayout.Button("Clear next target while hidden")) session.State.TrySetBool("FLAG_Q1_COMPLETE", false);
                if (GUILayout.Button("Video placeholder")) PlaySequence();
                if (GUILayout.Button("Static frame")) PlaySequence(true);
                if (GUILayout.Button("Jump clock +20s (cross fade window)")) sequence.AdvanceClock(20f);
                if (GUILayout.Button("Cancel sequence")) sequence.Cancel();
                if (GUILayout.Button("Toggle second control owner"))
                { if (overlapLease != null) { overlapLease.Dispose(); overlapLease = null; } else overlapLease = gate.Acquire(ControlChannels.All); }
                if (GUILayout.Button("Same-value write (observe events)"))
                { session.State.TryGetBool(SharedStateStore.MailboxSeen, out bool value); session.State.TrySetBool(SharedStateStore.MailboxSeen, value); }
                if (GUILayout.Button("Intentional invalid ID / type diagnostics"))
                { session.State.TrySetBool("INVALID_H1_SAMPLE", true); session.State.TrySetInteger(SharedStateStore.MailboxSeen, 1); }
            }
            foreach (string entry in log) GUILayout.Label(entry);
            GUILayout.EndArea();
        }
    }
}
