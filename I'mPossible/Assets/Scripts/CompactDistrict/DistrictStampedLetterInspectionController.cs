using System;
using ImPossible.Localization;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using ImPossible.Shared.Session;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace ImPossible.CompactDistrict
{
    /// <summary>Scene-owned, read-only views of the two already stamped delivery envelopes.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-150)]
    public sealed class DistrictStampedLetterInspectionController : MonoBehaviour
    {
        [Serializable]
        public sealed class LetterBinding
        {
            public DeliveryTaskId task;
            [FormerlySerializedAs("prefab")] public GameObject sceneLetter;
            [Min(0.05f)] public float distance = EnvelopeInspectionMotion.Distance;
            public Vector3 rotationOffset;
        }

        [Header("Street services (no runtime creation by Q1)")]
        [SerializeField] private CompactDistrictTestPlayer player;
        [SerializeField] private Camera view;
        [SerializeField] private Q1DeliveryController storyOwner;
        [Header("Saved inspection UI")]
        [SerializeField] private CanvasGroup exitHint;
        [SerializeField] private TMP_Text inspectionHintText;
        [Header("Scene envelopes with finished materials; hidden when not inspecting")]
        [SerializeField] private LetterBinding[] letters =
        {
            new LetterBinding { task = DeliveryTaskId.Q1 },
            new LetterBinding { task = DeliveryTaskId.RoseBadge }
        };

        private enum State { Closed, Showing, Dragging, Snapping }
        private State state;
        private LetterHubTutorial tutorial;
        private int inputBlockedFrame = -1;
        internal void SetTutorial(LetterHubTutorial value) { Close(); tutorial = value; }
        private bool InTutorial => tutorial != null && tutorial.IsActive;
        private PlayerControlGate gate;
        private PlayerControlGate.Lease lease;
        private SharedGameSession session;
        private GameObject proxy;
        private SceneLetterState shownLetter;
        private DeliveryTaskId current;
        private Quaternion dragStartRotation;
        private float dragStartX, dragPixels, angle, snapStart, snapTarget, snapElapsed;
        private bool back, dragStartBack, outsidePressed, outsideDragged, suspended;
        private Vector2 outsidePressPosition;
        private string reportedIssue;
        private readonly InspectionInputAdapter input = new InspectionInputAdapter();
        private DistrictDeliveryHub hub;

        private DistrictDeliveryHub Hub
        {
            get
            {
                if (hub != null && hub.gameObject.scene == gameObject.scene) return hub;
                hub = null;
                foreach (var candidate in FindObjectsByType<DistrictDeliveryHub>(FindObjectsSortMode.None))
                    if (candidate.gameObject.scene == gameObject.scene) { hub = candidate; break; }
                return hub;
            }
        }

        // Only the temporary inspection rig is created/destroyed. The supplied letter always survives Close.
        private sealed class SceneLetterState
        {
            public readonly GameObject letter;
            private readonly Transform parent;
            private readonly int sibling;
            private readonly Vector3 position, scale;
            private readonly Quaternion rotation;
            private readonly Collider[] colliders;
            private readonly bool[] colliderEnabled;
            private readonly Rigidbody[] bodies;
            private readonly bool[] kinematic, collisions;
            private readonly Behaviour[] behaviours;
            private readonly bool[] behaviourEnabled;

            public SceneLetterState(GameObject value)
            {
                letter = value;
                var t = value.transform;
                parent = t.parent;
                sibling = t.GetSiblingIndex();
                position = t.localPosition;
                rotation = t.localRotation;
                scale = t.localScale;
                colliders = value.GetComponentsInChildren<Collider>(true);
                colliderEnabled = Array.ConvertAll(colliders, item => item.enabled);
                bodies = value.GetComponentsInChildren<Rigidbody>(true);
                kinematic = Array.ConvertAll(bodies, item => item.isKinematic);
                collisions = Array.ConvertAll(bodies, item => item.detectCollisions);
                behaviours = value.GetComponentsInChildren<Behaviour>(true);
                behaviourEnabled = Array.ConvertAll(behaviours, item => item.enabled);
            }

            public void Show(Transform rig, Vector3 offset)
            {
                letter.SetActive(false);
                foreach (var collider in colliders) collider.enabled = false;
                foreach (var body in bodies) { body.isKinematic = true; body.detectCollisions = false; }
                foreach (var behaviour in behaviours) behaviour.enabled = false;
                // Preserve the authored world size and use its local rotation as the model-axis correction.
                letter.transform.SetParent(rig, true);
                letter.transform.localPosition = Vector3.zero;
                letter.transform.localRotation = Quaternion.Euler(offset) * rotation;
                letter.SetActive(true);
            }

            public void RestoreHidden()
            {
                if (letter == null) return;
                letter.SetActive(false);
                var t = letter.transform;
                t.SetParent(parent, false);
                t.SetSiblingIndex(sibling);
                t.localPosition = position;
                t.localRotation = rotation;
                t.localScale = scale;
                for (int i = 0; i < colliders.Length; i++)
                    if (colliders[i] != null) colliders[i].enabled = colliderEnabled[i];
                for (int i = 0; i < bodies.Length; i++)
                    if (bodies[i] != null)
                    { bodies[i].isKinematic = kinematic[i]; bodies[i].detectCollisions = collisions[i]; }
                for (int i = 0; i < behaviours.Length; i++)
                    if (behaviours[i] != null) behaviours[i].enabled = behaviourEnabled[i];
            }
        }

        public bool IsOpen => state != State.Closed && proxy != null;
        public DeliveryTaskId Current => current;
        public bool IsArchiveCopy => IsOpen && DistrictDeliverySession.IsArchiveCopy(current);

        private bool ContextAvailable
        {
            get
            {
                if (player == null || view == null || storyOwner == null || !storyOwner.isActiveAndEnabled ||
                    (InTutorial ? !storyOwner.CanRunEntryTutorial : storyOwner.IsStoryBusy) || player.InputSuppressed || !DistrictDeliverySession.BagEquipped ||
                    StreetChapterTwoIntroController.BlocksInputFor(this)) return false;
                if (gate == null) gate = player.ControlGate;
                if (gate == null || (InTutorial ? !tutorial.CanInspect(tutorial.ExpectedNumber) :
                    gate.HasBlockingOwnerExcept(lease, ControlChannels.All))) return false;
                foreach (var inspection in FindObjectsByType<ObjectInspectionPresenter>(FindObjectsSortMode.None))
                    if (inspection.gameObject.scene == gameObject.scene && inspection.IsOpen) return false;
                return true;
            }
        }

        private void Start()
        {
            if (inspectionHintText != null)
                inspectionHintText.outlineWidth = 0.16f;
        }

        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += Close;
            GameSessionState.SessionReset += ResetForRun;
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            HideLetters();
            SetExitHintVisible(false);
        }

        private void LateUpdate()
        {
            SetExitHintVisible(IsOpen && !CompactDistrictDemoController.BlocksInputFor(this) && Time.timeScale > 0f);
        }

        private void SetExitHintVisible(bool visible)
        {
            if (exitHint == null) return;
            exitHint.alpha = visible ? 1f : 0f;
            exitHint.interactable = false;
            exitHint.blocksRaycasts = false;
        }

        private void OnLanguageChanged(string _) => RefreshInspectionHint();

        private void RefreshInspectionHint()
        {
            if (!IsOpen || inspectionHintText == null) return;
            inspectionHintText.text = string.Format(LocalizationManager.Get("ch2.letter_inspection.exit_hint"),
                DistrictDeliveryCatalog.DisplayNumber(current));
        }

        private void ResetForRun(int _) => Close();

        private void Update()
        {
            if (state != State.Closed && (proxy == null || shownLetter == null || shownLetter.letter == null)) Close();
            if (CompactDistrictDemoController.BlocksInputFor(this) || Time.timeScale <= 0f)
            {
                outsidePressed = outsideDragged = false;
                suspended = true;
                return;
            }
            if (IsOpen && (!DistrictDeliverySession.CanInspect(current) || !ContextAvailable)) { Close(); return; }
            if (Time.frameCount <= inputBlockedFrame || gate != null && gate.InputConsumed) return;
            if (suspended)
            {
                suspended = false;
                if (state == State.Dragging)
                {
                    var mouse = Mouse.current;
                    if (mouse == null || !mouse.leftButton.isPressed) BeginSnap();
                    else dragStartX = mouse.position.ReadValue().x - dragPixels;
                }
            }

            var keys = Keyboard.current;
            int requested = keys == null ? 0 : keys.digit1Key.wasPressedThisFrame ? 1 :
                keys.digit2Key.wasPressedThisFrame ? 2 : 0;
            // Clicking a Hub card (cursor shown with Alt, or during the entry tutorial) works like its number key.
            if (requested == 0 && !IsOpen && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Hub != null)
                requested = Hub.PressedCardNumber();
            if (requested != 0)
            {
                if (InTutorial && !tutorial.CanInspect(requested)) return;
                var task = DistrictDeliveryCatalog.FromDisplayNumber(requested);
                if (IsOpen && current == task) CloseForPlayer();
                else TryOpen(task);
                return;
            }
            if (!IsOpen) return;
            if (state == State.Snapping) { UpdateSnap(); return; }
            UpdatePointer();
        }

        public string BindingIssue(DeliveryTaskId task)
        {
            if (!DistrictDeliveryCatalog.IsActive(task)) return "Task is not one of the two active deliveries.";
            if (player == null || view == null || storyOwner == null) return "Assign Player, View and Story Owner.";
            if (letters == null || letters.Length != 2) return "Bind exactly Q1 and RoseBadge.";
            LetterBinding binding = null;
            foreach (var item in letters)
            {
                if (item == null || !DistrictDeliveryCatalog.IsActive(item.task)) return "An envelope binding has no valid task identity.";
                if (item.task != task) continue;
                if (binding != null) return "Duplicate envelope binding for " + task + ".";
                binding = item;
            }
            if (binding == null) return "Envelope binding is missing for " + task + ".";
            if (binding.sceneLetter == null) return "Assign the scene envelope object for " + task + ".";
            var letter = binding.sceneLetter.transform;
            if (!binding.sceneLetter.scene.IsValid() || binding.sceneLetter.scene != gameObject.scene)
                return "Use an envelope object in this controller's scene for " + task + ".";
            if (transform.IsChildOf(letter) || player.transform.IsChildOf(letter) || view.transform.IsChildOf(letter) ||
                storyOwner.transform.IsChildOf(letter)) return "Bind only the letter model, not a controller or player hierarchy.";
            foreach (var other in letters)
                if (other != null && other != binding && other.sceneLetter != null &&
                    (other.sceneLetter.transform.IsChildOf(letter) || letter.IsChildOf(other.sceneLetter.transform)))
                    return "Q1 and RoseBadge must use separate scene envelope objects.";
            if (binding.distance < 0.05f || float.IsNaN(binding.distance) || float.IsInfinity(binding.distance))
                return "Envelope distance must be a finite value of at least 0.05.";
            bool rendered = false;
            foreach (var renderer in binding.sceneLetter.GetComponentsInChildren<Renderer>(true))
                if (renderer.enabled)
                    foreach (var material in renderer.sharedMaterials)
                        rendered |= material != null;
            return rendered ? null : "Scene envelope needs an enabled Renderer with an existing material.";
        }

        public bool TryOpen(DeliveryTaskId task)
        {
            if (!DistrictDeliverySession.CanInspect(task) || !isActiveAndEnabled || CompactDistrictDemoController.BlocksInputFor(this) || Time.timeScale <= 0f ||
                !ContextAvailable || gate.InputConsumed || Time.frameCount <= inputBlockedFrame ||
                (InTutorial ? !tutorial.CanInspect(DistrictDeliveryCatalog.DisplayNumber(task)) :
                    !IsOpen && !player.CursorLocked && !player.CursorPeeking)) return false;
            if (IsOpen && current == task) return true;
            string issue = BindingIssue(task);
            if (issue != null) { ReportIssue(task, issue); return false; }
            LetterBinding binding = Array.Find(letters, item => item != null && item.task == task);
            // Validate the replacement before releasing an existing valid view.
            Close();
            try
            {
                proxy = new GameObject("Stamped Envelope View " + task);
                proxy.SetActive(false);
                proxy.transform.SetParent(transform, false);
                shownLetter = new SceneLetterState(binding.sceneLetter);
                shownLetter.Show(proxy.transform, binding.rotationOffset);
                proxy.transform.SetPositionAndRotation(EnvelopeInspectionMotion.Position(view.transform, binding.distance),
                    EnvelopeInspectionMotion.AddressFaceRotation(view.transform));
                if (!InTutorial) lease = gate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
                current = task;
                back = false;
                state = State.Showing;
                proxy.SetActive(true);
                if (!Array.Exists(proxy.GetComponentsInChildren<Renderer>(), renderer => renderer.enabled))
                    throw new InvalidOperationException("Scene envelope has no visible Renderer.");
                reportedIssue = null;
                RefreshInspectionHint();
                SetExitHintVisible(true);
                if (InTutorial) tutorial.Opened(DistrictDeliveryCatalog.DisplayNumber(current));
                ConsumeInput();
                return true;
            }
            catch (Exception error)
            {
                Close();
                ReportIssue(task, error.Message);
                return false;
            }
        }

        private void UpdatePointer()
        {
            var mouse = Mouse.current;
            if (mouse == null)
            {
                outsidePressed = outsideDragged = false;
                if (state == State.Dragging) BeginSnap();
                return;
            }
            Vector2 pointer = mouse.position.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (state == State.Showing && mouse.leftButton.wasPressedThisFrame)
            {
                outsidePressed = outsideDragged = false;
                if (overUi) return;
                if (EnvelopeInspectionMotion.ContainsPoint(proxy.transform, view, pointer))
                {
                    state = State.Dragging;
                    dragStartX = pointer.x;
                    dragPixels = angle = 0f;
                    dragStartRotation = proxy.transform.rotation;
                    dragStartBack = back;
                }
                else
                {
                    outsidePressed = true;
                    outsidePressPosition = pointer;
                }
            }
            if (outsidePressed)
            {
                float slop = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 5f;
                if (!EnvelopeInspectionMotion.WithinClickSlop(outsidePressPosition, pointer, slop)) outsideDragged = true;
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    bool close = !outsideDragged && !overUi &&
                        !EnvelopeInspectionMotion.ContainsPoint(proxy.transform, view, pointer);
                    outsidePressed = outsideDragged = false;
                    if (close) CloseForPlayer();
                }
                else if (!mouse.leftButton.isPressed) outsidePressed = outsideDragged = false;
                return;
            }
            if (state != State.Dragging) return;
            if (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame)
                dragPixels = pointer.x - dragStartX;
            if (!mouse.leftButton.isPressed) { BeginSnap(); return; }
            angle = EnvelopeInspectionMotion.Step(angle, EnvelopeInspectionMotion.DragTarget(dragPixels), Time.deltaTime);
            proxy.transform.rotation = EnvelopeInspectionMotion.Rotation(dragStartRotation, angle);
        }

        private void BeginSnap()
        {
            state = State.Snapping;
            snapStart = angle;
            snapTarget = EnvelopeInspectionMotion.SnapTarget(dragPixels);
            if (Mathf.Abs(snapTarget) > 90f) SharedAudioOneShot.Play(this, "letter.flip");
            snapElapsed = 0f;
        }

        private void UpdateSnap()
        {
            snapElapsed += Time.deltaTime;
            float target = EnvelopeInspectionMotion.SnapTargetAtTime(snapStart, snapTarget, snapElapsed);
            angle = EnvelopeInspectionMotion.Step(angle, target, Time.deltaTime);
            proxy.transform.rotation = EnvelopeInspectionMotion.Rotation(dragStartRotation, angle);
            if (snapElapsed < EnvelopeInspectionMotion.SnapDuration || angle != snapTarget) return;
            back = Mathf.Abs(snapTarget) > 90f ? !dragStartBack : dragStartBack;
            state = State.Showing;
        }

        private void CloseForPlayer()
        {
            if (!IsOpen) return;
            int number = DistrictDeliveryCatalog.DisplayNumber(current);
            Close(false);
            if (InTutorial) tutorial.PlayerClosed(number);
        }

        public void Close() => Close(true);
        private void Close(bool cancelled)
        {
            SharedAudioOneShot.StopOwned(this);
            SetExitHintVisible(false);
            bool held = proxy != null || lease != null;
            bool wasOpen = IsOpen;
            // Detach and restore the scene model before destroying its temporary parent.
            shownLetter?.RestoreHidden();
            shownLetter = null;
            if (proxy != null) { proxy.SetActive(false); Destroy(proxy); }
            proxy = null;
            HideLetters();
            state = State.Closed;
            current = (DeliveryTaskId)0;
            outsidePressed = outsideDragged = suspended = false;
            lease?.Dispose();
            lease = null;
            inputBlockedFrame = Time.frameCount;
            if (cancelled && wasOpen && InTutorial) tutorial.InspectionCancelled();
            if (held) ConsumeInput();
        }

        private void ConsumeInput() { input.ConsumeEscape(); gate?.ConsumeInput(); }

        private void HideLetters()
        {
            if (!Application.isPlaying || letters == null) return;
            foreach (var binding in letters)
            {
                var letter = binding?.sceneLetter;
                if (letter == null || !letter.scene.IsValid() || letter.scene != gameObject.scene) continue;
                // Invalid bindings must never hide the controller, player, camera or story owner.
                if (transform.IsChildOf(letter.transform) || player != null && player.transform.IsChildOf(letter.transform) ||
                    view != null && view.transform.IsChildOf(letter.transform) ||
                    storyOwner != null && storyOwner.transform.IsChildOf(letter.transform)) continue;
                letter.SetActive(false);
            }
        }

        private void ReportIssue(DeliveryTaskId task, string issue)
        {
            string message = "Stamped letter inspection (" + task + "): " + issue;
            if (reportedIssue == message) return;
            reportedIssue = message;
            Debug.LogWarning(message, this);
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= Close;
            GameSessionState.SessionReset -= ResetForRun;
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            session = null;
            Close();
        }
    }
}
