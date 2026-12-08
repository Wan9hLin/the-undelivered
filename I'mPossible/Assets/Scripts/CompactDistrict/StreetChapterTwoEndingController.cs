using System;
using System.Collections.Generic;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Session;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.CompactDistrict
{
    // Run after the Hub and action-audio writers, including their LateUpdates.
    [DisallowMultipleComponent, DefaultExecutionOrder(500)]
    public sealed class StreetChapterTwoEndingController : MonoBehaviour
    {
        public enum PlaybackState { Idle, Playing, Completed, Cancelled, Failed }

        [SerializeField] private StreetChapterTwoEndingDefinition definition;
        [SerializeField] private Q1DeliveryController owner;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private UnityEngine.UI.RawImage image;
        [SerializeField] private UnityEngine.UI.AspectRatioFitter imageAspect;
        [SerializeField] private TextMeshProUGUI subtitle;
        [SerializeField] private GameObject subtitlePanel;
        [SerializeField] private UnityEngine.UI.Button nextButton;
        [SerializeField] private CanvasGroup[] hiddenContent;
        [SerializeField, Min(1f)] private float thankYouFontSize = 60f;

        private bool nextPressed, nextRequested;

        private static StreetChapterTwoEndingController instance;
        private readonly Dictionary<AudioSource, float> audioVolumes = new Dictionary<AudioSource, float>();
        private readonly Dictionary<CanvasGroup, float> hiddenAlphas = new Dictionary<CanvasGroup, float>();
        private SharedGameSession session;
        private PlayerControlGate gate;
        private PlayerControlGate.Lease lease;
        private PlaybackState state;
        private int generation, serial, playingSerial, currentCard = -1, consumedFrame = -1;
        private float elapsed;
        private bool subscribed, clickArmed, quitRequested;
        private TextMeshProUGUI thankYou;

        public PlaybackState State => state;
        public bool IsBlocking => isActiveAndEnabled && lease != null &&
            (state == PlaybackState.Playing || state == PlaybackState.Completed || state == PlaybackState.Failed);
        public static bool BlocksFor(Component target) => instance != null && target != null &&
            instance.gameObject.scene == target.gameObject.scene && instance.IsBlocking;
        public static bool BlocksInputFor(Component target) => instance != null && target != null &&
            instance.gameObject.scene == target.gameObject.scene && (instance.IsBlocking || instance.consumedFrame == Time.frameCount);
        public static void CancelFor(Component target)
        {
            if (instance != null && target != null && instance.gameObject.scene == target.gameObject.scene) instance.Cancel();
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
            ShowContent(false);
        }

        public string BindingIssue()
        {
            if (!isActiveAndEnabled || !CompactDistrictDemoController.IsStreetScene(this)) return "Ending must be enabled in a Street chapter two scene.";
            if (owner == null || !owner.isActiveAndEnabled || owner.gameObject.scene != gameObject.scene) return "Q1 Owner is missing or unavailable.";
            if (definition == null) return "Ending Definition is missing.";
            if (content == null || content.transform == transform || !content.transform.IsChildOf(transform)) return "Content must be a child of the ending controller.";
            if (image == null || imageAspect == null || imageAspect.gameObject != image.gameObject) return "Image / Aspect references are missing or mismatched.";
            if (subtitle == null || subtitle.font == null || subtitlePanel == null || nextButton == null)
                return "Subtitle panel, TMP font or Next button is missing.";
            if (!image.transform.IsChildOf(content.transform) || !subtitlePanel.transform.IsChildOf(content.transform) ||
                !subtitle.transform.IsChildOf(subtitlePanel.transform) || !nextButton.transform.IsChildOf(subtitlePanel.transform))
                return "Subtitle panel and image must belong to Content, with the label and Next inside the panel.";
            var canvas = content.GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode != RenderMode.ScreenSpaceOverlay || canvas.sortingOrder != 100)
                return "Ending Canvas must be Overlay order 100, below pause 200.";
            if (hiddenContent != null)
                foreach (var group in hiddenContent)
                    if (group == null || group.gameObject.scene != gameObject.scene ||
                        transform.IsChildOf(group.transform) || group.transform.IsChildOf(transform))
                        return "Hidden Content must reference separate scene HUD groups, never the ending or pause.";
            return definition.BindingIssue();
        }

        // True only after the first image and its own lease are ready; Q1 can then remove its black curtain.
        public bool Play(PlayerControlGate controlGate)
        {
            if (!CompactDistrictDemoController.ShowEndingFor(this)) return false;
            if (state == PlaybackState.Playing || state == PlaybackState.Completed || state == PlaybackState.Failed) return false;
            Cancel();
            string issue = BindingIssue();
            if (issue == null && (controlGate == null || controlGate != owner.ControlGate)) issue = "Control Gate must belong to Q1's player.";
            if (issue == null && !CompactDistrictDemoController.CanShowEndingMenuFor(this)) issue = "Existing pause menu is unavailable.";
            if (issue != null)
            {
                Debug.LogError("STREET_CH2_ENDING: " + issue + " Returning to the existing menu.", this);
                state = PlaybackState.Failed;
                return false;
            }
            try
            {
                generation = GameSessionState.Generation;
                playingSerial = ++serial;
                gate = controlGate;
                lease = gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
                gate.ConsumeInput();
                state = PlaybackState.Playing;
                currentCard = 0;
                elapsed = 0f;
                ShowCard();
                ShowContent(true);
                HideHud();
                MuteSceneAudio();
                return true;
            }
            catch (Exception ex)
            {
                Cancel();
                state = PlaybackState.Failed;
                Debug.LogError("STREET_CH2_ENDING: Preparing failed: " + ex.Message, this);
                return false;
            }
        }

        private void Update()
        {
            if (!IsBlocking) return;
            if (playingSerial != serial || generation != GameSessionState.Generation || owner == null || !owner.isActiveAndEnabled)
            { Cancel(); return; }
            if (state != PlaybackState.Playing && state != PlaybackState.Completed) return;
            if (CompactDistrictDemoController.BlocksMenuInputFor(this) || Time.timeScale <= 0f ||
                gate == null || gate.InputConsumed || gate.HasBlockingOwnerExcept(lease, ControlChannels.All))
            { clickArmed = false; SetNextAvailable(false); return; }
            if (state == PlaybackState.Completed)
            {
                UpdateQuitInput();
                return;
            }
            try
            {
                if (definition == null || definition.cards == null || currentCard >= definition.cards.Length ||
                    definition.cards[currentCard] == null || definition.cards[currentCard].image == null ||
                    content == null || image == null || imageAspect == null || subtitle == null || subtitlePanel == null || nextButton == null)
                { Fail("A required card or UI reference became unavailable during playback."); return; }
                bool advance = TakeNextRequest();
                elapsed += Time.deltaTime;
                if (!advance && elapsed < definition.cards[currentCard].seconds) return;
                clickArmed = false;
                elapsed = 0f;
                if (currentCard == definition.cards.Length - 1)
                {
                    state = PlaybackState.Completed;
                    ShowThankYou();
                }
                else { currentCard++; ShowCard(); }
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

        private void ShowCard()
        {
            clickArmed = false;
            if (thankYou != null) thankYou.gameObject.SetActive(false);
            image.gameObject.SetActive(true);
            nextPressed = nextRequested = false;
            subtitlePanel.SetActive(true);
            var card = definition.cards[currentCard];
            image.texture = card.image;
            imageAspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            imageAspect.aspectRatio = card.aspectRatio;
            RefreshSubtitle();
        }

        private void LanguageChanged(string _) { if (IsBlocking && state == PlaybackState.Playing) RefreshSubtitle(); }
        private void RefreshSubtitle()
        {
            subtitle.text = LocalizationManager.Get(definition.cards[currentCard].subtitleKey);
            // Let TMP size the whole two-line text, never hide overflow with maxVisibleLines.
            subtitle.maxVisibleLines = int.MaxValue;
        }

        private void ShowThankYou()
        {
            clickArmed = false;
            quitRequested = false;
            image.gameObject.SetActive(false);
            SetNextAvailable(false);
            subtitlePanel.SetActive(false);
            if (thankYou == null)
            {
                var root = new GameObject("ThankYouForPlaying", typeof(RectTransform), typeof(TextMeshProUGUI));
                root.transform.SetParent(content.transform, false);
                var rect = (RectTransform)root.transform;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(40f, 40f);
                rect.offsetMax = new Vector2(-40f, -40f);
                thankYou = root.GetComponent<TextMeshProUGUI>();
                thankYou.font = subtitle.font;
                thankYou.fontSharedMaterial = subtitle.fontSharedMaterial;
                thankYou.color = Color.white;
                thankYou.alignment = TextAlignmentOptions.Center;
                thankYou.textWrappingMode = TextWrappingModes.NoWrap;
                thankYou.raycastTarget = false;
            }
            thankYou.text = "Thank you for playing!";
            thankYou.fontSize = thankYouFontSize;
            thankYou.enableAutoSizing = true;
            thankYou.fontSizeMin = Mathf.Min(24f, thankYouFontSize);
            thankYou.fontSizeMax = thankYouFontSize;
            thankYou.gameObject.SetActive(true);
            // Keep the black background, silence and world-input lease. Tab can still open the menu.
        }

        private void UpdateQuitInput()
        {
            var keyboard = Keyboard.current;
            if (quitRequested || keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            { clickArmed = false; return; }
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (!mouse.leftButton.isPressed) { clickArmed = true; return; }
            if (!clickArmed || !mouse.leftButton.wasPressedThisFrame) return;
            clickArmed = false;
            quitRequested = true;
            gate.ConsumeInput();
            consumedFrame = Time.frameCount;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void LateUpdate()
        {
            if (!IsBlocking) return;
            HideHud();
            MuteSceneAudio();
        }

        private void HideHud()
        {
            if (hiddenContent == null) return;
            foreach (var group in hiddenContent)
            {
                if (group == null) continue;
                if (!hiddenAlphas.ContainsKey(group)) hiddenAlphas.Add(group, group.alpha);
                group.alpha = 0f;
            }
        }

        private void MuteSceneAudio()
        {
            SharedAudioManager.SuppressScene(this, true);
        }

        private void ShowContent(bool visible)
        {
            if (content == null) return;
            content.alpha = visible ? 1f : 0f;
            SetNextAvailable(false);
            content.gameObject.SetActive(visible);
        }

        private void Fail(string issue)
        {
            Debug.LogError("STREET_CH2_ENDING: " + issue + " Playback did not complete; opening the existing menu.", this);
            state = PlaybackState.Failed;
            SetNextAvailable(false);
            clickArmed = false;
            if (thankYou != null) thankYou.gameObject.SetActive(false);
            if (image != null) image.texture = null;
            if (subtitle != null) subtitle.text = string.Empty;
            if (subtitlePanel != null) subtitlePanel.SetActive(false);
            if (!CompactDistrictDemoController.ShowEndingMenuFor(this)) Cancel();
        }

        public void Cancel()
        {
            ++serial;
            state = PlaybackState.Cancelled;
            currentCard = -1;
            clickArmed = false;
            quitRequested = false;
            ShowContent(false);
            if (thankYou != null) thankYou.gameObject.SetActive(false);
            if (subtitle != null) subtitle.text = string.Empty;
            SharedAudioManager.ReleaseSuppression(this);
            foreach (var pair in hiddenAlphas) if (pair.Key != null && pair.Key.alpha == 0f) pair.Key.alpha = pair.Value;
            hiddenAlphas.Clear();
            lease?.Dispose();
            lease = null;
            if (gate != null) { gate.ConsumeInput(); consumedFrame = Time.frameCount; }
            gate = null;
        }

        private void OnDisable()
        {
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
