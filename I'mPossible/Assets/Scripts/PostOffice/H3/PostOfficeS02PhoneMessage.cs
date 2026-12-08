using ImPossible.Localization;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Optional S02 message inspection; never owns the chapter clock or S04's phone.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class PostOfficeS02PhoneMessage : MonoBehaviour
    {
        public enum PhoneState { Hidden, Waiting, Notifying, Lifting, Reading, Returning, Closed }
        public PostOfficeChapterOneController chapter;
        public PostOfficeS02Controller s02;
        public PlayerControlGate controlGate;
        public Camera viewCamera;
        public Transform phone;
        public BoxCollider hotspot;
        public GameObject readingOverlay;
        public CanvasGroup readingInteraction;
        public TMP_Text messageText, notificationText;
        public UnityEngine.UI.Button closeButton, outsideButton;
        [Min(.05f)] public float pickupSeconds = .3f, returnSeconds = .25f;
        [Min(.15f)] public float inspectionDistance = .48f;
        [Min(.1f)] public float inspectionScale = 2.4f;
        [Min(0f)] public float vibrationMetres = .003f;

        private const string NotificationText = "New message from Emilia.";
        private const string MessageKey = "OST_S02_MSG";
        private PostOfficeChapterOneController.PhaseTicket ticket;
        private PlayerControlGate.Lease lookLease;
        private Collider seatedChairCollision;
        private Vector3 homeLocalPosition, homeLocalScale;
        private Quaternion homeLocalRotation;
        private Vector3 fromPosition, toPosition, fromScale, toScale, basePosition;
        private Quaternion fromRotation, toRotation, baseRotation;
        private float motionElapsed;
        private float vibrationElapsed;
        private int readingFrame;
        private readonly LeftDragGesture phoneGesture = new LeftDragGesture();
        private bool notified, consumed, closePointerReleased, captured;
        private bool retainingForVideo;
        private PostOfficeChapterVideoController chapterVideos;
        [SerializeField] private PhoneState state;

        public PhoneState State => state;
        public bool IsVibrating => IsCurrentStay && state == PhoneState.Notifying;
        public event System.Action PickedUp;
        public bool HasNotification => notified && !consumed && IsCurrentStay;
        public bool WasClosed => consumed;
        private bool IsCurrentStay => isActiveAndEnabled && chapter != null && chapter.IsCurrent(ticket) &&
            ticket.Phase == PostOfficeChapterPhase.S02Stay;
        private bool InputAvailable => IsCurrentStay && Time.timeScale > 0f && s02.CanUseStayPhoneInput &&
            !controlGate.HasBlockingOwnerExcept(lookLease, ControlChannels.Look);

        private void Awake()
        {
            if (chapter == null || s02 == null || controlGate == null || viewCamera == null || phone == null ||
                hotspot == null || readingOverlay == null || readingInteraction == null || messageText == null ||
                notificationText == null || closeButton == null || outsideButton == null)
            {
                Debug.LogError("S02 phone needs its chapter, desk controller, camera, phone/hotspot and message UI references.", this);
                enabled = false;
                return;
            }
            homeLocalPosition = phone.localPosition;
            var choice = chapter.GetComponent<PostOfficeS02Choice>();
            seatedChairCollision = choice != null ? choice.chairCollider : null;
            homeLocalRotation = phone.localRotation;
            homeLocalScale = phone.localScale;
            captured = true;
            // Use the same chapter font as S01's letter tutorial.
            notificationText.font = chapter.opening != null && chapter.opening.chapterTextFont != null
                ? chapter.opening.chapterTextFont : TMP_Settings.defaultFontAsset;
            chapter.opening?.ApplyChapterPromptStyle(notificationText);
            ResetOwned();
        }

        private void OnEnable()
        {
            if (chapter == null) return;
            chapter.PhaseEntered += Enter;
            chapter.ChapterCancelled += Cancel;
            chapterVideos = chapter.GetComponent<PostOfficeChapterVideoController>();
            if (chapterVideos != null) chapterVideos.OfficePresentationReleased += ReleaseForVideo;
            LocalizationManager.LanguageChanged += RefreshLanguage;
            if (closeButton != null) closeButton.onClick.AddListener(CloseFromButton);
            if (outsideButton != null) outsideButton.onClick.AddListener(CloseFromOutside);
        }

        private void Start() { if (chapter != null && chapter.IsActive) Enter(chapter.CurrentTicket); }

        private void OnDisable()
        {
            if (chapter != null) { chapter.PhaseEntered -= Enter; chapter.ChapterCancelled -= Cancel; }
            if (chapterVideos != null) chapterVideos.OfficePresentationReleased -= ReleaseForVideo;
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            if (closeButton != null) closeButton.onClick.RemoveListener(CloseFromButton);
            if (outsideButton != null) outsideButton.onClick.RemoveListener(CloseFromOutside);
            ResetOwned();
        }

        private void Enter(PostOfficeChapterOneController.PhaseTicket next)
        {
            if (!chapter.IsCurrent(next)) return;
            if (ticket.Phase == PostOfficeChapterPhase.S02Stay && ticket.Generation == next.Generation &&
                next.Phase == PostOfficeChapterPhase.V04Dinner && chapterVideos != null && chapterVideos.isActiveAndEnabled)
            {
                // The invalidated Stay ticket already blocks input and motion. Keep its visible pose/UI until black.
                phoneGesture.Reset();
                retainingForVideo = true;
                ticket = next;
                hotspot.enabled = false;
                return;
            }
            ResetOwned();
            ticket = next;
            if (next.Phase != PostOfficeChapterPhase.S02Stay) return;
            state = PhoneState.Waiting;
            phone.gameObject.SetActive(true);
        }

        private void Cancel(int generation) => ResetOwned();

        private void ReleaseForVideo(PostOfficeChapterOneController.PhaseTicket value)
        {
            if (retainingForVideo && ticket.Equals(value)) ResetOwned();
        }

        /// <summary>Called from the existing work clock; inspecting this phone never pauses that clock.</summary>
        public void AdvanceStay(float seconds)
        {
            if (!IsCurrentStay || notified || consumed || seconds < chapter.config.stayMessageWindow.x) return;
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
                // The player's own chair proxy can cross a seated ray towards the desk.
                if (hit.collider != null && hit.collider != seatedChairCollision &&
                    !hit.collider.transform.IsChildOf(phone)) return false;
            return true;
        }

        private void Open()
        {
            lookLease = controlGate.Acquire(ControlChannels.Look, SharedCursorPolicy.Free);
            controlGate.ConsumeInput();
            hotspot.enabled = false;
            notificationText.gameObject.SetActive(false);
            var cameraTransform = viewCamera.transform;
            BeginMotion(PhoneState.Lifting, cameraTransform.position + cameraTransform.forward * inspectionDistance,
                Quaternion.LookRotation(-cameraTransform.up, -cameraTransform.forward), homeLocalScale * inspectionScale);
            PickedUp?.Invoke();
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
            if (!IsCurrentStay) return;
            bool moving = state == PhoneState.Lifting || state == PhoneState.Returning;
            if (moving)
            {
                if (Time.timeScale > 0f && !controlGate.HasBlockingOwnerExcept(lookLease, ControlChannels.Look))
                    motionElapsed += Time.deltaTime;
                float duration = Mathf.Max(.05f, state == PhoneState.Lifting ? pickupSeconds : returnSeconds);
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(motionElapsed / duration));
                basePosition = Vector3.Lerp(fromPosition, toPosition, blend);
                baseRotation = Quaternion.Slerp(fromRotation, toRotation, blend);
                phone.localScale = Vector3.Lerp(fromScale, toScale, blend);
                if (blend >= 1f)
                {
                    if (state == PhoneState.Returning)
                    {
                        RestoreHome();
                        state = PhoneState.Closed;
                        chapter.opening?.audioFeedback?.Play(S1AudioCue.PhoneSetDown);
                        lookLease?.Dispose(); lookLease = null;
                        controlGate.ConsumeInput();
                        return;
                    }
                    state = PhoneState.Reading;
                    readingFrame = Time.frameCount;
                    closePointerReleased = false;
                    s02.messagePanel.SetActive(true);
                    readingOverlay.SetActive(true);
                    RefreshLabels();
                }
            }
            else if (state == PhoneState.Reading)
            { basePosition = toPosition; baseRotation = toRotation; }
            else
            {
                basePosition = phone.parent != null ? phone.parent.TransformPoint(homeLocalPosition) : homeLocalPosition;
                baseRotation = phone.parent != null ? phone.parent.rotation * homeLocalRotation : homeLocalRotation;
                phone.localScale = homeLocalScale;
            }
            bool vibrating = IsVibrating;
            if (vibrating && Time.timeScale > 0f) vibrationElapsed += Time.deltaTime;
            Vector3 shake = vibrating ? new Vector3(Mathf.Sin(vibrationElapsed * 70f), 0f,
                Mathf.Sin(vibrationElapsed * 91f)) * vibrationMetres : Vector3.zero;
            phone.SetPositionAndRotation(basePosition + shake, baseRotation);

            if (state == PhoneState.Reading && Time.frameCount > readingFrame &&
                (Mouse.current == null || !Mouse.current.leftButton.isPressed)) closePointerReleased = true;
            bool mayClose = state == PhoneState.Reading && closePointerReleased && InputAvailable;
            readingInteraction.interactable = mayClose;
            closeButton.interactable = outsideButton.interactable = mayClose;
        }

        private void CloseFromButton() => Close();
        private void CloseFromOutside() => Close();

        private void Close()
        {
            if (state != PhoneState.Reading || !closePointerReleased || !InputAvailable) return;
            consumed = true;
            readingOverlay.SetActive(false);
            messageText.text = "";
            notificationText.gameObject.SetActive(false);
            controlGate.ConsumeInput();
            Vector3 position = phone.parent != null ? phone.parent.TransformPoint(homeLocalPosition) : homeLocalPosition;
            Quaternion rotation = phone.parent != null ? phone.parent.rotation * homeLocalRotation : homeLocalRotation;
            BeginMotion(PhoneState.Returning, position, rotation, homeLocalScale);
        }

        private void RefreshLanguage(string language) => RefreshLabels();

        private void RefreshLabels()
        {
            if (retainingForVideo) return;
            bool notice = IsCurrentStay && state == PhoneState.Notifying && !consumed;
            notificationText.text = notice ? NotificationText : "";
            notificationText.gameObject.SetActive(notice);
            messageText.text = state == PhoneState.Reading ? LocalizationManager.Get(MessageKey) : "";
        }

        private void RestoreHome()
        {
            if (!captured || phone == null) return;
            phone.localPosition = homeLocalPosition;
            phone.localRotation = homeLocalRotation;
            phone.localScale = homeLocalScale;
        }

        private void ResetOwned()
        {
            phoneGesture.Reset();
            retainingForVideo = false;
            lookLease?.Dispose(); lookLease = null;
            RestoreHome();
            if (phone != null) phone.gameObject.SetActive(false);
            if (hotspot != null) hotspot.enabled = false;
            if (readingOverlay != null) readingOverlay.SetActive(false);
            if (readingInteraction != null) readingInteraction.interactable = false;
            if (messageText != null) messageText.text = "";
            if (notificationText != null) { notificationText.text = ""; notificationText.gameObject.SetActive(false); }
            notified = consumed = closePointerReleased = false;
            motionElapsed = 0f;
            vibrationElapsed = 0f;
            state = PhoneState.Hidden;
        }
    }
}
