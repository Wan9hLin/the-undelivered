using System;
using System.Collections.Generic;
using ImPossible.CompactDistrict;
using ImPossible.PostOffice.Common;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.Chapter3
{
    /// <summary>Scene-owned exploration and chapter lifecycle; never resets the Ch2 session.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-300)]
    public sealed class Chapter3Foundation : MonoBehaviour, IDistrictExplorationContext
    {
        public CompactDistrictTestPlayer player;
        public Camera viewCamera;
        public PlayerControlGate controlGate;
        public DistrictPlayerViewMotion viewMotion;
        public DistrictInteractionReticle reticle;
        public StreetAudioFeedback audioFeedback;
        public Chapter3InteractionSelector selector;
        public Transform blueHouse, blueHouseResident;
        public Chapter3InteractionTarget[] targets = Array.Empty<Chapter3InteractionTarget>();
        public CanvasGroup pauseContent;
        public UnityEngine.UI.Button continueButton, restartButton;
        public TextMeshProUGUI statusLabel;
        [SerializeField] private TMP_FontAsset pauseTitleFont, pauseTextFont;

        [Header("Chapter tutorial")]
        [SerializeField, Tooltip("Tut: practice opening and closing the blue house letter before exploring.")] private bool enableTutorial = true;
        [SerializeField] private Chapter3LetterInspection tutorialLetters;
        [SerializeField] private UnityEngine.UI.Button tutorialNextButton;
        [SerializeField] private TMP_Text tutorialNextLabel, tutorialHint;
        private readonly LetterHubTutorial tutorial = new LetterHubTutorial();
        private bool tutorialPending;
        internal LetterHubTutorial Tutorial => tutorial;

        [SerializeField] private int generation;
        [SerializeField] private int ownedPresentationCount;
        [SerializeField, TextArea] private string diagnostic;
        private static int nextGeneration;
        private readonly Dictionary<int, PresentationLease> presentations = new Dictionary<int, PresentationLease>();
        private readonly List<AudioSource> pausedAudio = new List<AudioSource>();
        private readonly Dictionary<Animator, float> pausedAnimators = new Dictionary<Animator, float>();
        private readonly InspectionInputAdapter input = new InspectionInputAdapter();
        private PlayerControlGate.Lease pauseLease, errorLease;
        private Vector3 initialPosition, initialCameraLocalPosition;
        private Quaternion initialRotation, initialCameraLocalRotation;
        private bool poseCaptured, ready, paused, resetting, releaseRequired, sceneHandoffPending;
        private float previousTimeScale;
        private bool previousAudioPause;
        private int blockedThroughFrame = -1, nextLease;
        private GameObject fallbackMenu;
        private GameObject sharedPauseMenu;
        private CompactDistrictTestPlayer errorSuppressedPlayer;
        private bool previousInputSuppressed;
        private string streetEntryIssue = "";
        private PlayerControlGate EffectiveGate => controlGate != null ? controlGate : player != null ? player.ControlGate : null;

        public CompactDistrictTestPlayer Player => player;
        public Camera ViewCamera => viewCamera;
        public int Generation => generation;
        public bool IsPaused => paused;
        internal bool UsesEscapePause => gameObject.scene.name == "Ch3_Dev_withNPCs";
        public bool IsReady => ready && !resetting;
        public bool IsLetterInstructionActive => tutorial.IsActive;
        public bool EnteredFromStreet { get; private set; }
        public bool SceneHandoffPending => sceneHandoffPending;
        public int OwnedPresentationCount => ownedPresentationCount;
        public string Diagnostic => diagnostic;
        public string LastInteraction { get; private set; } = "";
        public IReadOnlyList<Chapter3InteractionTarget> Targets => targets ?? Array.Empty<Chapter3InteractionTarget>();
        public event Action<Chapter3InteractionTarget, int> InteractionRequested;
        /// <summary>Old generation is already invalid when this fires. Cancel owned work here.</summary>
        public event Action<int> ChapterResetting;
        public event Action<int> ChapterRestarted;

        public bool CanExplore => ExploreReady(false);
        /// <summary>Like CanExplore, but the letter Hub also stays usable while Alt shows the cursor.</summary>
        internal bool CanUseLetterHub => ExploreReady(true);

        private bool ExploreReady(bool allowCursorPeek) => Application.isPlaying && isActiveAndEnabled && ready && !paused && !resetting && !sceneHandoffPending && !tutorialPending && !tutorial.IsActive &&
            !releaseRequired && Time.frameCount > blockedThroughFrame && Time.timeScale > 0f &&
            player != null && player.isActiveAndEnabled && !player.InputSuppressed &&
            (player.CursorLocked && Cursor.lockState == CursorLockMode.Locked || allowCursorPeek && player.CursorPeeking) &&
            viewCamera != null && viewCamera.isActiveAndEnabled &&
            controlGate != null && !controlGate.InputConsumed && !controlGate.HasCursorOwner &&
            controlGate.Allows(ControlChannels.All);

        public sealed class PresentationLease : IDisposable
        {
            private Chapter3Foundation owner;
            private PlayerControlGate.Lease inputLease;
            internal readonly int id;
            public int Generation { get; }
            public bool IsCurrent => owner != null && owner.IsCurrent(Generation);
            internal PresentationLease(Chapter3Foundation owner, int id, int generation, PlayerControlGate.Lease inputLease)
            { this.owner = owner; this.id = id; Generation = generation; this.inputLease = inputLease; }
            public void Dispose()
            {
                if (owner == null) return;
                var previousOwner = owner;
                owner = null;
                inputLease?.Dispose();
                inputLease = null;
                previousOwner.ReleasePresentation(id);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => nextGeneration = 0;

        private void Awake() => CaptureInitialPose();
        private void OnEnable()
        {
            generation = ++nextGeneration;
            EnteredFromStreet = Chapter3StreetEntry.BindExisting(this, out streetEntryIssue);
            tutorialPending = enableTutorial;
            CaptureInitialPose();
            EnsureMenu();
            continueButton.onClick.AddListener(Resume);
            restartButton.onClick.AddListener(RestartChapter);
            ConsumeWorldInput();
            ValidateBindings();
        }

        private void CaptureInitialPose()
        {
            if (poseCaptured || player == null || viewCamera == null) return;
            initialPosition = player.transform.position;
            initialRotation = player.transform.rotation;
            initialCameraLocalPosition = viewCamera.transform.localPosition;
            initialCameraLocalRotation = viewCamera.transform.localRotation;
            poseCaptured = true;
        }

        public bool ContainsTarget(Chapter3InteractionTarget target) => targets != null && Array.IndexOf(targets, target) >= 0;
        public bool IsCurrent(int expectedGeneration) => Application.isPlaying && isActiveAndEnabled &&
            ready && !resetting && generation == expectedGeneration;

        /// <summary>Called synchronously by this chapter's sole world selector. No story is completed here.</summary>
        public bool TryRequestInteraction(Chapter3InteractionTarget target, int expectedGeneration)
        {
            if (!CanExplore || !IsCurrent(expectedGeneration) || !ContainsTarget(target) || !target.IsAvailable) return false;
            ConsumeWorldInput();
            LastInteraction = target.targetId + " @ generation " + generation;
            Debug.Log("Ch3 interaction requested: " + LastInteraction +
                (InteractionRequested == null ? " (foundation only; story receiver not installed)." : "."), target);
            InteractionRequested?.Invoke(target, generation);
            return true;
        }

        /// <summary>Downstream presentations own only this returned lease; Dispose it on completion/cancel.</summary>
        public PresentationLease AcquirePresentation(int expectedGeneration,
            SharedCursorPolicy cursor = SharedCursorPolicy.Free, ControlChannels channels = ControlChannels.All)
        {
            if (!IsCurrent(expectedGeneration) || controlGate == null) return null;
            var lease = new PresentationLease(this, ++nextLease, generation, controlGate.Acquire(channels, cursor));
            presentations.Add(lease.id, lease);
            ownedPresentationCount = presentations.Count;
            selector?.ClearSelection();
            audioFeedback?.StopWalking();
            ConsumeWorldInput();
            return lease;
        }

        private void ReleasePresentation(int id)
        {
            presentations.Remove(id);
            ownedPresentationCount = presentations.Count;
            ConsumeWorldInput();
        }

        private void BeginTutorial()
        {
            tutorialPending = false;
            tutorial.Cancel();
            if (!enableTutorial) return;
            int entryGeneration = generation;
            if (tutorialLetters != null) tutorialLetters.SetTutorial(tutorial);
            tutorial.Begin(controlGate, tutorialLetters != null ? tutorialLetters.hub : null,
                tutorialNextButton, tutorialNextLabel, tutorialHint, 1, 1.6f, .6f,
                () => IsCurrent(entryGeneration) && !sceneHandoffPending,
                () => paused || sceneHandoffPending, ConsumeWorldInput, null,
                () => { if (tutorialLetters != null) tutorialLetters.Close(); });
        }

        private void Update()
        {
            if (tutorialPending && ready && !paused && !sceneHandoffPending) BeginTutorial();
            tutorial.Tick();
            if (releaseRequired && (Keyboard.current == null || (!Keyboard.current.eKey.isPressed &&
                !Keyboard.current.enterKey.isPressed && !Keyboard.current.numpadEnterKey.isPressed)) &&
                (Mouse.current == null || !Mouse.current.leftButton.isPressed))
            { releaseRequired = false; blockedThroughFrame = Time.frameCount; }

            string issue = BindingIssue();
            if (issue != diagnostic) ValidateBindings();
            var keyboard = Keyboard.current;
            bool pausePressed = keyboard != null && (keyboard.tabKey.wasPressedThisFrame ||
                UsesEscapePause && keyboard.escapeKey.wasPressedThisFrame);
            if (sceneHandoffPending || UsesEscapePause && Chapter3StreetEntry.HasPendingLoad)
            {
                if (pausePressed) ConsumeWorldInput();
                return;
            }
            if (pausePressed)
            {
                if (paused) Resume(); else Pause();
                return;
            }
            // Consume the mouse press that recaptures the cursor before the player/selector can use it.
            // An Alt peek is not a lost cursor: its clicks belong to the letter Hub.
            if (ready && !paused && player != null && !player.CursorLocked && !player.CursorPeeking && controlGate != null &&
                !controlGate.HasCursorOwner && controlGate.Allows(ControlChannels.All) &&
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            { player.SetCursorLocked(true); ConsumeWorldInput(); }
        }

        private string BindingIssue()
        {
            if (!string.IsNullOrEmpty(streetEntryIssue)) return streetEntryIssue;
            if (player == null || player.gameObject.scene != gameObject.scene) return "Player: assign this scene's CompactDistrictTestPlayer.";
            if (viewCamera == null || viewCamera.gameObject.scene != gameObject.scene ||
                !viewCamera.transform.IsChildOf(player.transform)) return "Camera: assign Player/FirstPersonCamera.";
            if (controlGate == null || controlGate != player.ControlGate) return "ControlGate: assign the gate on Player.";
            if (player.GetComponent<CharacterController>() == null) return "Player: CharacterController is missing.";
            if (!ConfiguredActive(viewMotion) || viewMotion.explorationContext != this || viewMotion.player != player ||
                viewMotion.viewCamera != viewCamera || !ConfiguredActive(reticle) || reticle.exploration != viewMotion)
                return "Exploration: bind view motion, chapter context and reticle to this Player/Camera.";
            if (!ConfiguredActive(audioFeedback) || player.audioFeedback != audioFeedback || audioFeedback.playerWalk == null ||
                audioFeedback.router == null || !audioFeedback.router.IsConfigured) return "Footsteps: assign existing walk clip, audio feedback and configured SharedAudioRouter.";
            if (!ConfiguredActive(selector) || selector.chapter != this || !selector.HasConfiguredView)
                return "Interaction: assign this chapter's selector and configured WorldInteractionTagView prefab.";
            if (blueHouse == null || blueHouseResident == null || blueHouse.gameObject.scene != gameObject.scene ||
                blueHouseResident.gameObject.scene != gameObject.scene) return "Scene: bind existing blue house and resident.";
            if (targets == null || targets.Length == 0) return "Targets: bind the existing house, resident, timetable and ticket seller.";
            var ids = new HashSet<Chapter3TargetId>();
            for (int index = 0; index < targets.Length; index++)
            {
                var target = targets[index];
                if (target == null) return "Targets[" + index + "]: missing scene target reference. Repair this array entry in Chapter3Foundation.";
                if (target.chapter != this) return "Targets[" + index + "] " + target.name +
                    ": assign this scene's Chapter3Foundation as the target's chapter.";
                if (!ids.Add(target.targetId)) return "Targets: duplicate identity " + target.targetId + ".";
                if (target.BindingIssue != null) return target.name + ": " + target.BindingIssue;
            }
            if (ids.Count != 4) return "Targets: all four foundation target identities are required.";
            return "";
        }

        // This owner enables at -300, before its feedback/selector peers (50/100/150).
        // isActiveAndEnabled also requires the peer's OnEnable to have run, so it is
        // unsuitable for validating saved configuration during this OnEnable.
        private static bool ConfiguredActive(Behaviour component) => component != null &&
            component.enabled && component.gameObject.activeInHierarchy;

        private void ValidateBindings()
        {
            diagnostic = BindingIssue();
            ready = diagnostic.Length == 0;
            errorLease?.Dispose(); errorLease = null;
            ReleaseErrorSuppression();
            if (!ready)
            {
                errorLease = EffectiveGate != null ? EffectiveGate.Acquire(ControlChannels.All, SharedCursorPolicy.Free) : null;
                if (errorLease == null && player != null)
                {
                    errorSuppressedPlayer = player;
                    previousInputSuppressed = player.InputSuppressed;
                    player.SetInspectionInputSuppressed(true);
                }
                selector?.ClearSelection();
                audioFeedback?.StopAllFeedback();
                Debug.LogError("Ch3 foundation: " + diagnostic + " Use the chapter menu to retry/restart after repairing the reference.", this);
                Pause();
            }
            else if (!paused) ShowMenu(false);
            UpdateMenuText();
        }

        private void ReleaseErrorSuppression()
        {
            if (errorSuppressedPlayer != null) errorSuppressedPlayer.SetInspectionInputSuppressed(previousInputSuppressed);
            errorSuppressedPlayer = null;
        }

        private void ConsumeWorldInput()
        {
            blockedThroughFrame = Time.frameCount;
            releaseRequired = true;
            input.ConsumeEscape();
            EffectiveGate?.ConsumeInput();
        }

        internal void ConsumeStreetArrivalInput() => ConsumeWorldInput();

        internal void RejectStreetArrival(string issue)
        {
            streetEntryIssue = issue;
            EnteredFromStreet = false;
            tutorialPending = false;
            tutorial.Cancel();
            ValidateBindings();
        }

        public void Pause()
        {
            if (paused || sceneHandoffPending) return;
            paused = true;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            pauseLease = EffectiveGate != null ? EffectiveGate.Acquire(ControlChannels.All, SharedCursorPolicy.Free) : null;
            if (EffectiveGate == null) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            selector?.ClearSelection();
            audioFeedback?.StopWalking();
            ConsumeWorldInput();
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (source.gameObject.scene == gameObject.scene && source.ignoreListenerPause && source.isPlaying)
                { pausedAudio.Add(source); source.Pause(); }
            foreach (var animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
                if (animator.gameObject.scene == gameObject.scene && animator.updateMode == AnimatorUpdateMode.UnscaledTime)
                { pausedAnimators[animator] = animator.speed; animator.speed = 0f; }
            Time.timeScale = 0f;
            AudioListener.pause = true;
            ShowMenu(true);
        }

        public void Resume()
        {
            if (!ready) { ShowMenu(true); return; }
            RestorePause();
            ConsumeWorldInput();
        }

        private void RestorePause()
        {
            if (paused)
            {
                paused = false;
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
                foreach (var source in pausedAudio) if (source != null) source.UnPause();
                foreach (var item in pausedAnimators) if (item.Key != null) item.Key.speed = item.Value;
                pausedAudio.Clear(); pausedAnimators.Clear();
            }
            pauseLease?.Dispose(); pauseLease = null;
            ShowMenu(false);
        }

        public void RestartChapter()
        {
            if (!Application.isPlaying || resetting || sceneHandoffPending) return;
            streetEntryIssue = "";
            int released = presentations.Count;
            ResetChapterWork();
            // Normal scene unload only cancels local work; an explicit restart also clears the choice.
            SharedGameSession.Ensure().State.ResetChapter3FinalChoice();
            SharedGameSession.Ensure().State.TrySetBool(SharedStateStore.BlueHouseChecked, false);
            SharedGameSession.Ensure().State.TrySetBool(SharedStateStore.IslandClueHeard, false);
            RestorePause();
            errorLease?.Dispose(); errorLease = null;
            ReleaseErrorSuppression();
            CaptureInitialPose();
            if (poseCaptured && player != null && viewCamera != null)
            {
                // ResetPose resets private movement state; an ephemeral marker never relocates a saved scene object.
                var marker = new GameObject("Ch3 Runtime Reset Pose");
                marker.hideFlags = HideFlags.HideAndDontSave;
                marker.transform.SetPositionAndRotation(initialPosition, initialRotation);
                player.ResetPose(marker.transform);
                Destroy(marker);
                viewCamera.transform.localPosition = initialCameraLocalPosition;
                player.SetViewRotation(initialRotation * initialCameraLocalRotation);
                player.transform.rotation = initialRotation;
                viewCamera.transform.localRotation = initialCameraLocalRotation;
            }
            LastInteraction = "";
            ConsumeWorldInput();
            ValidateBindings();
            Debug.Log($"Ch3 restart generation={generation}; pose={initialPosition:F5}; released presentations={released}; owned remaining={ownedPresentationCount}; ready={ready}. Ch2 session preserved.", this);
            tutorialPending = enableTutorial;
            if (ready) Notify(ChapterRestarted, generation);
        }

        /// <summary>Unity cannot cancel an accepted scene load. Freeze the source menu until arrival or rejection.</summary>
        public bool TryLockSceneHandoff(int expectedGeneration)
        {
            if (!IsCurrent(expectedGeneration) || paused || sceneHandoffPending) return false;
            sceneHandoffPending = true; ShowMenu(false); ConsumeWorldInput(); return true;
        }
        public void ReleaseSceneHandoff(int expectedGeneration)
        {
            if (generation != expectedGeneration) return;
            sceneHandoffPending = false; ConsumeWorldInput();
        }

        private void ResetChapterWork()
        {
            resetting = true;
            tutorialPending = false;
            tutorial.Cancel();
            sceneHandoffPending = false;
            int invalidated = generation;
            generation = ++nextGeneration;
            selector?.ClearSelection();
            try { Notify(ChapterResetting, invalidated); }
            finally
            {
                foreach (var lease in new List<PresentationLease>(presentations.Values)) lease.Dispose();
                audioFeedback?.StopAllFeedback();
                resetting = false;
            }
        }

        private void Notify(Action<int> handlers, int value)
        {
            if (handlers == null) return;
            foreach (Action<int> handler in handlers.GetInvocationList())
                try { handler(value); } catch (Exception ex) { Debug.LogException(ex, this); }
        }

        private void EnsureMenu()
        {
            if (sharedPauseMenu == null)
                sharedPauseMenu = PostOfficePauseMenu.CreatePauseInterface(transform, "Ch3 Pause Menu",
                    Resume, Quit, pauseTitleFont, pauseTextFont);
            if (pauseContent != null && continueButton != null && restartButton != null) return;
            fallbackMenu = DistrictDeliveryUI.Canvas(transform, "Ch3 Recovery Menu", 200, true);
            var panel = DistrictDeliveryUI.Rect(fallbackMenu.transform, "Panel", new Vector2(.5f, .5f),
                new Vector2(.5f, .5f), new Vector2(900f, 400f), Vector2.zero);
            var image = panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = new Color(.04f, .06f, .08f, .98f);
            pauseContent = panel.gameObject.AddComponent<CanvasGroup>();
            statusLabel = DistrictDeliveryUI.Text(panel, "Status", 24f);
            statusLabel.rectTransform.anchorMin = new Vector2(0f, .4f);
            statusLabel.rectTransform.anchorMax = Vector2.one;
            continueButton = DistrictDeliveryUI.Button(panel, "Continue", new Vector2(-150f, -130f),
                new Vector2(240f, 55f), () => { }, out var continueLabel);
            restartButton = DistrictDeliveryUI.Button(panel, "Restart", new Vector2(150f, -130f),
                new Vector2(240f, 55f), () => { }, out var restartLabel);
            continueLabel.text = "Continue / 继续";
            restartLabel.text = "Restart chapter / 本章重开";
        }

        private void UpdateMenuText()
        {
            if (statusLabel != null) statusLabel.text = ready
                ? "Chapter 3 / 第三章\nTab: pause / continue · 暂停 / 继续\nE: interact · 交互"
                : "Ch3 configuration / 配置缺失\n" + diagnostic + "\nRepair the reference, then restart / 修复引用后重开";
            if (continueButton != null) continueButton.interactable = ready;
        }

        private void ShowMenu(bool visible)
        {
            UpdateMenuText();
            if (sharedPauseMenu != null) sharedPauseMenu.SetActive(visible && ready);
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            // Configuration failures retain their diagnostic and recovery controls.
            visible = visible && !ready;
            if (pauseContent == null) return;
            pauseContent.alpha = visible ? 1f : 0f;
            pauseContent.interactable = pauseContent.blocksRaycasts = visible;
            pauseContent.gameObject.SetActive(visible);
        }

        public void Quit()
        {
            if (!paused) return;
            ConsumeWorldInput();
            PostOfficePauseMenu.QuitApplication();
        }

        [ContextMenu("Log Chapter State (Play Mode)")]
        private void LogChapterState() => Debug.Log($"Ch3 generation={generation}; ready={ready}; paused={paused}; owned presentations={ownedPresentationCount}; last={LastInteraction}; diagnostic={diagnostic}", this);

        private void OnDisable()
        {
            ResetChapterWork();
            RestorePause();
            errorLease?.Dispose(); errorLease = null;
            ReleaseErrorSuppression();
            if (continueButton != null) continueButton.onClick.RemoveListener(Resume);
            if (restartButton != null) restartButton.onClick.RemoveListener(RestartChapter);
            ready = false;
            if (fallbackMenu != null) Destroy(fallbackMenu);
            if (sharedPauseMenu != null) Destroy(sharedPauseMenu);
        }
    }
}
