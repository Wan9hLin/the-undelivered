using ImPossible.Localization;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Optional Friday reading. The week controller alone owns time and progression.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class PostOfficeS04PhoneMessage : MonoBehaviour
    {
        public enum PhoneState { Hidden, Waiting, Notifying, Lifting, Reading, Returning, Closed }
        public PostOfficeChapterOneController chapter;
        public PostOfficeWeekController week;
        public PlayerControlGate controlGate;
        public Camera viewCamera;
        public Transform phone;
        public BoxCollider hotspot;
        public GameObject readingOverlay, messageCard;
        public CanvasGroup readingInteraction;
        public TMP_Text messageText, notificationText;
        public UnityEngine.UI.Button closeButton, outsideButton;
        [Min(.05f)] public float pickupSeconds = .3f, returnSeconds = .25f;
        [Min(.15f)] public float inspectionDistance = .48f;
        [Min(.1f)] public float inspectionScale = 2.4f;
        public Vector2 vibrationMetres = new Vector2(.006f, .004f);

        private const string MessageKey = "DLG_S04_VM";
        private const string Notification = "New message from Emilia.";
        private const ControlChannels InspectionChannels = ControlChannels.Look | ControlChannels.Interact;
        private PostOfficeChapterOneController.PhaseTicket ticket;
        private PlayerControlGate.Lease inspectionLease;
        private Collider seatedChairCollision;
        private Vector3 homePosition, homeScale, fromPosition, toPosition, fromScale, toScale;
        private Quaternion homeRotation, fromRotation, toRotation;
        private Color notificationColor;
        private float motionElapsed, vibrationElapsed;
        private int readingFrame;
        private readonly LeftDragGesture phoneGesture = new LeftDragGesture();
        private bool captured, notified, consumed, closePointerReleased;
        [SerializeField] private PhoneState state;

        private bool reviewing;
        private PostOfficeChapterOneController.PhaseTicket reviewTicket;
        private Vector3 reviewRestPosition, reviewRestScale;
        private Quaternion reviewRestRotation;
        private string reviewBody;
        private System.Action reviewShown, reviewReturned;
        private PostOfficePhoneReadingView readingView;

        public PhoneState State => state;
        public bool IsVibrating => IsCurrentWeek && !week.Closing &&
            (state == PhoneState.Waiting || state == PhoneState.Notifying) &&
            week.Elapsed >= week.timeline.Event("VIBRATION").start;
        public event System.Action PickedUp;
        public bool WasClosed => consumed;
        public bool HasNotification => IsCurrentWeek && state == PhoneState.Notifying;
        private bool IsCurrentWeek => isActiveAndEnabled && week != null && week.isActiveAndEnabled &&
            chapter != null && chapter.IsCurrent(ticket) && ticket.Phase == PostOfficeChapterPhase.S04Week;
        private bool IsCurrentReview => reviewing && CanReview(reviewTicket);
        private ControlChannels BlockingChannels => reviewing ? ControlChannels.All : ControlChannels.Interact;
        private bool InputAvailable => (reviewing ? IsCurrentReview : IsCurrentWeek && !week.Closing &&
            (state != PhoneState.Notifying || week.opening.CanUseDeskPhone)) &&
            Time.timeScale > 0f && !controlGate.InputConsumed &&
            !controlGate.HasBlockingOwnerExcept(inspectionLease, BlockingChannels);
        private bool CardShown => readingOverlay.activeInHierarchy &&
            (readingView == null || readingView.cardGroup == null || readingView.cardGroup.alpha >= 1f);
        private Vector3 RestWorldPosition => reviewing ? reviewRestPosition :
            phone.parent != null ? phone.parent.TransformPoint(homePosition) : homePosition;
        private Quaternion RestWorldRotation => reviewing ? reviewRestRotation :
            phone.parent != null ? phone.parent.rotation * homeRotation : homeRotation;
        private Vector3 RestScale => reviewing ? reviewRestScale : homeScale;

        private bool CanReview(PostOfficeChapterOneController.PhaseTicket value) =>
            isActiveAndEnabled && captured && week != null && !week.isActiveAndEnabled &&
            chapter != null && value.Phase == PostOfficeChapterPhase.S04Week && chapter.IsCurrent(value);

        private void Awake()
        {
            if (chapter == null || week == null || controlGate == null || viewCamera == null || phone == null ||
                hotspot == null || readingOverlay == null || messageCard == null || readingInteraction == null ||
                messageText == null || notificationText == null || closeButton == null || outsideButton == null)
            {
                Debug.LogError("S04 phone needs its week, phone/hotspot, camera and independent reading UI.", this);
                enabled = false;
                return;
            }
            homePosition = phone.localPosition; homeRotation = phone.localRotation; homeScale = phone.localScale;
            readingView = readingOverlay.GetComponent<PostOfficePhoneReadingView>();
            var choice = chapter.GetComponent<PostOfficeS02Choice>();
            seatedChairCollision = choice != null ? choice.chairCollider : null;
            notificationText.font = chapter.opening != null && chapter.opening.chapterTextFont != null
                ? chapter.opening.chapterTextFont : TMP_Settings.defaultFontAsset;
            chapter.opening?.ApplyChapterPromptStyle(notificationText);
            notificationColor = notificationText.color;
            captured = true;
            ResetPresentation();
        }

        private void OnEnable()
        {
            if (chapter == null) return;
            chapter.PhaseEntered += Enter;
            chapter.ChapterCancelled += Cancel;
            LocalizationManager.LanguageChanged += RefreshLanguage;
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (outsideButton != null) outsideButton.onClick.AddListener(Close);
        }

        private void Start() { if (chapter != null && chapter.IsActive) Enter(chapter.CurrentTicket); }

        private void OnDisable()
        {
            if (chapter != null) { chapter.PhaseEntered -= Enter; chapter.ChapterCancelled -= Cancel; }
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (outsideButton != null) outsideButton.onClick.RemoveListener(Close);
            ResetPresentation();
        }

        private void Enter(PostOfficeChapterOneController.PhaseTicket next)
        {
            if (!chapter.IsCurrent(next)) return;
            ResetPresentation();
            ticket = next;
            if (next.Phase != PostOfficeChapterPhase.S04Week) return;
            state = PhoneState.Waiting;
            phone.gameObject.SetActive(true);
        }

        private void Cancel(int generation) => ResetPresentation();

        internal bool TryOpenReviewMessage(PostOfficeChapterOneController.PhaseTicket reviewTicket,
            Vector3 restPosition, string body, System.Action onShown, System.Action onReturned)
        {
            if (reviewing || state != PhoneState.Hidden || !CanReview(reviewTicket) || Time.timeScale <= 0f ||
                !phone.gameObject.activeInHierarchy || controlGate.InputConsumed ||
                !controlGate.Allows(ControlChannels.All)) return false;

            reviewing = true;
            this.reviewTicket = reviewTicket;
            reviewRestPosition = restPosition;
            reviewRestRotation = phone.rotation;
            reviewRestScale = phone.localScale;
            reviewBody = body;
            reviewShown = onShown;
            reviewReturned = onReturned;
            Open();
            return true;
        }

        internal void CancelReviewMessage()
        {
            if (reviewing) ResetPresentation();
        }

        /// <summary>The timeline's Friday message window only makes the message available.</summary>
        public void AdvanceWeek(float seconds)
        {
            if (!IsCurrentWeek || week.Closing || notified || consumed ||
                !week.timeline.Event("VOICEMAIL").Contains(seconds)) return;
            notified = true;
            state = PhoneState.Notifying;
            hotspot.enabled = true;
            RefreshLabels();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) phoneGesture.Reset();
        }

        private void Update()
        {
            if (reviewing)
            {
                if (!IsCurrentReview) CancelReviewMessage();
                return;
            }

            if (!IsCurrentWeek)
            {
                if (state != PhoneState.Hidden) ResetPresentation();
                return;
            }
            var mouse = Mouse.current;
            bool allowed = state == PhoneState.Notifying && InputAvailable && Application.isFocused;
            bool overWorld = allowed && mouse != null &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            bool pressedPhone = overWorld && mouse.leftButton.wasPressedThisFrame &&
                PointsAtPhone(mouse.position.ReadValue());
            phoneGesture.Sample(mouse, allowed, pressedPhone);
            if (phoneGesture.ClickReleased && overWorld && PointsAtPhone(mouse.position.ReadValue())) Open();
        }

        private bool PointsAtPhone(Vector2 point)
        {
            var ray = viewCamera.ScreenPointToRay(point);
            if (!hotspot.enabled || !hotspot.Raycast(ray, out var phoneHit, 5f)) return false;
            foreach (var hit in Physics.RaycastAll(ray, phoneHit.distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider != null && hit.collider != seatedChairCollision &&
                    !hit.collider.transform.IsChildOf(phone)) return false;
            return true;
        }

        private void Open()
        {
            if (!reviewing) week.opening.SetAutomaticWorkPausedForPhone(true);
            inspectionLease = controlGate.Acquire(reviewing ? ControlChannels.All : InspectionChannels,
                SharedCursorPolicy.Free);
            controlGate.ConsumeInput();
            hotspot.enabled = false;
            notificationText.gameObject.SetActive(false);
            var cameraTransform = viewCamera.transform;
            BeginMotion(PhoneState.Lifting, cameraTransform.position + cameraTransform.forward * inspectionDistance,
                Quaternion.LookRotation(-cameraTransform.up, -cameraTransform.forward), RestScale * inspectionScale);
            if (!reviewing) PickedUp?.Invoke();
        }

        private void BeginMotion(PhoneState next, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            fromPosition = phone.position; fromRotation = phone.rotation; fromScale = phone.localScale;
            toPosition = position; toRotation = rotation; toScale = scale;
            motionElapsed = 0f;
            state = next;
        }

        private void LateUpdate()
        {
            if (reviewing ? !IsCurrentReview || state == PhoneState.Closed : !IsCurrentWeek) return;
            Vector3 position; Quaternion rotation;
            bool moving = state == PhoneState.Lifting || state == PhoneState.Returning;
            if (moving)
            {
                // The automatic week director owns Look throughout. Review locks the whole desk while reading.
                if (Time.timeScale > 0f && !controlGate.HasBlockingOwnerExcept(inspectionLease, BlockingChannels))
                    motionElapsed += Time.deltaTime;
                float duration = Mathf.Max(.05f, state == PhoneState.Lifting ? pickupSeconds : returnSeconds);
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(motionElapsed / duration));
                position = Vector3.Lerp(fromPosition, toPosition, blend);
                rotation = Quaternion.Slerp(fromRotation, toRotation, blend);
                phone.localScale = Vector3.Lerp(fromScale, toScale, blend);
                if (blend >= 1f)
                {
                    if (state == PhoneState.Returning)
                    {
                        RestoreHome();
                        state = PhoneState.Closed;
                        if (!reviewing) week.opening.SetAutomaticWorkPausedForPhone(false);
                        ReleaseInspection();
                        var onReturned = reviewReturned;
                        reviewReturned = null;
                        onReturned?.Invoke();
                        return;
                    }
                    state = PhoneState.Reading;
                    readingFrame = Time.frameCount;
                    closePointerReleased = false;
                    messageCard.SetActive(true);
                    readingOverlay.SetActive(true);
                    RefreshLabels();
                }
            }
            else if (state == PhoneState.Reading)
            { position = toPosition; rotation = toRotation; }
            else
            {
                position = RestWorldPosition;
                rotation = RestWorldRotation;
                phone.localScale = RestScale;
            }
            bool vibrating = IsVibrating;
            if (vibrating && Time.timeScale > 0f) vibrationElapsed += Time.deltaTime;
            if (vibrating)
                position += new Vector3(Mathf.Sin(vibrationElapsed * 70f) * vibrationMetres.x, 0f,
                    Mathf.Sin(vibrationElapsed * 91f) * vibrationMetres.y);
            phone.SetPositionAndRotation(position, rotation);

            if (state == PhoneState.Reading && Time.frameCount > readingFrame &&
                (Mouse.current == null || !Mouse.current.leftButton.isPressed)) closePointerReleased = true;
            bool mayClose = state == PhoneState.Reading && closePointerReleased && InputAvailable &&
                (!reviewing || CardShown);
            readingInteraction.interactable = mayClose;
            closeButton.interactable = outsideButton.interactable = mayClose;
            // A reading card may be above the cover in the UI hierarchy; fade it with the exit.
            float visibility = !reviewing && week.Closing ? 1f - week.exitCover.color.a : 1f;
            readingInteraction.alpha = visibility;
            var color = notificationColor; color.a *= visibility;
            notificationText.color = color;

            if (reviewing && state == PhoneState.Reading && InputAvailable && CardShown)
            {
                var onShown = reviewShown;
                reviewShown = null;
                onShown?.Invoke();
            }
        }

        private void Close()
        {
            if (state != PhoneState.Reading || !closePointerReleased || !InputAvailable ||
                (reviewing && !CardShown)) return;
            consumed = true;
            readingOverlay.SetActive(false);
            messageText.text = "";
            notificationText.gameObject.SetActive(false);
            controlGate.ConsumeInput();
            BeginMotion(PhoneState.Returning, RestWorldPosition, RestWorldRotation, RestScale);
        }

        private void RefreshLanguage(string language) => RefreshLabels();
        private void RefreshLabels()
        {
            bool notice = IsCurrentWeek && state == PhoneState.Notifying && !consumed;
            notificationText.text = notice ? Notification : "";
            notificationText.gameObject.SetActive(notice);
            messageText.text = state == PhoneState.Reading
                ? (reviewing ? reviewBody : LocalizationManager.Get(MessageKey)) : "";
        }

        private void RestoreHome()
        {
            if (!captured || phone == null) return;
            if (reviewing)
            {
                phone.SetPositionAndRotation(reviewRestPosition, reviewRestRotation);
                phone.localScale = reviewRestScale;
                return;
            }
            phone.localPosition = homePosition; phone.localRotation = homeRotation; phone.localScale = homeScale;
        }

        private void ReleaseInspection()
        {
            if (inspectionLease == null) return;
            inspectionLease.Dispose(); inspectionLease = null;
            controlGate.ConsumeInput();
        }

        public void ResetPresentation()
        {
            phoneGesture.Reset();
            if (!reviewing) week?.opening?.SetAutomaticWorkPausedForPhone(false);
            ReleaseInspection();
            RestoreHome();
            if (!reviewing && phone != null) phone.gameObject.SetActive(false);
            if (hotspot != null) hotspot.enabled = false;
            if (readingOverlay != null) readingOverlay.SetActive(false);
            if (readingInteraction != null) { readingInteraction.interactable = false; readingInteraction.alpha = 1f; }
            if (messageText != null) messageText.text = "";
            if (notificationText != null)
            {
                notificationText.text = ""; notificationText.gameObject.SetActive(false);
                if (captured) notificationText.color = notificationColor;
            }
            notified = consumed = closePointerReleased = false;
            motionElapsed = vibrationElapsed = 0f;
            reviewing = false;
            reviewTicket = default;
            reviewBody = null;
            reviewShown = reviewReturned = null;
            state = PhoneState.Hidden;
        }
    }
}
