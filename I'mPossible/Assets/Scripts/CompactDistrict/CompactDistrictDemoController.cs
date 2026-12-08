using System;
using System.Collections.Generic;
using ImPossible.CompactDistrict.Q1;
using ImPossible.PostOffice.Common;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ImPossible.CompactDistrict
{
    /// <summary>Scene-owned pause and development presentation controls for the two-delivery street.</summary>
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(-350)]
    public sealed class CompactDistrictDemoController : MonoBehaviour
    {
        [Tooltip("Play the opening cinematic. Dev Mode can still skip it in the Editor and Development Builds.")]
        [SerializeField] private bool showIntro = false;
        [Tooltip("Allow the legacy ending slideshow's explicit development preview. Formal completion always uses S07/Ch3.")]
        [SerializeField] private bool showEnding = false;
        [Tooltip("Skip the Street opening cinematic in the Editor and Development Builds. Independent of the chapter tutorial.")]
        [SerializeField] private bool devMode;
        [SerializeField] private Q1DeliveryController q1;
        [SerializeField] private CompactDistrictTestPlayer player;
        [SerializeField] private DistrictDeliveryHub hub;
        [SerializeField] private CanvasGroup pauseContent;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private UnityEngine.UI.Button postOfficeButton;
        [SerializeField] private TMPro.TMP_FontAsset pauseTitleFont, pauseTextFont;
        [SerializeField] private string streetScenePath = "Assets/Scenes/CompactDistrict_dev.unity";
        [SerializeField] private string postOfficeScenePath = "Assets/Scenes/PostOffice.unity";

        private static CompactDistrictDemoController instance;
        private readonly InspectionInputAdapter input = new InspectionInputAdapter();
        private readonly List<AudioSource> independentAudio = new List<AudioSource>();
        private readonly Dictionary<Animator, float> independentAnimators = new Dictionary<Animator, float>();
        private PlayerControlGate gate;
        private PlayerControlGate.Lease pauseLease;
        private SharedGameSession session;
        private bool paused, loading, ready, subscribed;
        private float previousTimeScale, pauseStartedAt, pausedSeconds;
        private bool previousAudioPause;
        private GameObject sharedPauseMenu;
        private int consumedFrame = -1;

        public static bool IsStreetScene(Component target) => target != null &&
            (IsChapterScene(target.gameObject.scene.name, "Ch2_Dev") || target.gameObject.scene.name == "CompactDistrict_dev");

        /// <summary>True for the chapter scene itself and its working copies named chapter + "_..." (e.g. Ch2_Dev_withNPCs).</summary>
        public static bool IsChapterScene(string sceneName, string chapterScene) => sceneName != null &&
            (sceneName == chapterScene || sceneName.StartsWith(chapterScene + "_", System.StringComparison.Ordinal));

        internal static bool UsesEscapePause(Component target) => target.gameObject.scene.name == "Ch2_Dev_withNPCs";

        public bool DevMode
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return devMode && isActiveAndEnabled && IsStreetScene(this);
#else
                return false;
#endif
            }
        }
        public bool IsPaused => paused;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool CanPreviewEnding => Application.isPlaying && showEnding && isActiveAndEnabled && ready && !loading &&
            IsStreetScene(this) && q1 != null && q1.CanPreviewEnding &&
            gate != null && !gate.HasBlockingOwnerExcept(pauseLease, ControlChannels.All);

        [ContextMenu("Play Ending Now (Play Mode)")]
        public void PreviewEnding()
        {
            if (!CanPreviewEnding)
            {
                Debug.LogWarning("Ending preview needs Show Ending enabled, Play Mode and an idle street. Finish the opening / Hub and close inspections or dialogue first.", this);
                return;
            }
            bool wasPaused = paused;
            Resume();
            ConsumeInput();
            if (!q1.TryPreviewEnding() && wasPaused) Pause();
        }
#endif

        private static CompactDistrictDemoController For(Component target) => instance != null && instance.isActiveAndEnabled &&
            IsStreetScene(instance) &&
            target != null && target.gameObject.scene == instance.gameObject.scene ? instance : null;
        public static bool PausedFor(Component target) => For(target)?.paused == true;
        public static bool BlocksInputFor(Component target)
            => BlocksMenuInputFor(target) || StreetChapterTwoIntroController.BlocksInputFor(target) ||
                StreetChapterTwoEndingController.BlocksInputFor(target) || StreetChapterThreeHandoffController.BlocksFor(target);
        public static bool BlocksMenuInputFor(Component target)
        {
            var demo = For(target);
            return demo != null && (demo.paused || demo.loading || demo.consumedFrame == Time.frameCount);
        }
        public static bool SkipOpeningFor(Component target)
        {
            var demo = For(target);
            return demo != null && (!demo.showIntro || demo.DevMode);
        }
        public static bool ShowEndingFor(Component target) => For(target)?.showEnding == true;
        public static bool CanShowEndingMenuFor(Component target)
        {
            var demo = For(target);
            return demo != null && demo.ready && !demo.loading && demo.gate != null &&
                demo.sharedPauseMenu != null;
        }

        public static bool ShowEndingMenuFor(Component target)
        {
            if (!CanShowEndingMenuFor(target)) return false;
            var demo = For(target);
            demo.ConsumeInput();
            demo.Pause();
            return demo.paused;
        }

        // Unity cannot cancel an accepted asynchronous load. Prevent competing source-menu actions.
        public static bool TryLockSceneHandoffFor(Component target)
        {
            var demo = For(target);
            if (demo == null || !demo.ready || demo.paused || demo.loading) return false;
            demo.loading = true;
            demo.ShowMenu(false);
            demo.ConsumeInput();
            return true;
        }

        public static void ReleaseSceneHandoffFor(Component target)
        {
            var demo = For(target);
            if (demo == null) return;
            demo.loading = false;
            demo.ConsumeInput();
        }
        // Real-time safeguards must not expire while the presentation is paused.
        public static float ActiveRealtimeFor(Component target)
        {
            var demo = For(target);
            return demo == null ? Time.realtimeSinceStartup : Time.realtimeSinceStartup - demo.pausedSeconds -
                (demo.paused ? Time.realtimeSinceStartup - demo.pauseStartedAt : 0f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            instance = this;
            session = SharedGameSession.Ensure();
            session.RunResetting += ResetRun;
            subscribed = true;
            EnsurePauseMenu();
            ShowMenu(false);
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            // Q1's Awake creates the control gate when the saved player has none.
            gate = player != null ? player.ControlGate : null;
            ready = q1 != null && player != null && gate != null && hub != null && sharedPauseMenu != null;
            if (!ready)
                Debug.LogError("Street demo needs Q1, Player, ControlGate, Hub and the shared pause menu.", this);
            if (hub != null) hub.ShowBothCards();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (!ready) return;
            var keyboard = Keyboard.current;
            bool pausePressed = keyboard != null && (keyboard.tabKey.wasPressedThisFrame ||
                UsesEscapePause(this) && keyboard.escapeKey.wasPressedThisFrame);
            if (loading)
            {
                if (pausePressed) ConsumeInput();
                return;
            }
            if (q1 == null || !q1.isActiveAndEnabled) { ResetRun(); return; }
            if (pausePressed)
            {
                ConsumeInput();
                if (paused) Resume(); else Pause();
            }
        }

        private void ConsumeInput()
        {
            consumedFrame = Time.frameCount;
            input.ConsumeEscape();
            gate?.ConsumeInput();
        }

        private void Pause()
        {
            if (paused || !ready || loading) return;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            pauseStartedAt = Time.realtimeSinceStartup;
            paused = true;
            pauseLease = gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            // Explicitly handle scene media that opts out of Unity's scaled clocks.
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (source.gameObject.scene == gameObject.scene && source.ignoreListenerPause && source.isPlaying)
                { independentAudio.Add(source); source.Pause(); }
            foreach (var animator in FindObjectsByType<Animator>(FindObjectsSortMode.None))
                if (animator.gameObject.scene == gameObject.scene && animator.updateMode == AnimatorUpdateMode.UnscaledTime)
                { independentAnimators[animator] = animator.speed; animator.speed = 0f; }
            ShowMenu(true);
        }

        private void Resume()
        {
            if (!paused) { ShowMenu(false); return; }
            pausedSeconds += Time.realtimeSinceStartup - pauseStartedAt;
            paused = false;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            foreach (var source in independentAudio) if (source != null) source.UnPause();
            independentAudio.Clear();
            foreach (var pair in independentAnimators) if (pair.Key != null) pair.Key.speed = pair.Value;
            independentAnimators.Clear();
            ShowMenu(false);
            pauseLease?.Dispose();
            pauseLease = null;
            ConsumeInput();
        }

        private void ShowMenu(bool visible)
        {
            // Keep saved development controls available to tooling, but use the shared menu in play.
            if (pauseContent != null && pauseContent.gameObject != gameObject)
            {
                pauseContent.alpha = 0f;
                pauseContent.interactable = pauseContent.blocksRaycasts = false;
                pauseContent.gameObject.SetActive(false);
            }
            if (sharedPauseMenu != null) sharedPauseMenu.SetActive(visible);
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }

        private void EnsurePauseMenu()
        {
            if (sharedPauseMenu != null) return;
            sharedPauseMenu = PostOfficePauseMenu.CreatePauseInterface(transform, "Ch2 Pause Menu",
                Resume, Quit, pauseTitleFont, pauseTextFont);
        }

        public void Quit()
        {
            if (!paused) return;
            ConsumeInput();
            PostOfficePauseMenu.QuitApplication();
        }

        public void RestartStreet() { if (ready && paused) LoadScene(streetScenePath); }
        public void GoToPostOffice() { if (ready && paused) LoadScene(postOfficeScenePath); }

        private void LoadScene(string path)
        {
            if (loading) return;
            bool wasPaused = paused;
            try
            {
#if UNITY_EDITOR
                if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) == null)
                    throw new InvalidOperationException("Scene asset is unavailable: " + path);
#else
                if (!Application.CanStreamedLevelBeLoaded(path))
                    throw new InvalidOperationException("Demo scene is not in this Player's scene list: " + path);
#endif
                loading = true;
                restartButton.interactable = postOfficeButton.interactable = false;
                ConsumeInput();
                Resume();
#if UNITY_EDITOR
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#else
                SceneManager.LoadScene(path, LoadSceneMode.Single);
#endif
            }
            catch (Exception ex)
            {
                loading = false;
                restartButton.interactable = postOfficeButton.interactable = true;
                if (wasPaused && !paused) Pause();
                ConsumeInput();
                Debug.LogError("Street demo scene load failed; use the pause menu to retry. " + ex.Message, this);
            }
        }

        private void ResetRun()
        {
            Resume();
        }

        private void OnDisable()
        {
            // Edit-mode domain reload must not rewrite the saved Hub/demo visibility.
            if (!Application.isPlaying && !subscribed) return;
            if (subscribed)
            {
                if (session != null) session.RunResetting -= ResetRun;
                subscribed = false;
            }
            ResetRun();
            if (sharedPauseMenu != null) Destroy(sharedPauseMenu);
            if (instance == this) instance = null;
        }
    }
}
