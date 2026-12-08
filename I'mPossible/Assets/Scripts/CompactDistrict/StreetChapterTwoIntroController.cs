using System;
using System.Collections.Generic;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Session;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ImPossible.CompactDistrict
{
    /// <summary>One scene-owned timeline and control lease, including the final reveal.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-150)]
    public sealed class StreetChapterTwoIntroController : MonoBehaviour
    {
        public enum PlaybackState { Preparing, Playing, Revealing, Completed, Cancelled, Failed }
        public enum Outcome { Completed, Failed }

        [SerializeField] private bool introEnabled = true;
        [SerializeField] private StreetChapterTwoIntroDefinition definition;
        [SerializeField] private Q1DeliveryController owner;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private UnityEngine.UI.RawImage image;
        [SerializeField] private UnityEngine.UI.AspectRatioFitter imageAspect;
        [SerializeField] private TextMeshProUGUI subtitle;
        [SerializeField] private GameObject subtitlePanel;
        [SerializeField] private UnityEngine.UI.Button nextButton;

        private bool nextPressed, nextRequested;

        private static StreetChapterTwoIntroController instance;
        private readonly Dictionary<AudioSource, float> audioVolumes = new Dictionary<AudioSource, float>();
        private SharedGameSession session;
        private bool subscribed;
        private PlayerControlGate gate;
        private PlayerControlGate.Lease lease;
        private Action<Outcome> continuation;
        private PlaybackState state = PlaybackState.Cancelled;
        private Scene playbackScene;
        private int serial, playingSerial, generation, currentCard = -1;
        private int consumedFrame = -1;
        private float elapsed, cardsSeconds;

        public PlaybackState State => state;
        public bool IsBlocking => isActiveAndEnabled && introEnabled &&
            (state == PlaybackState.Preparing || state == PlaybackState.Playing || state == PlaybackState.Revealing);

        public static bool BlocksFor(Component target) => instance != null && target != null &&
            target.gameObject.scene == instance.gameObject.scene && instance.IsBlocking;

        public static bool BlocksInputFor(Component target) => instance != null && target != null &&
            target.gameObject.scene == instance.gameObject.scene &&
            (instance.IsBlocking || instance.consumedFrame == Time.frameCount);

        public static void CancelFor(Component target)
        {
            if (instance != null && target != null && target.gameObject.scene == instance.gameObject.scene)
                instance.Cancel();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            instance = this;
            session = SharedGameSession.Ensure();
            session.RunResetting += Cancel;
            LocalizationManager.LanguageChanged += LanguageChanged;
            subscribed = true;
            if (nextButton != null) nextButton.onClick.AddListener(RequestNext);
            if (!introEnabled || CompactDistrictDemoController.SkipOpeningFor(this))
            {
                Cancel();
                return;
            }
            state = PlaybackState.Preparing;
            // Preparing is visible before Q1's Start constructs its runtime or resets the run.
            ShowContent(true);
            if (definition != null && definition.cards != null && definition.cards.Length > 0 && definition.cards[0] != null)
                ShowCard(0);
            else ClearSubtitle();
            MuteSceneAudio();
        }

        public void Play(PlayerControlGate controlGate, Action<Outcome> finished)
        {
            Cancel();
            continuation = finished;
            playbackScene = gameObject.scene;
            playingSerial = ++serial;
            generation = GameSessionState.Generation;
            gate = controlGate;
            elapsed = 0f;
            currentCard = -1;
            state = PlaybackState.Preparing;
            if (!introEnabled || CompactDistrictDemoController.SkipOpeningFor(this))
            {
                // Authoring opt-out and development mode share normal entry cleanup, with no watched flag.
                Finish(Outcome.Completed);
                return;
            }
            string issue = BindingIssue();
            if (issue != null) { Fail(issue); return; }
            try
            {
                cardsSeconds = 0f;
                foreach (var card in definition.cards) cardsSeconds += card.seconds;
                lease = gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
                gate.ConsumeInput();
                MuteSceneAudio();
                ShowContent(true);
                state = PlaybackState.Playing;
                ShowCard(0);
            }
            catch (Exception ex) { Fail("Preparing failed: " + ex.Message); }
        }

        private string BindingIssue()
        {
            if (!isActiveAndEnabled) return "Controller must be enabled on an active scene object.";
            if (!playbackScene.IsValid() || !playbackScene.isLoaded || !CompactDistrictDemoController.IsChapterScene(playbackScene.name, "Ch2_Dev"))
                return "Controller must belong to the loaded Ch2_Dev scene.";
            if (owner == null || !owner.isActiveAndEnabled || owner.gameObject.scene != playbackScene)
                return "Owner must be the enabled Q1 controller in this scene.";
            if (gate == null || gate != owner.ControlGate) return "Control Gate must belong to the Q1 player.";
            if (definition == null) return "Definition is missing.";
            if (content == null || content.transform == transform || !content.transform.IsChildOf(transform))
                return "Content CanvasGroup must be a child of this controller.";
            if (image == null || imageAspect == null || imageAspect.gameObject != image.gameObject)
                return "Image and Image Aspect must belong to the same RawImage object.";
            if (subtitle == null || subtitle.font == null || subtitlePanel == null || nextButton == null)
                return "Subtitle panel, TMP font or Next button is missing.";
            if (!image.transform.IsChildOf(content.transform) || !subtitlePanel.transform.IsChildOf(content.transform) ||
                !subtitle.transform.IsChildOf(subtitlePanel.transform) || !nextButton.transform.IsChildOf(subtitlePanel.transform))
                return "Subtitle panel and image must belong to Content, with the label and Next inside the panel.";
            var canvas = content.GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay || canvas.sortingOrder != 100)
                return "Intro Canvas must use Screen Space Overlay at sorting order 100 (below pause 200).";
            return definition.BindingIssue();
        }

        private bool CurrentRequest() => playingSerial == serial && generation == GameSessionState.Generation &&
            playbackScene.IsValid() && playbackScene.isLoaded && playbackScene == gameObject.scene;
        private bool ValidPlayback() => CurrentRequest() && owner != null && owner.isActiveAndEnabled;

        private void Update()
        {
            if (state == PlaybackState.Preparing && (owner == null || !owner.isActiveAndEnabled))
            {
                Debug.LogError("STREET_CH2_INTRO: Preparing has no enabled Q1 Owner. Releasing presentation; the original owner is unavailable.", this);
                Cancel();
                return;
            }
            if (state != PlaybackState.Playing && state != PlaybackState.Revealing) return;
            if (!ValidPlayback()) { Cancel(); return; }
            if (CompactDistrictDemoController.BlocksMenuInputFor(this) || Time.timeScale <= 0f)
            { SetNextAvailable(false); return; }
            if (CompactDistrictDemoController.SkipOpeningFor(this)) { Finish(Outcome.Completed); return; }
            try
            {
                if (TakeNextRequest())
                {
                    elapsed = 0f;
                    for (int i = 0; i <= currentCard; i++) elapsed += definition.cards[i].seconds;
                }
                else elapsed += Time.deltaTime;
                if (elapsed >= cardsSeconds + definition.revealSeconds) { Finish(Outcome.Completed); return; }
                if (elapsed >= cardsSeconds)
                {
                    state = PlaybackState.Revealing;
                    SetNextAvailable(false);
                    ClearSubtitle();
                    content.alpha = 1f - Mathf.Clamp01((elapsed - cardsSeconds) / definition.revealSeconds);
                    return;
                }
                float boundary = 0f;
                for (int i = 0; i < definition.cards.Length; i++)
                {
                    boundary += definition.cards[i].seconds;
                    if (elapsed < boundary) { if (currentCard != i) ShowCard(i); break; }
                }
            }
            catch (Exception ex) { Fail("Playback failed: " + ex.Message); }
        }

        private void RequestNext()
        {
            if (nextPressed && CanUseNext() && Mouse.current?.leftButton.wasReleasedThisFrame == true)
                nextRequested = true;
            nextPressed = false;
        }

        private bool CanUseNext()
        {
            var keyboard = Keyboard.current;
            return state == PlaybackState.Playing && Time.timeScale > 0f &&
                !CompactDistrictDemoController.BlocksMenuInputFor(this) && gate != null && !gate.InputConsumed &&
                !gate.HasBlockingOwnerExcept(lease, ControlChannels.All) &&
                (keyboard == null || (!keyboard.tabKey.wasPressedThisFrame && !keyboard.escapeKey.wasPressedThisFrame));
        }

        private void SetNextAvailable(bool available)
        {
            if (content != null) content.interactable = content.blocksRaycasts = available;
            if (!available) nextPressed = nextRequested = false;
        }

        private bool TakeNextRequest()
        {
            bool available = CanUseNext();
            SetNextAvailable(available);
            if (!available) return false;
            if (Mouse.current?.leftButton.wasPressedThisFrame == true)
                nextPressed = true;
            if (!nextRequested) return false;
            nextRequested = nextPressed = false;
            consumedFrame = Time.frameCount;
            gate.ConsumeInput();
            return true;
        }

        private void LateUpdate()
        {
            if (IsBlocking) MuteSceneAudio();
        }

        private void ShowCard(int index)
        {
            nextPressed = nextRequested = false;
            currentCard = index;
            var card = definition.cards[index];
            if (image != null) image.texture = card.image;
            if (imageAspect != null && card.image != null)
            {
                imageAspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
                imageAspect.aspectRatio = card.aspectRatio;
            }
            RefreshSubtitle();
        }

        private void LanguageChanged(string _) { if (IsBlocking && state != PlaybackState.Revealing) RefreshSubtitle(); }
        private void RefreshSubtitle()
        {
            if (subtitle == null || definition == null || currentCard < 0 || currentCard >= definition.cards.Length) return;
            string key = definition.cards[currentCard].subtitleKey;
            bool visible = !string.IsNullOrEmpty(key);
            // TMP's line visibility limit is runtime state, not a saved scene property.
            subtitle.maxVisibleLines = 2;
            subtitle.text = visible ? LocalizationManager.Get(key) : string.Empty;
            if (subtitlePanel != null) subtitlePanel.SetActive(true);
        }

        private void ClearSubtitle()
        {
            if (subtitle != null) subtitle.text = string.Empty;
            if (subtitlePanel != null) subtitlePanel.SetActive(false);
        }

        private void ShowContent(bool visible)
        {
            if (content == null) return;
            content.alpha = visible ? 1f : 0f;
            SetNextAvailable(false);
            content.gameObject.SetActive(visible);
        }

        private void MuteSceneAudio()
        {
            // Include inactive sources and those created by later Start methods. Do not alter playback/global pause.
            SharedAudioManager.SuppressScene(this, true);
        }

        private void ReleasePresentation()
        {
            ShowContent(false);
            ClearSubtitle();
            SharedAudioManager.ReleaseSuppression(this);
            lease?.Dispose();
            lease = null;
            if (gate != null) consumedFrame = Time.frameCount;
            gate?.ConsumeInput();
            gate = null;
        }

        private void Finish(Outcome outcome)
        {
            // A missing Owner/Gate/UI is precisely a validation failure: it must still release and recover.
            if (!CurrentRequest()) { Cancel(); return; }
            var resume = continuation;
            continuation = null;
            state = outcome == Outcome.Completed ? PlaybackState.Completed : PlaybackState.Failed;
            ++serial;
            ReleasePresentation();
            resume?.Invoke(outcome);
        }

        private void Fail(string issue)
        {
            Debug.LogError("STREET_CH2_INTRO: " + issue + " Resuming the original Street entry via failure recovery.", this);
            Finish(Outcome.Failed);
        }

        public void Cancel()
        {
            ++serial;
            continuation = null;
            state = PlaybackState.Cancelled;
            currentCard = -1;
            ReleasePresentation();
        }

        private void OnDisable()
        {
            // Editor script reloads must not toggle the saved scene's authoring UI.
            if (!subscribed) return;
            subscribed = false;
            if (nextButton != null) nextButton.onClick.RemoveListener(RequestNext);
            if (session != null) session.RunResetting -= Cancel;
            LocalizationManager.LanguageChanged -= LanguageChanged;
            Cancel();
            if (instance == this) instance = null;
            session = null;
        }
    }
}
