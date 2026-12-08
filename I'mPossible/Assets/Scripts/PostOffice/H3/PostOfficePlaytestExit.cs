using System;
using ImPossible.CompactDistrict;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Temporary opt-in bridge after V05. Disable its switch to continue the normal final stamp.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficePlaytestExit : MonoBehaviour
    {
        [Header("Temporary playtest bridge (disable after the playtest)")]
        public bool enableTemporaryExit;
        public PostOfficeChapterOneController chapter;
        public PlayerControlGate controlGate;
        public string districtSceneName = "CompactDistrict_dev";

        private PostOfficeChapterOneController.PhaseTicket exitTicket;
        private PlayerControlGate.Lease inputLease;
        private GameObject endCard;
        private TextMeshProUGUI description;
        private UnityEngine.UI.Button continueButton;
        private bool waiting;
        private bool loading;

        public bool IsWaiting => waiting;
        public bool IsLoading => loading;

        private void OnEnable()
        {
            if (chapter == null || controlGate == null)
            {
                Debug.LogError("PostOfficePlaytestExit requires the existing chapter and control gate.", this);
                enabled = false;
                return;
            }
            chapter.PlaytestExitRequested += TryShow;
            chapter.ChapterCancelled += Cancel;
            chapter.PhaseEntered += PhaseEntered;
        }

        private void OnDisable()
        {
            if (chapter != null)
            {
                chapter.PlaytestExitRequested -= TryShow;
                chapter.ChapterCancelled -= Cancel;
                chapter.PhaseEntered -= PhaseEntered;
            }
            Hide();
        }

        private void OnDestroy()
        {
            if (endCard != null) Destroy(endCard);
        }

        private void Update()
        {
            if (!waiting || loading) return;
            if (chapter == null || !chapter.IsCurrent(exitTicket)) { Hide(); return; }
            if (!enableTemporaryExit)
            {
                var completed = exitTicket;
                Hide();
                chapter.TryCompletePhase(completed);
            }
        }

        private bool TryShow(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (!enableTemporaryExit || !isActiveAndEnabled || !chapter.IsCurrent(ticket) ||
                ticket.Phase != PostOfficeChapterPhase.V05)
                return false;
            if (waiting && chapter.IsCurrent(exitTicket)) return true;

            EnsureCard();
            exitTicket = ticket;
            waiting = true;
            loading = false;
            description.text = "You can now explore the street and try the deliveries.";
            continueButton.interactable = true;
            endCard.SetActive(true);
            inputLease = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
            controlGate.ConsumeInput();
            return true;
        }

        /// <summary>Button callback; generation and waiting checks reject stale or duplicate requests.</summary>
        public void ContinueToStreet()
        {
            if (!waiting || loading || !enableTemporaryExit || chapter == null || !chapter.IsCurrent(exitTicket)) return;
            if (string.IsNullOrWhiteSpace(districtSceneName) || !Application.CanStreamedLevelBeLoaded(districtSceneName))
            {
                description.text = "The street demo is unavailable. Please ask the playtest host, then try again.";
                return;
            }

            loading = true;
            continueButton.interactable = false;
            controlGate.ConsumeInput();
            try
            {
                // This existing public handoff also works in a non-development Player;
                // the district's Editor-only standalone restart is not a prerequisite.
                DistrictDeliverySession.EnterFromS06();
                SceneManager.LoadScene(districtSceneName, LoadSceneMode.Single);
            }
            catch (Exception exception)
            {
                loading = false;
                continueButton.interactable = true;
                description.text = "The street demo could not load. Please try again.";
                Debug.LogWarning("Temporary street demo load failed: " + exception.Message, this);
            }
        }

        private void Cancel(int generation) => Hide();

        private void PhaseEntered(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (waiting && !chapter.IsCurrent(exitTicket)) Hide();
        }

        private void Hide()
        {
            waiting = false;
            loading = false;
            if (endCard != null) endCard.SetActive(false);
            inputLease?.Dispose();
            inputLease = null;
        }

        private void EnsureCard()
        {
            if (endCard != null) return;
            endCard = new GameObject("Playtest End Card", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            endCard.transform.SetParent(transform, false);
            var canvas = endCard.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = endCard.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = .5f;

            var background = new GameObject("Backdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            background.transform.SetParent(endCard.transform, false);
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = backgroundRect.offsetMax = Vector2.zero;
            background.GetComponent<UnityEngine.UI.Image>().color = new Color(.055f, .075f, .09f, 1f);

            CreateText("Title", endCard.transform, "Post office demo complete", new Vector2(0f, 95f),
                new Vector2(1040f, 90f), 38f, new Color(1f, .87f, .64f));
            description = CreateText("Description", endCard.transform, "", new Vector2(0f, 10f),
                new Vector2(960f, 100f), 24f, new Color(.9f, .91f, .92f));

            var buttonObject = new GameObject("Continue to Street", typeof(RectTransform),
                typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            buttonObject.transform.SetParent(endCard.transform, false);
            var buttonRect = (RectTransform)buttonObject.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = new Vector2(.5f, .5f);
            buttonRect.anchoredPosition = new Vector2(0f, -110f);
            buttonRect.sizeDelta = new Vector2(470f, 64f);
            var image = buttonObject.GetComponent<UnityEngine.UI.Image>();
            image.color = new Color(1f, .83f, .55f);
            continueButton = buttonObject.GetComponent<UnityEngine.UI.Button>();
            continueButton.targetGraphic = image;
            continueButton.onClick.AddListener(ContinueToStreet);
            var label = CreateText("Label", buttonObject.transform, "Continue to the street demo", Vector2.zero,
                new Vector2(450f, 60f), 23f, new Color(.08f, .1f, .12f));
            label.textWrappingMode = TextWrappingModes.NoWrap;
            endCard.SetActive(false);
        }

        private TextMeshProUGUI CreateText(string name, Transform parent, string value, Vector2 position,
            Vector2 size, float fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = chapter.opening != null && chapter.opening.chapterTextFont != null
                ? chapter.opening.chapterTextFont
                : chapter.opening != null && chapter.opening.videoFont != null
                    ? chapter.opening.videoFont : TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.color = color;
            if (chapter.opening != null && chapter.opening.chapterTextFont != null)
            {
                text.fontSize = S1OpeningController.ChapterUISize(fontSize);
                text.color = S1OpeningController.ChapterUIForeground(color);
            }
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }
    }
}
