using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H4;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ImPossible.PostOffice.S1
{
    /// <summary>Temporary mouse-only development control for the office's video slots.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeDevelopmentVideoSkip : MonoBehaviour
    {
        public bool enableDevelopmentSkip = true;
        public S1OpeningController opening;
        public PostOfficeChapterOneController chapter;
        public PostOfficeS05V06Bridge chapterTwo;
        public PlayerControlGate controlGate;
        private SharedGameSession session;
        private GameObject overlay;
        private UnityEngine.UI.Button button;
        private PlayerControlGate.Lease cursorLease;
        private string visibleVideo;
        private bool openingVideo, chapterTwoVideo;
        private int boundGeneration = -1, revision, armedRevision = -1;
        private PostOfficeChapterOneController.PhaseTicket ticket;
        public bool IsVisible => overlay != null && overlay.activeSelf;
        public string VisibleVideo => IsVisible ? visibleVideo : null;

        public static bool SupportedBuild
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return true;
#else
                return false;
#endif
            }
        }

        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += Hide;
            if (chapter != null) chapter.ChapterCancelled += OnChapterCancelled;
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= Hide;
            if (chapter != null) chapter.ChapterCancelled -= OnChapterCancelled;
            Hide();
        }

        private void OnDestroy() { if (overlay != null) Destroy(overlay); }

        private void LateUpdate()
        {
            if (!SupportedBuild || !enableDevelopmentSkip || Time.timeScale <= 0f || controlGate == null ||
                chapter != null && chapter.Phase == PostOfficeChapterPhase.Cancelled)
            { Hide(); return; }
            string id = opening != null ? opening.DevelopmentVideoId : null;
            bool isOpening = !string.IsNullOrEmpty(id);
            string chapterTwoId = !isOpening && chapterTwo != null ? chapterTwo.DevelopmentVideoId : null;
            bool isChapterTwo = !string.IsNullOrEmpty(chapterTwoId);
            if (isChapterTwo) id = chapterTwoId;
            if (!isOpening && !isChapterTwo && chapter != null && chapter.IsActive && chapter.sequencePresenter != null &&
                chapter.sequencePresenter.IsPlaying) id = ChapterVideo(chapter.Phase);
            if (string.IsNullOrEmpty(id)) { Hide(); return; }
            bool changed = visibleVideo != id || openingVideo != isOpening || chapterTwoVideo != isChapterTwo ||
                boundGeneration != session.RunGeneration || !isOpening && !isChapterTwo && !chapter.IsCurrent(ticket);
            if (changed)
            {
                revision++; armedRevision = -1;
                visibleVideo = id; openingVideo = isOpening; chapterTwoVideo = isChapterTwo; boundGeneration = session.RunGeneration;
                if (!isOpening && !isChapterTwo) ticket = chapter.CurrentTicket;
            }
            EnsureButton();
            overlay.SetActive(true);
            button.interactable = true;
            if (cursorLease == null) cursorLease = controlGate.Acquire(ControlChannels.None, SharedCursorPolicy.Free);
        }

        private static string ChapterVideo(PostOfficeChapterPhase phase)
        {
            switch (phase)
            {
                case PostOfficeChapterPhase.V02: return "V02";
                case PostOfficeChapterPhase.V03Follow: return "V03";
                case PostOfficeChapterPhase.V04Dinner: return "V04";
                case PostOfficeChapterPhase.V05: return "V05";
                default: return null;
            }
        }

        private void Click()
        {
            if (!SupportedBuild || !enableDevelopmentSkip || !IsVisible || !button.interactable ||
                armedRevision != revision || session.RunGeneration != boundGeneration || Time.timeScale <= 0f) return;
            bool isOpening = openingVideo;
            bool isChapterTwo = chapterTwoVideo;
            string id = visibleVideo;
            var expected = ticket;
            if (isOpening ? opening == null || opening.DevelopmentVideoId != id : isChapterTwo ?
                chapterTwo == null || chapterTwo.DevelopmentVideoId != id :
                chapter == null || !chapter.IsCurrent(expected) || !chapter.sequencePresenter.IsPlaying) return;
            button.interactable = false;
            controlGate.ConsumeInput();
            Hide();
            if (isOpening) opening.TrySkipDevelopmentVideo();
            else if (isChapterTwo) chapterTwo.TrySkipDevelopmentVideo();
            else
            {
                var finale = chapter.GetComponent<PostOfficeFinaleController>();
                var videos = chapter.GetComponent<PostOfficeChapterVideoController>();
                bool handled = expected.Phase == PostOfficeChapterPhase.V05 && finale != null && finale.TrySkipDevelopmentVideo();
                if (!handled && (expected.Phase == PostOfficeChapterPhase.V03Follow || expected.Phase == PostOfficeChapterPhase.V04Dinner))
                    handled = videos != null && videos.TrySkipDevelopmentVideo();
                if (!handled)
                    chapter.sequencePresenter.AdvanceClock(3600f);
            }
        }

        private void Hide()
        {
            if (visibleVideo != null) revision++;
            visibleVideo = null; boundGeneration = -1; armedRevision = -1;
            if (overlay != null) overlay.SetActive(false);
            cursorLease?.Dispose(); cursorLease = null;
        }

        private void OnChapterCancelled(int generation) => Hide();

        private void EnsureButton()
        {
            if (overlay != null) return;
            overlay = new GameObject("Development Video Skip", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 6000;
            var scaler = overlay.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f); scaler.matchWidthOrHeight = .5f;
            var go = new GameObject("Skip Video Button", typeof(RectTransform), typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Button), typeof(EventTrigger));
            go.transform.SetParent(overlay.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-20f, -20f); rect.sizeDelta = new Vector2(220f, 48f);
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = new Color(.045f, .065f, .08f, .95f);
            button = go.GetComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            button.onClick.AddListener(Click);
            var trigger = go.GetComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(data =>
            {
                if (data is PointerEventData pointer && pointer.button == PointerEventData.InputButton.Left)
                    armedRevision = revision;
            });
            trigger.triggers.Add(down);
            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(go.transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(10f, 0f); labelRect.offsetMax = new Vector2(-10f, 0f);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.font = opening != null && opening.chapterTextFont != null ? opening.chapterTextFont
                : opening != null && opening.videoFont != null ? opening.videoFont : TMP_Settings.defaultFontAsset;
            text.fontSize = 22f; text.color = new Color(1f, .87f, .62f);
            if (opening != null && opening.chapterTextFont != null)
            {
                text.fontSize = S1OpeningController.ChapterUISize(22f);
                text.color = S1OpeningController.ChapterUIForeground(text.color);
            }
            text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.NoWrap;
            text.text = "Skip video (DEV)"; text.raycastTarget = false;
        }
    }
}
