using System;
using System.Linq;
using ImPossible.Localization;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using ImPossible.Shared.Session;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ImPossible.PostOffice.H4
{
    /// <summary>Owns the simplified S06, from the covered S05 boundary to the existing street entry.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-100)]
    public sealed class PostOfficeS06Controller : MonoBehaviour
    {
        public enum S06Stage { Waiting, SupervisorArrival, SupervisorTalk, StandTransition,
            FindBag, OpeningBag, CollectLetters, ExitReady, Loading }
        [Serializable] public sealed class Letter
        {
            public string identity;
            public Transform root;
            public BoxCollider collider;
            [NonSerialized] public bool collected, memoSeen;
            [NonSerialized] public Vector3 position, scale;
            [NonSerialized] public Quaternion rotation;
            [NonSerialized] public bool active;
        }

        public PostOfficeS05V06Bridge s05;
        public S1OpeningController opening;
        public PostOfficePlayerModeAdapter modes;
        public PlayerControlGate controlGate;
        public PostOfficeDoorPresentation door;
        public PostOfficeAmbientWorkers seatedWorkers;
        [Header("Supervisor, sampled in place without root motion")]
        public Transform supervisor;
        public Animator supervisorAnimator;
        public AnimationClip walkClip, conversationClip;
        public Transform[] supervisorRoute;
        [Min(.1f)] public float supervisorSpeed = 1.35f;
        [Min(.1f)] public float strideMetres = .99f;
        // Retained for old scene serialization. Dialogue waits for a player click.
        [HideInInspector] public float belongingsLineSeconds = 3f;
        [HideInInspector] public float talkSeconds = 2f;
        public Transform standingPose, exitPose;
        [Header("Authored cart and bag")]
        public GameObject cartAndBag;
        public BoxCollider bagCollider;
        public Transform bagFlap;
        public Vector3 flapOpenEuler = new Vector3(-110f, 0f, 0f);
        [Min(.1f)] public float openSeconds = .75f;
        public Letter[] letters = Array.Empty<Letter>();
        [Min(.1f)] public float interactionDistance = 2.8f;
        [Min(.1f)] public float exitDistance = .85f;
        [Header("Presentation")]
        public Canvas ui;
        public UnityEngine.UI.Image cover, reticle;
        public TMP_Text prompt;
        [Header("Supervisor dialogue, copied from the district NPC panel")]
        public GameObject supervisorPanel;
        public TMP_Text supervisorSpeaker, supervisorBody, supervisorNextLabel;
        public UnityEngine.UI.Button supervisorNext;
        public const string SupervisorAdvanceCue = ">>>";
        [Min(.1f)] public float revealSeconds = .8f, fadeSeconds = .6f, blackHoldSeconds = .25f;
        [Min(.1f)] public float letterLiftSeconds = .3f;
        public const string DefaultStreetScene = "Ch2_Dev";
        public string streetScene = DefaultStreetScene;
        [SerializeField] private S06Stage stage;

        private SharedGameSession session;
        private PlayerControlGate.Lease hold, inspectionLease;
        private int generation = -1, consumedGeneration = -1, selected = -1, pressedTarget = -2;
        private float elapsed, routeLength, moveSeconds, inspectionElapsed, turn, targetTurn;
        private float dragStartX, dragPixels, snapFrom, snapElapsed, readableElapsed;
        private Vector2 pressPosition, supervisorPressPosition;
        private int supervisorLine = -1, supervisorPageFrame;
        private bool supervisorAwaitRelease, supervisorPointerPressed;
        private bool captured, supervisorActive, animatorEnabled, cartActive, standingPlaced, loadSubmitted;
        private bool dragging, snapping, outsidePressed, outsideDragged, memoFaceVisible, flipSound;
        private const float LetterStowSeconds = .3f;
        private bool stowing;
        private float stowElapsed;
        private Vector3 stowPosition, stowTarget;
        private Vector3 supervisorPosition, liftPosition;
        private Quaternion supervisorRotation, flapRotation, liftRotation, dragRotation;
        private Transform[] bones;
        private Vector3[] bonePositions;
        private Quaternion[] boneRotations;
        private bool[] originalColliders;
        // These authored envelopes lie in local XY; the shared inspection frame expects XZ.
        private static readonly Quaternion ModelToInspectionFrame = Quaternion.Euler(-90f, 0f, 0f);
        // Start on the opposite, upright face without changing the shared drag frame.
        private static readonly Quaternion InitialInspectionTurn = Quaternion.AngleAxis(180f, Vector3.forward);

        public S06Stage Stage => stage;
        public int CollectedCount => letters.Count(x => x != null && x.collected);
        public int SelectedLetter => selected;
        public bool IsInspecting => selected >= 0;
        public float PhaseElapsed => elapsed;
        public int EntryCount { get; private set; }
        public int LoadCount { get; private set; }
        public string CurrentPromptKey { get; private set; }
        public int SupervisorLineIndex => supervisorLine;
        // Read-only motion samples for the dedicated S06 event sounds.
        public float SupervisorWalkDistance { get; private set; }
        public bool SupervisorIsWalking => stage == S06Stage.SupervisorArrival &&
            elapsed > revealSeconds && elapsed < revealSeconds + moveSeconds &&
            supervisor != null && supervisor.gameObject.activeInHierarchy;
        public bool IsEventAudioActive => isActiveAndEnabled && stage != S06Stage.Waiting &&
            stage != S06Stage.Loading && session != null && generation == session.RunGeneration &&
            s05 != null && s05.enableChapterTwoEntry;
        public bool EventAudioPaused => Time.timeScale <= 0f || (controlGate != null &&
            controlGate.HasBlockingOwnerExcept(IsInspecting ? inspectionLease : hold, ControlChannels.Interact));
        public event Action BagOpeningStarted;
        public event Action DoorOpeningStarted;
        public event Action PresentationCancelled;

        private void Awake() => Capture();
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            session = SharedGameSession.Ensure();
            session.RunResetting += ResetForRun;
            LocalizationManager.LanguageChanged += LanguageChanged;
            if (s05 != null) { s05.S06Ready += Begin; s05.S06Cancelled += Cancel; }
        }
        private void Start()
        {
            Capture();
            HideUntilReady();
            if (s05 != null && s05.IsReadyForS06) Begin(s05.Generation);
        }
        private void OnDisable()
        {
            if (session == null && !captured) return;
            if (session != null) session.RunResetting -= ResetForRun;
            LocalizationManager.LanguageChanged -= LanguageChanged;
            if (s05 != null) { s05.S06Ready -= Begin; s05.S06Cancelled -= Cancel; }
            Cancel();
        }

        private void Capture()
        {
            if (captured || supervisor == null || bagFlap == null || cartAndBag == null) return;
            supervisorPosition = supervisor.localPosition; supervisorRotation = supervisor.localRotation;
            supervisorActive = supervisor.gameObject.activeSelf; cartActive = cartAndBag.activeSelf;
            animatorEnabled = supervisorAnimator != null && supervisorAnimator.enabled;
            bones = supervisor.GetComponentsInChildren<Transform>(true);
            bonePositions = bones.Select(t => t.localPosition).ToArray();
            boneRotations = bones.Select(t => t.localRotation).ToArray();
            flapRotation = bagFlap.localRotation;
            originalColliders = letters.Select(l => l != null && l.collider != null && l.collider.enabled).ToArray();
            foreach (var l in letters)
            {
                if (l?.root == null) continue;
                l.position = l.root.localPosition; l.rotation = l.root.localRotation;
                l.scale = l.root.localScale; l.active = l.root.gameObject.activeSelf;
            }
            captured = true;
        }
        private bool Configured() => captured && opening != null && modes != null && controlGate != null &&
            door != null && seatedWorkers != null && walkClip != null && conversationClip != null &&
            supervisorRoute != null && supervisorRoute.Length >= 2 && supervisorRoute.All(t => t != null) &&
            standingPose != null && exitPose != null && bagCollider != null && ui != null && cover != null &&
            prompt != null && reticle != null && supervisorPanel != null && supervisorSpeaker != null &&
            supervisorBody != null && supervisorNextLabel != null && supervisorNext != null &&
            letters.Length == 3 && letters.All(l => l?.root != null && l.collider != null);

        private void Begin(int ticket)
        {
            if (!isActiveAndEnabled || session == null || ticket != session.RunGeneration ||
                consumedGeneration == ticket || s05 == null || !s05.IsReadyForS06) return;
            if (!Configured()) { Debug.LogError("H4 S06: run Configure S06; supervisor, route, bag, letters, player or UI is missing.", this); return; }
            generation = consumedGeneration = ticket;
            EntryCount++;
            hold = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Locked);
            SetCover(1f); ui.gameObject.SetActive(true);
            reticle.gameObject.SetActive(false); ShowPrompt(null); HideSupervisorDialogue();
            if (!s05.ReleaseToS06(ticket)) { Cancel(); return; }
            session.EnterSegment("PostOffice", "S06");
            seatedWorkers.SetS06Working(true);
            modes.Sit(modes.seatPose, false);
            cartAndBag.SetActive(false);
            foreach (var l in letters) { l.collected = l.memoSeen = false; l.root.gameObject.SetActive(false); }
            bagFlap.localRotation = flapRotation;
            supervisor.gameObject.SetActive(true);
            if (supervisorAnimator != null) supervisorAnimator.enabled = false;
            routeLength = 0f;
            for (int i = 1; i < supervisorRoute.Length; i++) routeLength += Vector3.Distance(supervisorRoute[i - 1].position, supervisorRoute[i].position);
            moveSeconds = routeLength / Mathf.Max(.1f, supervisorSpeed);
            door.Restore();
            opening.audioFeedback?.SetVideoPaused(false);
            opening.audioFeedback?.SetOfficeActive(true);
            opening.audioFeedback?.SetFootstepsEnabled(false);
            SetStage(S06Stage.SupervisorArrival);
            UpdateSupervisor(0f);
            controlGate.ConsumeInput();
        }

        private void Update()
        {
            if (stage == S06Stage.Waiting) return;
            if (session == null || generation != session.RunGeneration || s05 == null || !s05.enableChapterTwoEntry)
            { Cancel(); return; }
            bool blocked = controlGate.HasBlockingOwnerExcept(IsInspecting ? inspectionLease : hold, ControlChannels.Interact);
            if (Time.timeScale <= 0f || blocked)
            {
                ResetSupervisorNextInput();
                if (dragging)
                {
                    snapping = true; snapElapsed = 0f; snapFrom = turn;
                    targetTurn = EnvelopeInspectionMotion.SnapTarget(dragPixels);
                }
                ClearPress(); return;
            }
            elapsed += Time.deltaTime;
            switch (stage)
            {
                case S06Stage.SupervisorArrival:
                    SetCover(1f - Ease(elapsed / revealSeconds));
                    UpdateSupervisor(Mathf.Max(0f, elapsed - revealSeconds));
                    if (elapsed >= revealSeconds + moveSeconds)
                    {
                        SetStage(S06Stage.SupervisorTalk);
                        hold?.Dispose();
                        hold = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
                        supervisorLine = 0;
                        supervisorPanel.SetActive(true);
                        RefreshSupervisorDialogue();
                        controlGate.ConsumeInput();
                    }
                    break;
                case S06Stage.SupervisorTalk:
                    SetCover(0f); Sample("S06 Talk", elapsed);
                    UpdateSupervisorNextInput();
                    break;
                case S06Stage.StandTransition: UpdateStandTransition(); break;
                case S06Stage.OpeningBag:
                    bagFlap.localRotation = flapRotation * Quaternion.Slerp(Quaternion.identity,
                        Quaternion.Euler(flapOpenEuler), Ease(elapsed / openSeconds));
                    if (elapsed >= openSeconds)
                    {
                        foreach (var l in letters)
                        {
                            l.collider.enabled = true;
                        }
                        SetStage(S06Stage.CollectLetters); ShowPrompt("OST_S06_INSPECT_LETTERS");
                        controlGate.ConsumeInput();
                    }
                    break;
                case S06Stage.Loading:
                    SetCover(Ease(elapsed / fadeSeconds));
                    if (!loadSubmitted && elapsed >= fadeSeconds)
                    {
                        loadSubmitted = true; LoadCount++;
                        opening.audioFeedback?.SetOfficeActive(false);
                        PostOfficeH4SceneLoad.Begin(streetScene, gameObject.scene.name, generation,
                            opening.chapterTextFont, opening.chapterPromptMaterial, .35f);
                    }
                    break;
                default: UpdateFreePlay(); break;
            }
        }

        private void UpdateStandTransition()
        {
            ShowPrompt(null);
            if (elapsed < fadeSeconds) { SetCover(Ease(elapsed / fadeSeconds)); return; }
            if (!standingPlaced)
            {
                SetCover(1f); standingPlaced = true;
                supervisor.gameObject.SetActive(false);
                door.Restore(); cartAndBag.SetActive(true);
                foreach (var l in letters)
                {
                    // Render inside the closed bag so opening physically reveals the contents.
                    // Interaction remains disabled until the lid is fully open.
                    l.root.gameObject.SetActive(true); l.collider.enabled = false;
                }
                if (!modes.EnterFreeWalk(standingPose)) { Debug.LogError("H4 S06 could not enter standing mode.", this); Cancel(); return; }
                opening.audioFeedback?.Play(S1AudioCue.ChairRise);
            }
            SetCover(1f - Ease((elapsed - fadeSeconds - blackHoldSeconds) / revealSeconds));
            if (elapsed < fadeSeconds + blackHoldSeconds + revealSeconds) return;
            hold?.Dispose(); hold = null;
            SetStage(S06Stage.FindBag); ShowPrompt("OST_S06_FIND_BAG");
            controlGate.ConsumeInput();
        }
        private void UpdateFreePlay()
        {
            if (IsInspecting) { UpdateInspection(); return; }
            reticle.gameObject.SetActive(modes.IsStanding);
            if (stage == S06Stage.ExitReady)
            {
                ShowPrompt("OST_S06_EXIT");
                var delta = modes.PlayerRoot.position - exitPose.position; delta.y = 0f;
                if (delta.magnitude <= exitDistance && Mathf.Abs(modes.PlayerRoot.position.y - exitPose.position.y) < .8f)
                {
                    hold = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Locked);
                    SetStage(S06Stage.Loading); ShowPrompt(null); reticle.gameObject.SetActive(false);
                    controlGate.ConsumeInput();
                }
                return;
            }
            var hit = TargetUnderReticle();
            ShowPrompt(hit != null && hit.letterIndex == -1 ? "OST_S06_OPEN_BAG" :
                stage == S06Stage.FindBag ? "OST_S06_FIND_BAG" : "OST_S06_INSPECT_LETTERS");
            var mouse = Mouse.current;
            if (mouse == null || controlGate.InputConsumed || !controlGate.Allows(ControlChannels.Interact)) return;
            if (mouse.leftButton.wasPressedThisFrame) pressedTarget = hit != null ? hit.letterIndex : -2;
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            int expected = pressedTarget; pressedTarget = -2;
            if (hit == null || hit.letterIndex != expected) return;
            if (expected == -1 && stage == S06Stage.FindBag)
            {
                bagCollider.enabled = false;
                SetStage(S06Stage.OpeningBag); ShowPrompt(null);
                BagOpeningStarted?.Invoke();
            }
            else if (expected >= 0 && stage == S06Stage.CollectLetters) BeginInspection(expected);
            controlGate.ConsumeInput();
        }
        private PostOfficeS06Target TargetUnderReticle()
        {
            var camera = modes.viewCamera;
            if (!Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit,
                interactionDistance, ~0, QueryTriggerInteraction.Ignore)) return null;
            var target = hit.collider.GetComponentInParent<PostOfficeS06Target>();
            if (target == null || target.owner != this) return null;
            if (target.letterIndex == -1) return stage == S06Stage.FindBag ? target : null;
            return stage == S06Stage.CollectLetters && target.letterIndex >= 0 && target.letterIndex < letters.Length &&
                !letters[target.letterIndex].collected ? target : null;
        }
        private void BeginInspection(int index)
        {
            if (IsInspecting || letters[index].collected) return;
            selected = index; inspectionElapsed = readableElapsed = 0f;
            turn = targetTurn = 0f; dragging = snapping = false;
            memoFaceVisible = true; // Emilia's attached memo is on the new initial address face.
            var root = letters[index].root;
            liftPosition = root.position; liftRotation = root.rotation;
            inspectionLease = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
            ClearPress(); reticle.gameObject.SetActive(false); ShowPrompt(null);
            opening.audioFeedback?.Play(S1AudioCue.LetterPickup);
        }
        private void UpdateInspection()
        {
            var l = letters[selected]; var root = l.root; var camera = modes.viewCamera;
            if (stowing)
            {
                stowElapsed += Time.deltaTime;
                root.position = Vector3.Lerp(stowPosition, stowTarget, Ease(stowElapsed / LetterStowSeconds));
                if (stowElapsed >= LetterStowSeconds) CollectInspection();
                return;
            }
            if (inspectionElapsed < letterLiftSeconds)
            {
                inspectionElapsed += Time.deltaTime;
                float fraction = Ease(inspectionElapsed / letterLiftSeconds);
                root.SetPositionAndRotation(Vector3.Lerp(liftPosition,
                    EnvelopeInspectionMotion.Position(camera.transform, EnvelopeInspectionMotion.Distance), fraction),
                    Quaternion.Slerp(liftRotation, EnvelopeInspectionMotion.AddressFaceRotation(camera.transform) *
                        InitialInspectionTurn * ModelToInspectionFrame, fraction));
                return;
            }
            if (memoFaceVisible && !dragging && !snapping)
            { readableElapsed += Time.deltaTime; if (readableElapsed >= .25f) l.memoSeen = true; }
            var mouse = Mouse.current;
            if (mouse == null || controlGate.InputConsumed) return;
            if (snapping)
            {
                snapElapsed += Time.deltaTime;
                float eased = Mathf.Lerp(snapFrom, targetTurn, Ease(snapElapsed / EnvelopeInspectionMotion.SnapDuration));
                turn = EnvelopeInspectionMotion.Step(turn, eased, Time.deltaTime); ApplyTurn(root);
                if (snapElapsed >= EnvelopeInspectionMotion.SnapDuration && turn == targetTurn)
                { snapping = false; if (Mathf.Abs(targetTurn) > 90f) memoFaceVisible = !memoFaceVisible; }
                return;
            }
            var pointer = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                ClearPress();
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
                pressPosition = pointer;
                if (EnvelopeInspectionMotion.ContainsPoint(root, camera, pointer))
                {
                    dragging = true; dragStartX = pointer.x; dragPixels = turn = 0f;
                    dragRotation = root.rotation * Quaternion.Inverse(ModelToInspectionFrame); flipSound = false;
                }
                else outsidePressed = true;
            }
            if (outsidePressed)
            {
                float slop = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 5f;
                if (!EnvelopeInspectionMotion.WithinClickSlop(pressPosition, pointer, slop)) outsideDragged = true;
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    bool close = !outsideDragged && !EnvelopeInspectionMotion.ContainsPoint(root, camera, pointer) &&
                        (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
                    outsidePressed = outsideDragged = false;
                    if (close) BeginLetterStow(root, camera);
                }
                return;
            }
            if (!dragging) return;
            dragPixels = pointer.x - dragStartX;
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                dragging = false; snapping = true; snapElapsed = 0f; snapFrom = turn;
                targetTurn = EnvelopeInspectionMotion.SnapTarget(dragPixels);
            }
            else if (mouse.leftButton.isPressed)
            {
                turn = EnvelopeInspectionMotion.Step(turn, EnvelopeInspectionMotion.DragTarget(dragPixels), Time.deltaTime);
                ApplyTurn(root);
            }
        }
        private void ApplyTurn(Transform root)
        {
            root.rotation = EnvelopeInspectionMotion.Rotation(dragRotation, turn) * ModelToInspectionFrame;
            if (!flipSound && Mathf.Abs(turn) >= 12f)
            { flipSound = true; opening.audioFeedback?.Play(S1AudioCue.LetterFlip); }
        }
        private void BeginLetterStow(Transform root, Camera camera)
        {
            stowing = true;
            stowElapsed = 0f;
            stowPosition = root.position;
            var depth = camera.WorldToViewportPoint(stowPosition).z;
            stowTarget = camera.ViewportToWorldPoint(new Vector3(.78f, -.6f,
                Mathf.Max(camera.nearClipPlane + .05f, depth * .85f)));
        }
        private void CollectInspection()
        {
            var l = letters[selected]; l.collected = true; l.collider.enabled = false; l.root.gameObject.SetActive(false);
            selected = -1; ClearPress(); snapping = stowing = false;
            opening.audioFeedback?.Play(S1AudioCue.LetterDrop);
            inspectionLease?.Dispose(); inspectionLease = null;
            controlGate.ConsumeInput();
            if (CollectedCount != letters.Length) return;
            door.Open(); SetStage(S06Stage.ExitReady);
            DoorOpeningStarted?.Invoke();
        }

        private void UpdateSupervisor(float seconds)
        {
            float distance = Mathf.Min(routeLength, seconds * supervisorSpeed);
            SupervisorWalkDistance = distance;
            Vector3 position = supervisorRoute[0].position, forward = Vector3.forward;
            for (int i = 1; i < supervisorRoute.Length; i++)
            {
                var from = supervisorRoute[i - 1].position; var to = supervisorRoute[i].position;
                float length = Vector3.Distance(from, to);
                if (distance <= length || i == supervisorRoute.Length - 1)
                { position = Vector3.Lerp(from, to, length > .001f ? distance / length : 1f); forward = to - from; break; }
                distance -= length;
            }
            forward.y = 0f;
            if (forward.sqrMagnitude > .001f) supervisor.SetPositionAndRotation(position, Quaternion.LookRotation(forward));
            Sample("S06 Walk", seconds * supervisorSpeed / strideMetres * walkClip.length);
            if (seconds >= moveSeconds)
            {
                var facing = modes.seatPose.position - supervisor.position; facing.y = 0f;
                if (facing.sqrMagnitude > .001f) supervisor.rotation = Quaternion.LookRotation(facing);
            }
        }
        private void Sample(string name, float seconds)
        {
            var clip = name == "S06 Walk" ? walkClip : conversationClip;
            if (clip != null) clip.SampleAnimation(supervisor.gameObject,
                Mathf.Repeat(seconds, Mathf.Max(.01f, clip.length)));
        }
        private void SetStage(S06Stage value) { stage = value; elapsed = 0f; ClearPress(); }
        private static float Ease(float fraction) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fraction));
        private void SetCover(float alpha)
        {
            if (cover == null) return;
            cover.color = new Color(0f, 0f, 0f, alpha); cover.gameObject.SetActive(alpha > 0f);
        }
        private void ShowPrompt(string key)
        {
            CurrentPromptKey = key;
            if (prompt == null) return;
            prompt.text = key != null ? LocalizationManager.Get(key) : "";
            prompt.gameObject.SetActive(key != null);
        }
        private void LanguageChanged(string ignored)
        {
            ShowPrompt(CurrentPromptKey);
            if (stage == S06Stage.SupervisorTalk) RefreshSupervisorDialogue();
        }
        private bool CanAdvanceSupervisorDialogue => stage == S06Stage.SupervisorTalk &&
            session != null && generation == session.RunGeneration && Time.timeScale > 0f &&
            !controlGate.InputConsumed &&
            !controlGate.HasBlockingOwnerExcept(hold, ControlChannels.Interact);

        private void ResetSupervisorNextInput()
        {
            supervisorAwaitRelease = true;
            supervisorPointerPressed = false;
        }
        private void UpdateSupervisorNextInput()
        {
            var mouse = Mouse.current;
            if (!CanAdvanceSupervisorDialogue || mouse == null)
            { ResetSupervisorNextInput(); return; }
            if (!mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame)
                supervisorAwaitRelease = false;
            if (supervisorAwaitRelease || Time.frameCount <= supervisorPageFrame) return;
            var pointer = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                supervisorPointerPressed = true;
                supervisorPressPosition = pointer;
            }
            if (!supervisorPointerPressed) return;
            float slop = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 5f;
            if (!EnvelopeInspectionMotion.WithinClickSlop(supervisorPressPosition, pointer, slop))
            {
                supervisorPointerPressed = false;
                return;
            }
            if (mouse.leftButton.wasReleasedThisFrame) AdvanceSupervisorDialogue();
            else if (!mouse.leftButton.isPressed) supervisorPointerPressed = false;
        }
        private void AdvanceSupervisorDialogue()
        {
            controlGate.ConsumeInput();
            if (supervisorLine == 0)
            {
                supervisorLine = 1;
                RefreshSupervisorDialogue();
                return;
            }
            HideSupervisorDialogue();
            hold?.Dispose();
            hold = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Locked);
            standingPlaced = false;
            SetStage(S06Stage.StandTransition);
        }
        private void RefreshSupervisorDialogue()
        {
            supervisorPageFrame = Time.frameCount;
            supervisorSpeaker.text = LocalizationManager.CurrentLanguage == "zh" ? "主管" : "Supervisor";
            supervisorBody.text = LocalizationManager.Get(supervisorLine == 0 ? "DLG_S06_BELONGINGS" : "DLG_S06_SUPERVISOR");
            supervisorNextLabel.text = SupervisorAdvanceCue;
            supervisorNext.interactable = false;
            ResetSupervisorNextInput();
        }
        private void HideSupervisorDialogue()
        {
            supervisorLine = -1;
            ResetSupervisorNextInput();
            if (supervisorPanel != null) supervisorPanel.SetActive(false);
            if (supervisorSpeaker != null) supervisorSpeaker.text = "";
            if (supervisorBody != null) supervisorBody.text = "";
        }
        private void ClearPress() { pressedTarget = -2; outsidePressed = outsideDragged = false; dragging = false; }
        private void HideUntilReady()
        {
            HideSupervisorDialogue();
            if (supervisor != null) supervisor.gameObject.SetActive(false);
            if (cartAndBag != null) cartAndBag.SetActive(false);
            if (ui != null) ui.gameObject.SetActive(false);
        }
        private void RestoreAuthored()
        {
            if (!captured) return;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null) { bones[i].localPosition = bonePositions[i]; bones[i].localRotation = boneRotations[i]; }
            if (supervisor != null)
            {
                supervisor.localPosition = supervisorPosition; supervisor.localRotation = supervisorRotation;
                supervisor.gameObject.SetActive(supervisorActive);
            }
            if (supervisorAnimator != null) supervisorAnimator.enabled = animatorEnabled;
            if (bagFlap != null) bagFlap.localRotation = flapRotation;
            for (int i = 0; i < letters.Length; i++)
            {
                var l = letters[i]; if (l?.root == null) continue;
                l.root.localPosition = l.position; l.root.localRotation = l.rotation; l.root.localScale = l.scale;
                l.root.gameObject.SetActive(l.active); l.collected = l.memoSeen = false;
                if (l.collider != null) l.collider.enabled = originalColliders[i];
            }
            if (bagCollider != null) bagCollider.enabled = true;
            if (cartAndBag != null) cartAndBag.SetActive(cartActive);
        }
        private void Cancel()
        {
            PresentationCancelled?.Invoke();
            bool wasActive = stage != S06Stage.Waiting;
            if (wasActive && seatedWorkers != null) seatedWorkers.SetS06Working(false);
            hold?.Dispose(); hold = null; inspectionLease?.Dispose(); inspectionLease = null;
            selected = -1; generation = -1; stage = S06Stage.Waiting; elapsed = 0f;
            ClearPress(); snapping = stowing = false; standingPlaced = loadSubmitted = false;
            RestoreAuthored(); HideUntilReady(); ShowPrompt(null);
            if (!wasActive) return;
            if (door != null) door.Restore();
            if (modes != null) modes.Sit(modes.seatPose, false);
            if (opening != null && opening.audioFeedback != null) opening.audioFeedback.SetOfficeActive(false);
        }
        private void ResetForRun()
        { Cancel(); consumedGeneration = -1; EntryCount = LoadCount = 0; }

    }
}
