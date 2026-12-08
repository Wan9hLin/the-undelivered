using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H5;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ImPossible.PostOffice.Common
{
    /// <summary>Owns the ordinary PostOffice entry and the completed S10 return, never an arrival run.</summary>
    [DefaultExecutionOrder(-130)]
    [DisallowMultipleComponent]
    public sealed class PostOfficeStartMenu : MonoBehaviour
    {
        public PostOfficeChapterOneController chapter;
        public PostOfficeS10Controller epilogue;
        public Texture2D background;
        [Min(0f)] public float thankYouHoldSeconds = 3f;

        private SharedGameSession session;
        private PlayerControlGate.Lease inputLease;
        private GameObject canvasRoot;
        private RectTransform canvasRect;
        private UnityEngine.UI.RawImage backgroundImage;
        private UnityEngine.UI.Button playButton, quitButton;
        private bool startupPrepared, showing;
        private int returnGeneration = -1;
        private float returnElapsed;
        private S1OpeningController Opening => chapter != null ? chapter.opening : null;
        public bool IsShowing => showing;
        public float ReturnElapsed => returnElapsed;

        /// <summary>Called by the chapter before S01 Awake, after formal S10 arrival selection.</summary>
        public bool TryPrepareStartup(PostOfficeChapterOneController owner)
        {
            // Called before these components' Awake / OnEnable; isActiveAndEnabled is not ready yet.
            if (!enabled || !gameObject.activeInHierarchy || owner == null || owner.opening == null ||
                !owner.opening.enabled || !owner.opening.gameObject.activeInHierarchy || background == null) return false;
            chapter = owner;
            startupPrepared = owner.opening.RequestExternalDeskStart();
            return startupPrepared;
        }

        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += Hide;
        }

        private void Start()
        {
            if (startupPrepared && Opening != null && Opening.ExternalDeskStartPrepared) Show();
        }

        private void Update()
        {
            if (showing || epilogue == null || epilogue.endingPresentation == null) return;
            var ending = epilogue.endingPresentation;
            if (!ending.IsThankYouFullyVisible || session == null || epilogue.Generation != session.RunGeneration)
            {
                returnGeneration = -1;
                returnElapsed = 0f;
                return;
            }
            if (epilogue.IsPresentationPaused) return;
            if (returnGeneration != session.RunGeneration)
            {
                returnGeneration = session.RunGeneration;
                returnElapsed = 0f;
                return;
            }
            returnElapsed += Time.deltaTime;
            if (returnElapsed >= Mathf.Max(0f, thankYouHoldSeconds)) Show();
        }

        private void Show()
        {
            if (showing || Opening == null || chapter.controlGate == null) return;
            BuildInterface();
            showing = true;
            canvasRoot.SetActive(true);
            // Put the opaque menu in front before retiring the ending's full-screen cover.
            epilogue?.endingPresentation?.DismissCompletedPresentation();
            epilogue?.Cancel();
            chapter.CancelChapter();
            Opening.PrepareForStartMenu();
            inputLease = chapter.controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
            chapter.controlGate.ConsumeInput();
            playButton.interactable = quitButton.interactable = true;
            returnGeneration = -1;
            returnElapsed = 0f;
            FitBackground();
            StopSceneAudio();
        }

        public void Play()
        {
            if (!showing || Opening == null || !Opening.isActiveAndEnabled || Time.timeScale <= 0f ||
                chapter.controlGate.HasBlockingOwnerExcept(inputLease, ControlChannels.All)) return;
            playButton.interactable = quitButton.interactable = false;
            chapter.controlGate.ConsumeInput();
            Hide();
            Opening.NewGame();
        }

        public void Quit()
        {
            if (!showing || Time.timeScale <= 0f ||
                chapter.controlGate.HasBlockingOwnerExcept(inputLease, ControlChannels.All)) return;
            playButton.interactable = quitButton.interactable = false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Hide()
        {
            showing = startupPrepared = false;
            returnGeneration = -1;
            returnElapsed = 0f;
            if (canvasRoot != null) canvasRoot.SetActive(false);
            inputLease?.Dispose();
            inputLease = null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void LateUpdate()
        {
            if (!showing) return;
            FitBackground();
            // Retired sources must not resume a loop while the player is still choosing Play.
            StopSceneAudio();
        }

        private void StopSceneAudio()
        {
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (source.gameObject.scene == gameObject.scene && source.isPlaying) source.Stop();
        }

        private void FitBackground()
        {
            if (backgroundImage == null || background == null || canvasRect.rect.height <= 0f) return;
            float view = canvasRect.rect.width / canvasRect.rect.height;
            float image = (float)background.width / background.height;
            float width = Mathf.Min(1f, view / image), height = Mathf.Min(1f, image / view);
            backgroundImage.uvRect = new Rect((1f - width) * .5f, (1f - height) * .5f, width, height);
        }

        private void BuildInterface()
        {
            if (canvasRoot != null) return;
            if (EventSystem.current == null)
            {
                var events = new GameObject("PostOffice EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            canvasRoot = new GameObject("PostOffice Start Menu", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            canvasRect = canvasRoot.GetComponent<RectTransform>();
            var canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var scaler = canvasRoot.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = .5f;

            var backdrop = Rect("Office", canvasRoot.transform, Vector2.zero, Vector2.one);
            backgroundImage = backdrop.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            backgroundImage.texture = background;
            backgroundImage.raycastTarget = false;
            var shade = Rect("Shade", canvasRoot.transform, Vector2.zero, Vector2.one)
                .gameObject.AddComponent<UnityEngine.UI.Image>();
            shade.color = new Color(.025f, .035f, .04f, .32f);
            shade.raycastTarget = true;

            var title = Label("Title", canvasRoot.transform, "I'mPossible", 58f,
                new Vector2(.075f, .67f), new Vector2(.62f, .83f));
            if (Opening.timeCardFont != null) title.font = Opening.timeCardFont;
            title.color = new Color32(241, 232, 210, 255);
            var subtitle = Label("Subtitle", canvasRoot.transform, "THE UNDELIVERED", 18f,
                new Vector2(.08f, .665f), new Vector2(.55f, .715f));
            subtitle.characterSpacing = 6f;
            subtitle.color = new Color32(205, 196, 174, 255);
            var rule = Rect("Rule", canvasRoot.transform, new Vector2(.08f, .59f), new Vector2(.30f, .592f))
                .gameObject.AddComponent<UnityEngine.UI.Image>();
            rule.color = new Color32(184, 154, 107, 210);
            rule.raycastTarget = false;

            playButton = Button("Play", .32f);
            quitButton = Button("Quit", .20f);
            playButton.onClick.AddListener(Play);
            quitButton.onClick.AddListener(Quit);
        }

        private UnityEngine.UI.Button Button(string caption, float y)
        {
            var rect = Rect(caption, canvasRoot.transform, new Vector2(.08f, y), new Vector2(.30f, y + .085f));
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = Color.white;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(.09f, .11f, .12f, .92f);
            colors.highlightedColor = new Color(.24f, .23f, .20f, .98f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.35f, .30f, .22f, 1f);
            colors.disabledColor = colors.normalColor;
            colors.fadeDuration = .12f;
            button.colors = colors;
            var edge = Rect("Accent", rect, Vector2.zero, new Vector2(.012f, 1f))
                .gameObject.AddComponent<UnityEngine.UI.Image>();
            edge.color = new Color32(184, 154, 107, 255);
            edge.raycastTarget = false;
            var label = Label("Label", rect, caption, 30f, Vector2.zero, Vector2.one);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private TextMeshProUGUI Label(string name, Transform parent, string value, float size, Vector2 min, Vector2 max)
        {
            var rect = Rect(name, parent, min, max);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Opening.chapterTextFont != null ? Opening.chapterTextFont : TMP_Settings.defaultFontAsset;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.color = S1OpeningController.ChapterPromptColor;
            text.alignment = TextAlignmentOptions.MidlineLeft;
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
            if (session != null) session.RunResetting -= Hide;
            Hide();
        }

        private void OnDestroy()
        {
            if (canvasRoot != null) Destroy(canvasRoot);
        }
    }
}
