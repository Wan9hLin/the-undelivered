using System.Collections.Generic;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H4;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Video;

namespace ImPossible.PostOffice.Common
{
    /// <summary>PostOffice-only pause owner; releases only its own controls, clocks and media changes.</summary>
    [DefaultExecutionOrder(-500)]
    [DisallowMultipleComponent]
    public sealed class PostOfficePauseMenu : MonoBehaviour
    {
        public PostOfficeChapterOneController chapter;
        public PostOfficeStartMenu startMenu;
        public PostOfficeS06Controller chapterTwo;

        private struct PlayingVideo
        {
            public VideoPlayer player;
            public VideoClip clip;
            public string url;
        }
        private struct AudioState
        {
            public AudioSource source;
            public bool ignoreListenerPause;
            public float volume;
        }
        private readonly List<PlayingVideo> videos = new List<PlayingVideo>();
        private readonly List<AudioState> audio = new List<AudioState>();
        private SharedGameSession session;
        private PlayerControlGate.Lease inputLease;
        private GameObject canvasRoot;
        private bool paused, previousListenerPause;
        private float previousTimeScale;
        public bool IsPaused => paused;

        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += CancelPause;
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (paused) Resume();
            else TryPause();
        }

        public bool TryPause()
        {
            if (paused || !isActiveAndEnabled || chapter == null || chapter.controlGate == null ||
                chapter.opening == null || !chapter.opening.isActiveAndEnabled || Time.timeScale <= 0f ||
                startMenu != null && startMenu.IsShowing ||
                chapterTwo != null && chapterTwo.Stage == PostOfficeS06Controller.S06Stage.Loading) return false;
            BuildInterface();
            previousTimeScale = Time.timeScale;
            previousListenerPause = AudioListener.pause;
            videos.Clear();
            foreach (var player in FindObjectsByType<VideoPlayer>(FindObjectsSortMode.None))
            {
                if (player.gameObject.scene != gameObject.scene || !player.isPlaying) continue;
                videos.Add(new PlayingVideo { player = player, clip = player.clip, url = player.url });
                player.Pause();
            }
            audio.Clear();
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!source.gameObject.scene.IsValid()) continue;
                audio.Add(new AudioState { source = source, ignoreListenerPause = source.ignoreListenerPause,
                    volume = source.volume });
                source.ignoreListenerPause = false;
            }
            paused = true;
            inputLease = chapter.controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
            chapter.controlGate.ConsumeInput();
            Time.timeScale = 0f;
            AudioListener.pause = true;
            canvasRoot.SetActive(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            return true;
        }

        public void Resume() => Restore(true);

        public void Quit()
        {
            if (!paused) return;
            chapter.controlGate.ConsumeInput();
            QuitApplication();
        }

        public static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void LateUpdate()
        {
            if (!paused) return;
            // The existing room fade uses real delta time; hold its level without stopping/restarting the sound.
            foreach (var state in audio)
                if (state.source != null) state.source.volume = state.volume;
        }

        private void Restore(bool resumeMedia)
        {
            if (!paused) return;
            paused = false;
            if (canvasRoot != null) canvasRoot.SetActive(false);
            foreach (var state in audio)
            {
                if (state.source == null) continue;
                state.source.volume = state.volume;
                state.source.ignoreListenerPause = state.ignoreListenerPause;
            }
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousListenerPause;
            if (resumeMedia)
                foreach (var video in videos)
                    if (video.player != null && video.player.isActiveAndEnabled && video.player.isPaused &&
                        video.player.clip == video.clip && video.player.url == video.url) video.player.Play();
            videos.Clear();
            audio.Clear();
            inputLease?.Dispose();
            inputLease = null;
            if (chapter != null) chapter.controlGate?.ConsumeInput();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void CancelPause() => Restore(false);

        private void BuildInterface()
        {
            if (canvasRoot != null) return;
            canvasRoot = CreatePauseInterface(transform, "PostOffice Pause Menu", Resume, Quit,
                chapter.opening.timeCardFont, chapter.opening.chapterTextFont);
        }

        /// <summary>Shared presentation; each chapter keeps ownership of its pause state and controls.</summary>
        public static GameObject CreatePauseInterface(Transform parent, string name,
            UnityEngine.Events.UnityAction resume, UnityEngine.Events.UnityAction quit,
            TMP_FontAsset titleFont, TMP_FontAsset textFont)
        {
            var canvasRoot = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasRoot.transform.SetParent(parent, false);
            var canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            var scaler = canvasRoot.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = .5f;
            var shade = Rect("Shade", canvasRoot.transform, Vector2.zero, Vector2.one)
                .gameObject.AddComponent<UnityEngine.UI.Image>();
            shade.color = new Color(.025f, .035f, .04f, .78f);
            shade.raycastTarget = true;
            var title = Label("Title", canvasRoot.transform, "Paused", 48f,
                new Vector2(.25f, .62f), new Vector2(.75f, .74f), titleFont != null ? titleFont : textFont);
            title.color = new Color32(241, 232, 210, 255);
            Button(canvasRoot.transform, "Resume", .45f, textFont).onClick.AddListener(resume);
            Button(canvasRoot.transform, "Quit", .32f, textFont).onClick.AddListener(quit);
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("Pause Menu EventSystem", typeof(EventSystem),
                    typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                events.transform.SetParent(parent, false);
            }
            canvasRoot.SetActive(false);
            return canvasRoot;
        }

        private static UnityEngine.UI.Button Button(Transform parent, string caption, float y, TMP_FontAsset font)
        {
            var rect = Rect(caption, parent, new Vector2(.39f, y), new Vector2(.61f, y + .085f));
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(.09f, .11f, .12f, .98f);
            colors.highlightedColor = new Color(.24f, .23f, .20f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.35f, .30f, .22f, 1f);
            colors.disabledColor = colors.normalColor;
            colors.fadeDuration = .12f;
            button.colors = colors;
            var edge = Rect("Accent", rect, Vector2.zero, new Vector2(.012f, 1f))
                .gameObject.AddComponent<UnityEngine.UI.Image>();
            edge.color = new Color32(184, 154, 107, 255);
            edge.raycastTarget = false;
            Label("Label", rect, caption, 30f, Vector2.zero, Vector2.one, font);
            return button;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, string value, float size,
            Vector2 min, Vector2 max, TMP_FontAsset font)
        {
            var rect = Rect(name, parent, min, max);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font != null ? font : TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = S1.S1OpeningController.ChapterPromptColor;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= CancelPause;
            Restore(Application.isPlaying && gameObject.activeInHierarchy);
        }

        private void OnDestroy()
        {
            CancelPause();
            if (canvasRoot != null) Destroy(canvasRoot);
        }
    }
}
