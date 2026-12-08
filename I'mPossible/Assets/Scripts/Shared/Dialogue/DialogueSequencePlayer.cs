using System;
using System.Collections;
using ImPossible.Localization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.Shared.Dialogue
{
    /// <summary>Automatic text/VO sequence; the scene owns distance, camera and quest rules.</summary>
    [DefaultExecutionOrder(-325)]
    public sealed class DialogueSequencePlayer : MonoBehaviour
    {
        // Scene-specific ownership stays outside Shared. Poll before world inspection (-300).
        public sealed class AdvanceInput
        {
            private readonly Func<bool> eligible;
            private readonly PlayerControlGate gate;
            private bool armed;
            private int consumedFrame = -1;

            public AdvanceInput(PlayerControlGate controlGate, Func<bool> canAccept, bool buttonOnly = false)
            { gate = controlGate; eligible = canAccept; ButtonOnly = buttonOnly; }

            public bool ButtonOnly { get; }
            internal bool TryConsume()
            {
                if (!Available || gate.InputConsumed || consumedFrame == Time.frameCount) return false;
                consumedFrame = Time.frameCount;
                gate.ConsumeInput();
                return true;
            }

            public bool Available => gate != null && Time.timeScale > 0f &&
                !(Keyboard.current != null && (Keyboard.current.tabKey.wasPressedThisFrame ||
                    Keyboard.current.escapeKey.wasPressedThisFrame)) && eligible != null && eligible();

            internal void Disarm() => armed = false;
            internal void Reset() => armed = Mouse.current != null && !Mouse.current.leftButton.isPressed;

            internal bool Poll()
            {
                var mouse = Mouse.current;
                if (!Available || mouse == null) { Disarm(); return false; }
                if (!mouse.leftButton.isPressed) { armed = true; return false; }
                if (!armed || !mouse.leftButton.wasPressedThisFrame || gate.InputConsumed ||
                    consumedFrame == Time.frameCount) return false;
                armed = false;
                consumedFrame = Time.frameCount;
                gate.ConsumeInput();
                return true;
            }
        }

        [SerializeField] private SubtitlePresenter presenter;
        [SerializeField] private AudioSource voiceSource;
        [SerializeField, Min(0f)] private float defaultGapSeconds = 1.5f;

        private Coroutine routine;
        private Action<string> conversationText;
        private bool usesConversationText;
        private Action cancelled;
        private string channel;
        private string owner;
        private string activeKey;
        private int generation;
        private enum AdvancePhase { None, Protected, Reading, Gap, External }
        private AdvancePhase advancePhase;
        private AdvanceInput advanceInput;
        private bool advanceRequested, retainedSubtitle;
        private int beatStartedFrame;

        public bool ShowingNext => advanceInput != null && advanceInput.ButtonOnly &&
            (advancePhase == AdvancePhase.Reading || advancePhase == AdvancePhase.External);

        public bool CanClickNext => ShowingNext && !AdvanceRequested && advanceInput.Available;

        public int SubtitleBeat { get; private set; }

        // Let paged UI consume pointer input before world inspection runs.
        public event Action PageInputPolling;

        public bool TryAdvancePage(bool completesBeat)
        {
            if (!CanClickNext || Time.frameCount <= beatStartedFrame || !advanceInput.TryConsume()) return false;
            if (completesBeat) advanceRequested = true;
            return true;
        }

        public bool AdvanceRequested
        {
            get
            {
                if (advanceInput == null || !advanceInput.Available)
                { advanceRequested = false; advanceInput?.Disarm(); }
                return advanceRequested;
            }
        }

        private void Update()
        {
            if (advanceInput == null) return;
            if (!advanceInput.Available) advanceRequested = false;
            if (advanceInput.ButtonOnly) PageInputPolling?.Invoke();
            bool pressed = !advanceInput.ButtonOnly && advanceInput.Poll();
            if (pressed && Time.frameCount > beatStartedFrame &&
                (advancePhase == AdvancePhase.Reading || advancePhase == AdvancePhase.Gap ||
                    advancePhase == AdvancePhase.External)) advanceRequested = true;
        }

        private void BeginBeat(AdvancePhase phase)
        {
            advancePhase = phase;
            advanceRequested = false;
            beatStartedFrame = Time.frameCount;
            SubtitleBeat++;
        }

        // Q2's directly presented, motion-gated captions use the same input lifecycle.
        public void BeginExternalBeat(AdvanceInput input, AudioClip voiceover = null)
        {
            if (IsPlaying) throw new InvalidOperationException("Cannot replace a playing sequence with an external beat.");
            advanceInput = input;
            advanceInput?.Reset();
            BeginBeat(AdvancePhase.External);
            PlayVoice(voiceover);
        }

        public void EndExternalBeat()
        {
            if (advancePhase == AdvancePhase.External && voiceSource != null) voiceSource.Stop();
            if (advancePhase != AdvancePhase.External) return;
            advanceInput?.Disarm();
            advanceInput = null;
            BeginBeat(AdvancePhase.None);
        }

        public void ClearRetainedSubtitle()
        {
            if (!retainedSubtitle) return;
            retainedSubtitle = false;
            advanceInput?.Disarm();
            advanceInput = null;
            BeginBeat(AdvancePhase.None);
            activeKey = null;
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            ClearSubtitle();
        }

        public bool IsPlaying => routine != null;

        public void Configure(SubtitlePresenter subtitles, AudioSource voice = null)
        {
            presenter = subtitles;
            // Subtitle-only configuration keeps the source authored in the scene.
            if (voice != null) voiceSource = voice;
        }

        private void PlayVoice(AudioClip clip)
        {
            if (voiceSource == null) return;
            if (voiceSource.gameObject.scene.name == "PostOffice")
            {
                if (clip != null) { voiceSource.clip = clip; voiceSource.Play(); }
                return;
            }
            voiceSource.Stop();
            voiceSource.clip = clip;
            if (clip != null && SharedAudioManager.Prepare(voiceSource, "voice.shared")) voiceSource.Play();
        }

        public void ConfigureConversationText(Action<string> show) => conversationText = show;

        public void Play(DialogueLine[] lines, string subtitleChannel, string requestOwner,
            Action<string> onCue, Action onComplete, Action onCancel = null,
            AdvanceInput advance = null, bool protectFinalGap = false, bool retainFinalSubtitle = false,
            Func<int, bool> canLeaveLine = null)
        {
            if (presenter == null || lines == null || lines.Length == 0)
                throw new ArgumentException("Dialogue needs a presenter and at least one line.");
            Cancel();
            channel = subtitleChannel;
            usesConversationText = advance != null && advance.ButtonOnly && conversationText != null;
            owner = requestOwner;
            cancelled = onCancel;
            activeKey = null;
            advanceInput = advance;
            advanceInput?.Reset();
            BeginBeat(AdvancePhase.Protected);
            int operation = ++generation;
            // Claim the channel before the first pre-delay, invalidating an old delayed clear.
            ShowSubtitle(string.Empty);
            LocalizationManager.LanguageChanged += RefreshLanguage;
            routine = StartCoroutine(Run(lines, onCue, onComplete, operation, protectFinalGap, retainFinalSubtitle, canLeaveLine));
        }

        private IEnumerator Run(DialogueLine[] lines, Action<string> onCue, Action onComplete, int operation,
            bool protectFinalGap, bool retainFinalSubtitle, Func<int, bool> canLeaveLine)
        {
            bool advanceInputIsButtonOnly = advanceInput != null && advanceInput.ButtonOnly;
            for (int index = 0; index < lines.Length; index++)
            {
                DialogueLine line = lines[index];
                if (line == null) continue;
                BeginBeat(AdvancePhase.Protected);
                if (!string.IsNullOrEmpty(line.preCueId)) onCue?.Invoke(line.preCueId);
                if (operation != generation) yield break;
                if (line.beforeSeconds > 0f) yield return new WaitForSeconds(line.beforeSeconds);
                if (operation != generation) yield break;
                activeKey = line.textKey;
                BeginBeat(AdvancePhase.Reading);
                ShowSubtitle(LocalizationManager.Get(activeKey));
                if (!string.IsNullOrEmpty(line.cueId)) onCue?.Invoke(line.cueId);
                if (operation != generation) yield break;
                PlayVoice(line.voiceover);
                float duration = line.voiceover != null && voiceSource != null
                    ? line.voiceover.length : Mathf.Max(0.1f, line.displaySeconds);
                if (advanceInput == null) yield return new WaitForSeconds(duration);
                else
                {
                    float remaining = duration;
                    while (((advanceInputIsButtonOnly || remaining > 0f) && !AdvanceRequested) ||
                        (canLeaveLine != null && !canLeaveLine(index)))
                    {
                        yield return null;
                        if (operation != generation) yield break;
                        remaining -= Time.deltaTime;
                    }
                }
                if (operation != generation) yield break;
                bool advanced = AdvanceRequested;
                if (voiceSource != null) voiceSource.Stop();
                bool retain = retainFinalSubtitle && !advanceInputIsButtonOnly && index == lines.Length - 1;
                if (!retain)
                {
                    activeKey = null;
                    ShowSubtitle(string.Empty);
                }
                float gap = line.afterSeconds >= 0f ? line.afterSeconds :
                    index == lines.Length - 1 ? 0f : defaultGapSeconds;
                bool protectedGap = protectFinalGap && index == lines.Length - 1;
                if (advanceInputIsButtonOnly || protectedGap || advanceInput == null)
                {
                    BeginBeat(AdvancePhase.Protected);
                    if (gap > 0f && (!advanceInputIsButtonOnly || protectedGap)) yield return new WaitForSeconds(gap);
                }
                else if (!advanced && gap > 0f)
                {
                    // A gap press displays the next line, never also ends that new line.
                    advancePhase = AdvancePhase.Gap;
                    float remaining = gap;
                    while (((advanceInputIsButtonOnly || remaining > 0f) && !AdvanceRequested) ||
                        (canLeaveLine != null && !canLeaveLine(index)))
                    {
                        yield return null;
                        if (operation != generation) yield break;
                        remaining -= Time.deltaTime;
                    }
                }
                if (operation != generation) yield break;
            }
            routine = null;
            cancelled = null;
            retainedSubtitle = retainFinalSubtitle && !advanceInputIsButtonOnly;
            advanceInput?.Disarm();
            if (!retainedSubtitle) advanceInput = null;
            BeginBeat(retainedSubtitle ? AdvancePhase.Protected : AdvancePhase.None);
            if (!retainedSubtitle)
            {
                LocalizationManager.LanguageChanged -= RefreshLanguage;
                ClearSubtitle();
            }
            onComplete?.Invoke();
        }

        private void ShowSubtitle(string value)
        {
            if (usesConversationText) conversationText(value);
            else presenter.Show(channel, owner, value);
        }

        private void ClearSubtitle()
        {
            if (usesConversationText) conversationText(string.Empty);
            else if (presenter != null) presenter.ClearNow(channel, owner);
        }

        private void RefreshLanguage(string _)
        {
            if (!string.IsNullOrEmpty(activeKey) && presenter != null)
                ShowSubtitle(LocalizationManager.Get(activeKey));
        }

        public void Cancel()
        {
            EndExternalBeat();
            ClearRetainedSubtitle();
            advanceInput?.Disarm();
            advanceInput = null;
            BeginBeat(AdvancePhase.None);
            if (routine == null) return;
            generation++;
            StopCoroutine(routine);
            routine = null;
            if (voiceSource != null) voiceSource.Stop();
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            activeKey = null;
            if (usesConversationText) ClearSubtitle();
            else if (presenter != null) presenter.ClearAfter(channel, owner, 0.3f);
            Action callback = cancelled;
            cancelled = null;
            callback?.Invoke();
        }

        private void OnDisable()
        {
            Cancel();
            if (channel != null) ClearSubtitle();
        }
    }
}
