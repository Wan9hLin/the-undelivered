using UnityEngine;
using UnityEngine.InputSystem;
using ImPossible.Shared.Interaction;

namespace ImPossible.CompactDistrict
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CompactDistrictTestPlayer : MonoBehaviour
    {
        [SerializeField] private Transform view;
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField, Min(1.01f)] private float sprintMultiplier = 1.5f;
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float gravity = -19.6f;
        public StreetAudioFeedback audioFeedback;

        private CharacterController characterController;
        private float pitch;
        private float verticalSpeed;
        private bool cursorLocked;
        private bool cursorPeek;
        private bool inputSuppressed;
        public bool CursorLocked => cursorLocked;
        /// <summary>Alt is showing the cursor so the letter Hub can be clicked. Look pauses; walking continues.</summary>
        public bool CursorPeeking => cursorPeek;
        public bool InputSuppressed => inputSuppressed;
        public event System.Action ViewPoseResetting;
        public Vector3 WalkDisplacement { get; private set; }
        public bool IsWalking { get; private set; }
        public float MovementSpeedMultiplier { get; private set; } = 1f;
        public int WalkSampleFrame { get; private set; } = -1;
        private ImPossible.Shared.PlayerControlGate controlGate;
        public ImPossible.Shared.PlayerControlGate ControlGate
        {
            get
            {
                if (controlGate == null) controlGate = GetComponent<ImPossible.Shared.PlayerControlGate>();
                return controlGate;
            }
        }

        public void SetInspectionInputSuppressed(bool suppressed)
        {
            if (suppressed) ResetViewFeedback();
            inputSuppressed = suppressed;
            if (suppressed && audioFeedback != null) audioFeedback.StopWalking();
        }

        public void SetViewRotation(Quaternion worldRotation)
        {
            ResetViewFeedback();
            // Keep scripted turns in sync with the angles used by mouse look.
            Vector3 forward = worldRotation * Vector3.forward;
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg, -80f, 80f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (view != null) view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        internal bool StepToConversationPoint(Transform point)
        {
            if (point == null || !isActiveAndEnabled || characterController == null || !characterController.enabled ||
                ControlGate == null || ControlGate.Allows(ImPossible.Shared.ControlChannels.Move)) return false;

            Vector3 remaining = point.position - transform.position;
            remaining.y = 0f;
            if (float.IsNaN(remaining.sqrMagnitude) || float.IsInfinity(remaining.sqrMagnitude)) return false;

            ResetViewFeedback();
            if (audioFeedback != null) audioFeedback.StopWalking();
            float deltaTime = Time.deltaTime;
            // The marker locates a spot on the walkable surface. The capsule settles to the
            // collision surface rather than trying to match the marker's authored height.
            Vector3 step = Vector3.ClampMagnitude(remaining, 2f * deltaTime);
            characterController.Move(step + Vector3.up * GroundedVerticalDisplacement(deltaTime));

            remaining = point.position - transform.position;
            remaining.y = 0f;
            return characterController.isGrounded && remaining.sqrMagnitude <= .08f * .08f;
        }

        private float GroundedVerticalDisplacement(float deltaTime)
        {
            if (characterController.isGrounded && verticalSpeed < 0f)
                verticalSpeed = -2f;
            verticalSpeed += gravity * deltaTime;
            return verticalSpeed * deltaTime;
        }

        internal void AimConversationAt(Vector3 target)
        {
            if (view == null) return;
            Vector3 direction = target - view.position;
            if (direction.sqrMagnitude < .0001f) return;
            SetViewRotation(Quaternion.RotateTowards(view.rotation,
                Quaternion.LookRotation(direction, Vector3.up), 240f * Time.deltaTime));
        }

        public void ResetPose(Transform spawn)
        {
            ResetViewFeedback();
            if (audioFeedback != null) audioFeedback.StopWalking();
            if (spawn == null) return;
            characterController.enabled = false;
            transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            characterController.enabled = true;
            verticalSpeed = 0f;
            pitch = 0f;
            if (view != null) view.localRotation = Quaternion.identity;
            SetCursorLocked(true);
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            if (view == null)
            {
                var childCamera = GetComponentInChildren<Camera>();
                if (childCamera != null)
                    view = childCamera.transform;
            }

            if (view != null)
                pitch = Mathf.DeltaAngle(0f, view.localEulerAngles.x);
        }

        private void OnEnable()
        {
            SetCursorLocked(true);
        }

        private void OnDisable()
        {
            ResetViewFeedback();
            if (audioFeedback != null) audioFeedback.StopWalking();
            SetCursorLocked(false);
        }

        private void Update()
        {
            WalkDisplacement = Vector3.zero;
            IsWalking = false;
            MovementSpeedMultiplier = 1f;
            WalkSampleFrame = Time.frameCount;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var gate = ControlGate;
            bool moveAllowed = !inputSuppressed && (gate == null || gate.Allows(ImPossible.Shared.ControlChannels.Move) && !gate.InputConsumed);
            bool lookAllowed = !inputSuppressed && (gate == null || gate.Allows(ImPossible.Shared.ControlChannels.Look) && !gate.InputConsumed);
            bool ownsCursor = gate != null && gate.HasCursorOwner;
            bool altHeld = keyboard != null && (keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed);

            // A peek outlives a letter opened from it; the cursor relocks once Alt is up and nothing else owns it.
            if (cursorPeek && !altHeld && !ownsCursor)
                SetCursorLocked(true);
            else if (!cursorPeek && altHeld && cursorLocked && !ownsCursor && lookAllowed)
            {
                SetCursorLocked(false);
                cursorPeek = true;
            }

            if (!ownsCursor && lookAllowed && !InspectionInputAdapter.EscapeConsumedThisFrame &&
                keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetCursorLocked(false);
            else if (!ownsCursor && lookAllowed && !cursorLocked && !cursorPeek && mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);

            if (cursorLocked && lookAllowed && mouse != null && view != null)
            {
                var delta = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(Vector3.up, delta.x, Space.World);
                pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
                view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            var movement = Vector2.zero;
            if ((cursorLocked || cursorPeek) && moveAllowed && keyboard != null)
            {
                if (keyboard.aKey.isPressed) movement.x -= 1f;
                if (keyboard.dKey.isPressed) movement.x += 1f;
                if (keyboard.sKey.isPressed) movement.y -= 1f;
                if (keyboard.wKey.isPressed) movement.y += 1f;
                if (movement != Vector2.zero && Time.deltaTime > 0f &&
                    (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed))
                    MovementSpeedMultiplier = Mathf.Max(1.01f, sprintMultiplier);
            }

            movement = Vector2.ClampMagnitude(movement, 1f);
            if (!moveAllowed)
            {
                if (audioFeedback != null) audioFeedback.StopWalking();
                return;
            }
            var horizontal = (transform.right * movement.x + transform.forward * movement.y) * (walkSpeed * MovementSpeedMultiplier);
            Vector3 beforeMove = transform.position;
            float deltaTime = Time.deltaTime;
            characterController.Move(horizontal * deltaTime + Vector3.up * GroundedVerticalDisplacement(deltaTime));
            WalkDisplacement = transform.position - beforeMove;
            IsWalking = (cursorLocked || cursorPeek) && movement.sqrMagnitude > 0f && characterController.isGrounded;
            if (audioFeedback != null)
                audioFeedback.ReportWalk(WalkDisplacement, IsWalking, characterController.isGrounded,
                    Time.deltaTime, MovementSpeedMultiplier);
        }

        public void SetCursorLocked(bool locked)
        {
            if (!locked) ResetViewFeedback();
            cursorLocked = locked;
            cursorPeek = false;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void ResetViewFeedback()
        {
            WalkDisplacement = Vector3.zero;
            IsWalking = false;
            MovementSpeedMultiplier = 1f;
            WalkSampleFrame = -1;
            ViewPoseResetting?.Invoke();
        }
    }

    [System.Serializable]
    internal sealed class DistrictConversationPanel
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMPro.TextMeshProUGUI speaker;
        [SerializeField] private TMPro.TextMeshProUGUI body;
        [SerializeField] private UnityEngine.UI.Button next;
        [SerializeField] private TMPro.TextMeshProUGUI nextLabel;

        private static readonly System.Text.RegularExpressions.Regex SentenceBoundary = new(
            @"([.!?]+[”""’')\]]*)[ \t]+(?=\S)|([。！？]+[”’」』）】]*)[ \t]*(?=[^\s。！？…])");

        private const int SentencesPerPage = 2;
        private const float AutoAdvanceSeconds = 8f;
        private ImPossible.Shared.Dialogue.DialogueSequencePlayer activeSequence;
        private string[] sentences = System.Array.Empty<string>();
        private int firstSentence;
        private int subtitleBeat;
        private float pageElapsed;
        private int pageStartedFrame;
        private ImPossible.Shared.PlayerControlGate gate;
        private ImPossible.Shared.PlayerControlGate.Lease cursor;
        private bool pointerPressed;
        private bool outsidePointerPressed;
        private Canvas canvas;

        public bool IsConfigured => gate != null;

        public bool Configure(ImPossible.Shared.PlayerControlGate controlGate)
        {
            if (IsConfigured) return true;
            if (root == null || speaker == null || body == null || next == null || nextLabel == null ||
                controlGate == null) return false;

            gate = controlGate;
            canvas = root.GetComponentInParent<Canvas>();
            next.onClick.AddListener(ClickNext);
            var pointerEvents = next.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var pointerDown = new UnityEngine.EventSystems.EventTrigger.Entry
            { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
            pointerDown.callback.AddListener(data =>
            {
                pointerPressed = data is UnityEngine.EventSystems.PointerEventData pointer &&
                    pointer.button == UnityEngine.EventSystems.PointerEventData.InputButton.Left &&
                    activeSequence != null && activeSequence.CanClickNext;
            });
            pointerEvents.triggers.Add(pointerDown);
            HideVisuals();
            return true;
        }

        public void SetText(ImPossible.Shared.Dialogue.DialogueSequencePlayer sequence, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                if (activeSequence != sequence) return;
                activeSequence.PageInputPolling -= PollOutsideClick;
                activeSequence = null;
                sentences = System.Array.Empty<string>();
                firstSentence = 0;
                speaker.text = string.Empty;
                body.text = string.Empty;
                HideVisuals();
                return;
            }

            if (activeSequence != sequence || subtitleBeat != sequence.SubtitleBeat)
            {
                firstSentence = 0;
                RestartPageTimer();
            }
            if (activeSequence != sequence)
            {
                if (activeSequence != null) activeSequence.PageInputPolling -= PollOutsideClick;
                sequence.PageInputPolling += PollOutsideClick;
                outsidePointerPressed = false;
            }
            activeSequence = sequence;
            subtitleBeat = sequence.SubtitleBeat;
            const string speakerEnd = "</color>";
            int end = value.IndexOf(speakerEnd, System.StringComparison.Ordinal);
            int start = value.IndexOf('>') + 1;
            if (value.StartsWith("<color=", System.StringComparison.Ordinal) && end > start)
            {
                speaker.text = value.Substring(0, end + speakerEnd.Length);
                value = value.Substring(end + speakerEnd.Length).TrimStart(':', '：', ' ');
            }
            else
            {
                speaker.text = string.Empty;
            }

            sentences = FormatBody(value).Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            int lastPageStart = Mathf.Max(0, sentences.Length - 1) / SentencesPerPage * SentencesPerPage;
            firstSentence = Mathf.Min(firstSentence, lastPageStart);
            RenderPage();
        }

        private static string FormatBody(string text) =>
            SentenceBoundary.Replace(text.Replace('\u2019', '\''), "$1$2\n");

        private void RenderPage()
        {
            int count = Mathf.Min(SentencesPerPage, sentences.Length - firstSentence);
            body.text = string.Join("\n", sentences, firstSentence, count);
        }

        private void ClickNext()
        {
            var mouse = Mouse.current;
            bool validClick = pointerPressed && mouse != null && mouse.leftButton.wasReleasedThisFrame;
            pointerPressed = false;
            if (validClick) AdvancePage();
        }

        private void PollOutsideClick()
        {
            var mouse = Mouse.current;
            if (!root.activeInHierarchy || activeSequence == null || !activeSequence.CanClickNext ||
                mouse == null || Time.frameCount <= pageStartedFrame)
            {
                outsidePointerPressed = false;
                return;
            }

            Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            bool outside = !RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)root.transform, mouse.position.ReadValue(), eventCamera);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                outsidePointerPressed = outside && !gate.InputConsumed;
                if (outsidePointerPressed && !mouse.leftButton.wasReleasedThisFrame) gate.ConsumeInput();
            }
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                bool advance = outsidePointerPressed && outside;
                outsidePointerPressed = false;
                if (advance) AdvancePage();
            }
            else if (!mouse.leftButton.isPressed) outsidePointerPressed = false;
        }

        private void RestartPageTimer()
        {
            pageElapsed = 0f;
            pageStartedFrame = Time.frameCount;
            outsidePointerPressed = false;
        }

        private void AdvancePage()
        {
            if (activeSequence == null) return;
            bool lastPage = firstSentence + SentencesPerPage >= sentences.Length;
            if (!activeSequence.TryAdvancePage(lastPage)) return;
            pointerPressed = false;
            if (lastPage) return;

            firstSentence += SentencesPerPage;
            RestartPageTimer();
            RenderPage();
        }

        public void Refresh(ImPossible.Shared.Dialogue.DialogueSequencePlayer sequence, bool allowed)
        {
            if (!IsConfigured || activeSequence != sequence) return;
            if (!allowed || !sequence.ShowingNext) { HideVisuals(); return; }
            cursor ??= gate.Acquire(ImPossible.Shared.ControlChannels.None, ImPossible.Shared.SharedCursorPolicy.Free);
            bool wasVisible = root.activeInHierarchy;
            // A note's full-screen backdrop must not cover the shared dialogue or intercept its Next button.
            if (!wasVisible) root.transform.SetAsLastSibling();
            root.SetActive(true);
            if (wasVisible && sequence.CanClickNext && Time.frameCount > pageStartedFrame)
            {
                pageElapsed += Time.deltaTime;
                if (pageElapsed >= AutoAdvanceSeconds) AdvancePage();
            }
            next.interactable = sequence.CanClickNext;
        }

        public void Hide(ImPossible.Shared.Dialogue.DialogueSequencePlayer sequence)
        {
            if (IsConfigured && activeSequence == sequence) HideVisuals();
        }

        private void HideVisuals()
        {
            pointerPressed = false;
            outsidePointerPressed = false;
            cursor?.Dispose();
            cursor = null;
            root.SetActive(false);
        }
    }
}
