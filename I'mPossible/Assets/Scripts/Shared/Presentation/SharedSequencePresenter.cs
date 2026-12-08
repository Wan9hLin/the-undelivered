using System;
using System.Collections.Generic;
using ImPossible.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ImPossible.Shared
{
    /// <summary>Full-screen placeholder/still. A run owns only its own control and HUD state.</summary>
    public sealed class SharedSequencePresenter : MonoBehaviour
    {
        public sealed class Run
        {
            public bool IsDone { get; internal set; }
            public bool WasCancelled { get; internal set; }
            public string SequenceId { get; internal set; }
        }
        [Serializable] public sealed class SequenceEvent : UnityEvent<string> { }
        public PlayerControlGate controlGate;
        public GameObject panel;
        public Image background;
        public TMP_Text title;
        public TMP_Text subtitle;
        public Image progress;
        public RawImage stillImage;
        public Camera viewCamera;
        public Transform entryCameraPose;
        public Transform exitCameraPose;
        public CanvasGroup[] hiddenHUD = Array.Empty<CanvasGroup>();
        public SequenceEvent onStarted = new SequenceEvent();
        public SequenceEvent onBeforeReveal = new SequenceEvent();
        public SequenceEvent onCompleted = new SequenceEvent();
        public SequenceEvent onCancelled = new SequenceEvent();
        public event Action<string> Started;
        public event Action<string> Completed;
        public event Action<string> Cancelled;
        private Run current;
        private SharedSequenceDefinition definition;
        private PlayerControlGate.Lease lease;
        private Action prepare;
        private bool prepared;
        private float elapsed;
        private Vector3 cameraPosition;
        private Quaternion cameraRotation;
        private float cameraFov;
        private readonly List<IDisposable> hudLeases = new List<IDisposable>();
        private SharedGameSession session;
        private static readonly Color coverColor = new Color(.02f, .03f, .05f, 1f);
        public bool IsPlaying => current != null;
        public float Elapsed => elapsed;

        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += Cancel;
            LocalizationManager.LanguageChanged += RefreshText;
        }
        private void OnDisable()
        {
            if (session != null) session.RunResetting -= Cancel;
            LocalizationManager.LanguageChanged -= RefreshText;
            Cancel();
        }
        public void Bind(GameObject panel, TMP_Text title, TMP_Text subtitle, Image progress)
        { this.panel = panel; background = panel.GetComponent<Image>(); this.title = title; this.subtitle = subtitle; this.progress = progress; }

        public Run Play(SharedSequenceDefinition sequence, Action beforeReveal = null)
        {
            Cancel();
            if (sequence == null || panel == null || controlGate == null)
                throw new InvalidOperationException("SharedSequencePresenter requires sequence, panel and controlGate.");
            var run = new Run { SequenceId = sequence.sequenceId };
            current = run; definition = sequence; prepare = beforeReveal; prepared = false; elapsed = 0f;
            lease = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Preserve);
            controlGate.ConsumeInput();
            if (viewCamera != null)
            {
                cameraPosition = viewCamera.transform.position; cameraRotation = viewCamera.transform.rotation; cameraFov = viewCamera.fieldOfView;
                if (entryCameraPose != null) viewCamera.transform.SetPositionAndRotation(entryCameraPose.position, entryCameraPose.rotation);
            }
            for (int i = 0; i < hiddenHUD.Length; i++)
            {
                var hud = hiddenHUD[i]; if (hud == null) continue;
                hudLeases.Add(SequenceHudVisibility.Hide(hud));
            }
            if (stillImage != null) { stillImage.texture = sequence.still; stillImage.gameObject.SetActive(sequence.still != null); }
            panel.SetActive(true); RefreshText(); ApplyAlpha(1f);
            if (progress != null) progress.fillAmount = 0f;
            Started?.Invoke(run.SequenceId); onStarted.Invoke(run.SequenceId);
            return run;
        }
        private void Update() { if (current != null) AdvanceClock(Time.deltaTime); }
        // Development entry: exercise a long frame without changing project Time settings.
        public void AdvanceClock(float seconds)
        {
            var run = current; if (run == null || seconds < 0f) return;
            elapsed += seconds;
            float duration = Mathf.Max(.01f, definition.duration);
            float fade = Mathf.Clamp(definition.fadeOutSeconds, 0f, duration);
            if (!prepared && elapsed >= duration - fade)
            {
                prepared = true;
                prepare?.Invoke();
                if (current != run) return;
                onBeforeReveal.Invoke(run.SequenceId);
                if (current != run) return;
            }
            RefreshText();
            ApplyAlpha(fade <= 0f ? 1f : Mathf.Clamp01((duration - elapsed) / fade));
            if (progress != null) progress.fillAmount = Mathf.Clamp01(elapsed / duration);
            if (elapsed < duration) return;
            Release(false); run.IsDone = true;
            Completed?.Invoke(run.SequenceId); onCompleted.Invoke(run.SequenceId);
        }
        private void RefreshText(string language = null)
        {
            if (current == null || definition == null) return;
            if (title != null) title.text = string.IsNullOrEmpty(definition.titleText) ? definition.sequenceId : definition.titleText;
            string text = "";
            if (elapsed < definition.openingSeconds) text = definition.openingText;
            else
            {
                bool keyed = definition.subtitleKeys != null && definition.subtitleKeys.Length > 0;
                var lines = keyed ? definition.subtitleKeys : definition.literalSubtitles;
                if (lines != null && lines.Length > 0)
                {
                    float section = Mathf.Max(.01f, definition.duration - definition.openingSeconds) / lines.Length;
                    int index = Mathf.Clamp((int)((elapsed - definition.openingSeconds) / section), 0, lines.Length - 1);
                    text = keyed ? LocalizationManager.Get(lines[index]) : lines[index];
                }
            }
            if (subtitle != null) subtitle.text = text;
        }
        private void ApplyAlpha(float alpha)
        {
            if (background != null) { var color = coverColor; color.a = alpha; background.color = color; }
            if (title != null) title.alpha = alpha;
            if (subtitle != null) subtitle.alpha = alpha;
            if (progress != null) { var color = progress.color; color.a = alpha; progress.color = color; }
            if (stillImage != null) { var color = Color.white; color.a = alpha; stillImage.color = color; }
        }
        public void Cancel()
        {
            var run = current; if (run == null) return;
            Release(true); run.IsDone = true; run.WasCancelled = true;
            Cancelled?.Invoke(run.SequenceId); onCancelled.Invoke(run.SequenceId);
        }
        private void Release(bool cancelled)
        {
            current = null; definition = null; prepare = null;
            if (panel != null) panel.SetActive(false);
            foreach (var hidden in hudLeases) hidden.Dispose();
            hudLeases.Clear();
            if (viewCamera != null)
            {
                if (!cancelled && exitCameraPose != null) viewCamera.transform.SetPositionAndRotation(exitCameraPose.position, exitCameraPose.rotation);
                else viewCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
                viewCamera.fieldOfView = cameraFov;
            }
            lease?.Dispose(); lease = null; if (controlGate != null) controlGate.ConsumeInput();
        }
    }
}
