using ImPossible.Shared;
using System;
using System.Collections;
using ImPossible.Localization;
using ImPossible.Shared.Capture;
using ImPossible.Shared.Dialogue;
using ImPossible.Shared.Interaction;
using ImPossible.Shared.Session;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ImPossible.CompactDistrict.Q1
{
    [DefaultExecutionOrder(-100)]
    public sealed class Q1DeliveryController : MonoBehaviour
    {
        [Header("Henry / Clara story reading time")]
        [SerializeField, Min(0.01f)] private float elderSecondsPerCharacter = .065f;
        [SerializeField, Min(2f)] private float elderMaximumLineSeconds = 15f;
        [SerializeField] private float[] elderLineSeconds = new float[20];

        private enum Stage { Inactive, Searching, LetterInspect, MailboxTalking, DoorReady, DoorOpening, Talking, CapturePending, DoorReturning, Complete }

        [Header("CompactDistrict entry")]
        [SerializeField] private CompactDistrictTestPlayer player;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform spawnPoint;
        [Tooltip("Saved scene intro. Gameplay entry waits for this sequence on every Street start/restart.")]
        [SerializeField] private StreetChapterTwoIntroController chapterTwoIntro;
        [Tooltip("Legacy ten-picture presentation, used only by explicit development preview.")]
        [SerializeField] private StreetChapterTwoEndingController chapterTwoEnding;
        [Tooltip("Formal S07/V08 placeholder and same-run Ch3 entry after both deliveries.")]
        [SerializeField] private StreetChapterThreeHandoffController chapterThreeHandoff;
        public StreetAudioFeedback audioFeedback;

        [Header("NPC dialogue audio")]
        [SerializeField] private AudioSource npcVoiceSource;

        [Header("Street models")]
        [SerializeField] private Transform laundryBuilding;
        [FormerlySerializedAs("convenienceBuilding")]
        [FormerlySerializedAs("convenienceStore")]
        [SerializeField] private Transform convenienceStoreBuilding;
        [SerializeField] private Transform apartmentBuilding;

        [SerializeField] private Transform laundryDoor;
        [FormerlySerializedAs("convenienceDoor")]
        [FormerlySerializedAs("convenienceEntrance")]
        [SerializeField] private Transform convenienceStoreDoor;
        [SerializeField] private Transform apartmentDoor;


        [Tooltip("Laundry boss standing pose. Copies this Transform's world position and full rotation exactly.")]
        [FormerlySerializedAs("laundryEntrance")]
        [SerializeField] private Transform laundryStandingPoint;
        [SerializeField] private Transform laundryPlayerStandingPoint;
        [SerializeField] private Transform conveniencePlayerStandingPoint;
        [SerializeField] private Transform apartmentPlayerStandingPoint;
        [Tooltip("Convenience store boss standing pose during interaction. Copies world position and full rotation exactly.")]
        [SerializeField] private Transform convenienceStoreStandingPoint;
        [Tooltip("Former projectionist standing pose during apartment delivery. Copies world position and full rotation exactly.")]
        [SerializeField] private Transform apartmentStandingPoint;


        [Header("Street characters(NPCs)")]
        [Tooltip("Existing convenience store owner NPC used for the shop door interaction.")]
        [SerializeField] private Transform q1ConvStoreBoss;
        [Tooltip("Existing laundry owner NPC used for the laundry dialogue.")]
        [SerializeField] private Transform q1LaundryBoss;
        [Tooltip("Existing former theatre projectionist NPC used for the apartment delivery scene.")]
        [SerializeField] private Transform q1OldMan;

        [Header("Optional NPC bone overrides")]
        [Tooltip("Usually empty for Humanoid models. Assign semantic bones here for a custom rig.")]
        [SerializeField] private NpcBoneBindings projectionistBones = new NpcBoneBindings();
        [SerializeField] private NpcBoneBindings laundryBones = new NpcBoneBindings();

        [Header("Laundry owner animation")]
        [SerializeField] private LaundryOwnerAnimation.Settings laundryAnimationSettings = new LaundryOwnerAnimation.Settings();

        [Header("Convenience owner animation")]
        [SerializeField] private ConvenienceOwnerAnimation.Settings convenienceAnimationSettings = new ConvenienceOwnerAnimation.Settings();
        [Tooltip("Optional indoor start. Leave empty to derive it from the closed doorway and standing point facing.")]
        [SerializeField] private Transform convenienceEntranceStart;
        [Tooltip("Optional point in the door opening. Must be outside the NPC hierarchy.")]
        [SerializeField] private Transform convenienceDoorwayPoint;

        [Header("Projectionist interaction animation")]
        [SerializeField] private NpcInteractionAnimation.Settings projectionistAnimationSettings = new NpcInteractionAnimation.Settings();
        [Tooltip("Q2 letter model with its finished materials. The projectionist holds an independent runtime copy.")]
        [SerializeField] private GameObject projectionistLetterTemplate;
        [Tooltip("Optional indoor start, outside the old man's hierarchy. Empty derives it from the closed door.")]
        [SerializeField] private Transform projectionistEntranceStart;
        [Tooltip("Optional point through the apartment doorway, outside the NPC hierarchy.")]
        [SerializeField] private Transform projectionistDoorwayPoint;
        [Tooltip("Optional explicit old theatre/sign look target for the projectionist's memory. Empty uses a small recall turn.")]
        [SerializeField] private Transform theatreLookTarget;

        [Header("Scene interaction colliders")]
        [Tooltip("Laundry door Collider used only as a fallback for NPC placement, not for interaction.")]
        [SerializeField] private Collider laundryDoorCollider;
        [Tooltip("Assign an enabled Collider on the Laundry owner NPC or its children. When empty, uses the NPC's existing Collider.")]
        [SerializeField] private Collider laundryOwnerCollider;
        [Tooltip("Assign the NEW Convenience Store door's enabled scene Collider. Trigger colliders are supported; never auto-binds old Conv.")]
        [SerializeField] private Collider convenienceDoorCollider;
        [SerializeField] private Collider mailboxCollider;
        [Tooltip("Assign the apartment entrance door's enabled scene Collider. Trigger colliders are supported.")]
        [SerializeField] private Collider apartmentDoorCollider;
        [Tooltip("Optional trigger over the whole double door, used only to detect the E prompt. " +
            "The hinged door Collider above still drives the swing, the doorway and the old man's route.")]
        [SerializeField] private Collider apartmentDoorInteractionArea;
        [Tooltip("Optional existing theatre sign Collider. Leave empty when the sign is not configured.")]
        [SerializeField] private Collider theatreSignCollider;

        [Header("World interaction tag (assigned in the Street scene)")]
        [SerializeField] private StreetWorldInteractionTags worldInteractionTags;

        [Header("Prototype entry; only active in Editor or Development Build")]
        [SerializeField] private bool standaloneDevelopment = true;
        [Header("Free-order district deliveries")]
        [SerializeField] private Texture2D q2HoldStamp;
        [Tooltip("The saved Canvas Hub in this scene. UI is not generated at runtime.")]
        [SerializeField] private DistrictDeliveryHub deliveryHub;
        public UnityEngine.Events.UnityEvent districtReadyForS07 = new UnityEngine.Events.UnityEvent();
        [Header("Prototype distances and hints")]
        [SerializeField, Min(1f)] private float searchRadius = 20f;
        [SerializeField, Min(0.5f)] private float interactionDistance = 3f;
        [SerializeField, Min(1f)] private float conversationRadius = 5f;
        [SerializeField, Min(0f)] private float laundryHintAfter = 60f;
        [SerializeField, Min(0f)] private float mailboxHintAfterLaundry = 30f;

        [Header("Chapter two laundry reminder")]
        [SerializeField, Min(0f)] private float laundryReminderAfter = 240f;
        [SerializeField, Min(0.1f)] private float laundryReminderSeconds = 6f;
        private DistrictDeliveryHub reminderHub;
        private int reminderEntry, reminderGeneration, reminderScene;
        private double reminderElapsed, reminderLastTick;
        private bool reminderStarted, reminderConsumed, reminderShowing, laundryConversationStarted;

        [Header("Placement relative to building fronts")]
        [SerializeField] private float fatherSideOffset = 0.21f;
        [SerializeField] private float fatherFrontOffset = 0.36f;
        [SerializeField] private float laundryOwnerFrontOffset = 0.8f;

        public event Action<string> QuestCompleted;
        public ImPossible.Shared.PlayerControlGate ControlGate => controlGate;
        public bool IsStoryBusy => stage == Stage.Inactive ||
            stage == Stage.MailboxTalking || stage == Stage.LetterInspect || stage == Stage.DoorOpening || stage == Stage.Talking ||
            stage == Stage.CapturePending || clueTalking || completionLease != null || exitTransitionLease != null ||
            inspection != null && inspection.IsOpen || StreetChapterTwoEndingController.BlocksFor(this) ||
            StreetChapterThreeHandoffController.BlocksFor(this);
        public bool BlocksExplorationFeedback => IsStoryBusy || previewImage != null && previewImage.gameObject.activeInHierarchy;
        /// <summary>The Delivery successful popup is waiting for its button.</summary>
        public bool IsDeliverySuccessOpen => completionLease != null;
        public GameObject NavigationRoot => navigation == null ? null : navigation.gameObject;
        public void NotifyDistrictReady()
        {
            ResetLaundryReminder();
            districtReadyForS07.Invoke();
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public bool CanPreviewEnding => Application.isPlaying && CompactDistrictDemoController.ShowEndingFor(this) && isActiveAndEnabled &&
            chapterTwoEnding != null && chapterTwoEnding.isActiveAndEnabled &&
            chapterTwoEnding.gameObject.scene == gameObject.scene && controlGate != null && !IsStoryBusy &&
            !StreetChapterTwoIntroController.BlocksFor(this) && (deliveryHub == null || !deliveryHub.IsEntryBusy);

        public bool TryPreviewEnding()
        {
            if (!CanPreviewEnding || !controlGate.Allows(ImPossible.Shared.ControlChannels.All)) return false;
            chapterTwoEnding.Cancel();
            if (!chapterTwoEnding.Play(controlGate)) return false;
            // Preview owns the exit presentation without writing either delivery's completion flags.
            // In particular, the ordinary not-ready exit must not cancel this preview next frame.
            exitTransitionHandedOff = true;
            exitTransitionElapsed = 0f;
            return true;
        }
#endif
        public void EnterDistrictFromS06()
        {
            DistrictDeliverySession.EnterFromS06();
            EnterCurrentSession();
        }
        private ImPossible.Shared.PlayerControlGate controlGate;
        private ImPossible.Shared.PlayerControlGate.Lease inspectionLease;
        private ImPossible.Shared.PlayerControlGate.Lease mailboxDialogueLease;
        private Coroutine mailboxLookRoutine;
        [SerializeField] private DistrictStampedLetterInspectionController deliveryInspection;
        [Header("Chapter tutorial")]
        [SerializeField, Tooltip("Tut: practice opening and closing both letters before exploring.")] private bool enableTutorial = true;
        internal bool CanRunEntryTutorial => started && isActiveAndEnabled && stage == Stage.Inactive &&
            sessionGeneration == GameSessionState.Generation;

        private Stage stage = Stage.Inactive;
        private GameObject runtimeRoot;
        private GameObject theatreProxy;
        private Transform mailboxFlap;
        private Quaternion mailboxFlapRestRotation;
        private GameObject envelopeProxy;
        private GameObject convenienceOwner;
        private GameObject elder;
        private GameObject cleaner;
        private GameObject heldLetter;
        private Transform elderHead;
        private Quaternion elderHeadRestRotation;
        private Transform door;
        private ObjectPose fatherOriginalPose;
        private ObjectPose daughterOriginalPose;
        private ObjectPose convenienceOriginalPose;
        private ArmPose fatherArms;
        private ArmPose daughterArms;
        private ArmPose convenienceArms;
        private LaundryOwnerAnimation laundryAnimation;
        private ConvenienceOwnerAnimation convenienceAnimation;
        private NpcInteractionAnimation projectionistAnimation;
        private bool projectionistUsingFallback;
        private bool laundryClueActive;
        private bool convenienceClueActive;
        private bool convenienceUsingFallback;
        private bool hasOriginalPoses;
        private bool fatherOriginalActive;
        private bool daughterOriginalActive;
        private bool convenienceOriginalActive;
        private Quaternion closedDoorRotation;
        private Quaternion apartmentOpenRotation;
        private Quaternion convenienceClosedRotation;
        private Quaternion convenienceOpenRotation;
        private Vector3 convenienceFront;
        private Transform clueAnchor;
        private Coroutine clueRoutine;
        private int clueAttempt;
        private bool convenienceVisitActive;
        private Vector3 convenienceOutsidePosition;
        private Quaternion convenienceOutsideRotation;
        private Vector3 elderOutsidePosition;
        private Quaternion elderOutsideRotation;
        private AudioSource knockAudio;
        private AudioClip knockClip;
        private Q1NavigationPresenter navigation;
        private ObjectInspectionPresenter inspection;
        private InspectionInputAdapter input = new InspectionInputAdapter();
        private DialogueSequencePlayer dialogue;
        private DialogueSequencePlayer.AdvanceInput npcAdvanceInput;
        private DialogueSequencePlayer.AdvanceInput selfAdvanceInput;
        private SubtitlePresenter subtitles;
        private TextMeshProUGUI npcText;
        private TextMeshProUGUI cornerText;
        private TextMeshProUGUI interactionText;
        private CanvasGroup overlayContent;
        [SerializeField] private DistrictConversationPanel conversationPanel;
        internal DistrictConversationPanel ConversationPanel => conversationPanel;
        private ImPossible.Shared.PlayerControlGate.Lease conversationLease;
        private Transform conversationLookTarget;
        private GameObject completionPanel;
        private TextMeshProUGUI completionTitle, completionHint;
        private UnityEngine.UI.Button completionNextButton;
        private MonoBehaviour completionOwner;
        private Action completionContinued;
        private ImPossible.Shared.PlayerControlGate.Lease completionLease;
        private bool completionClickArmed;
        private bool completionPointerPressed;
        private const float ExitTransitionDelay = 5f;
        private const float ExitTransitionFadeSeconds = .6f;
        private CanvasGroup exitTransitionContent;
        private ImPossible.Shared.PlayerControlGate.Lease exitTransitionLease;
        private float exitTransitionElapsed;
        private bool exitTransitionHandedOff;
        private bool introHudHidden, introNavigationWasActive;
        private float introOverlayAlpha;
        private int entrySerial;
        private RawImage previewImage;
        private string previewId;
        private TextMeshPro proxyText;
        private string proxyKey;
        private bool started;
        private bool letterOwned = true;
        private bool mailboxImageProvisional;
        private bool doorImageProvisional;
        private bool clueTalking;
        private bool apartmentVisitActive;
        private float searchElapsed;
        private int attemptId;
        private int sessionGeneration;
        private Coroutine doorRoutine;
        private Coroutine returnRoutine;

        private void Awake()
        {
            if (player == null) player = GetComponent<CompactDistrictTestPlayer>();
            if (worldCamera == null) worldCamera = GetComponentInChildren<Camera>();
            if (player == null || worldCamera == null || spawnPoint == null ||
                q1ConvStoreBoss == null || q1LaundryBoss == null || q1OldMan == null)
            {
                Debug.LogError("Q1 needs Player, World Camera, Spawn Point and the three scene NPCs: Convenience Store Boss, Laundry Boss and Old Man (former projectionist). Assign door Colliders separately.", this);
                enabled = false;
                return;
            }
            // Q1 may live on a child object; movement, pause and story must share the player's gate.
            controlGate = player.ControlGate;
            if (controlGate == null) controlGate = player.gameObject.AddComponent<ImPossible.Shared.PlayerControlGate>();
            // Existing saved Street scenes gain the formal exit without rewriting their authored hierarchy.
            // A saved component/reference takes precedence, so its Inspector settings remain configurable.
            if (chapterThreeHandoff == null) chapterThreeHandoff = GetComponent<StreetChapterThreeHandoffController>();
            if (chapterThreeHandoff == null) chapterThreeHandoff = gameObject.AddComponent<StreetChapterThreeHandoffController>();
            if (MailboxColliderReady)
            {
                mailboxFlap = FindDescendant(mailboxCollider.transform, "Door_Mailbox_302_Right");
                if (mailboxFlap != null) mailboxFlapRestRotation = mailboxFlap.localRotation;
            }
            fatherOriginalPose = new ObjectPose(q1OldMan);
            daughterOriginalPose = new ObjectPose(q1LaundryBoss);
            convenienceOriginalPose = new ObjectPose(q1ConvStoreBoss);
            fatherOriginalActive = q1OldMan.gameObject.activeSelf;
            daughterOriginalActive = q1LaundryBoss.gameObject.activeSelf;
            convenienceOriginalActive = q1ConvStoreBoss.gameObject.activeSelf;
            hasOriginalPoses = true;
        }

        private void OnEnable()
        {
            GameSessionState.SessionReset += OnSessionReset;
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            MemoryCaptureService.ImageChanged += OnImageChanged;
            if (started)
            {
                BuildRuntime();
                EnterCurrentSession();
            }
        }

        private void Start()
        {
            if (!enabled) return;
            started = true;
            BuildRuntime();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (standaloneDevelopment)
            {
                RestartPrototype();
                return;
            }
#endif
            GameSessionState.Bind();
            EnterCurrentSession();
        }

        private void Update()
        {
            TickLaundryReminder();
            if (exitTransitionLease != null || StreetChapterTwoEndingController.BlocksInputFor(this) ||
                StreetChapterThreeHandoffController.BlocksFor(this)) return;
            if (completionLease != null)
            {
                UpdateDeliverySuccess();
                return;
            }
            // Developer restart remains available during the intro; all other input waits.
            if (CompactDistrictDemoController.BlocksMenuInputFor(this)) return;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (standaloneDevelopment && keyboard != null && keyboard.f5Key.wasPressedThisFrame)
            {
                RestartPrototype();
                return;
            }
            if (StreetChapterTwoIntroController.BlocksInputFor(this) || deliveryHub != null && deliveryHub.IsEntryBusy ||
                controlGate != null && controlGate.InputConsumed) return;
            if (standaloneDevelopment && keyboard != null && keyboard.f7Key.wasPressedThisFrame)
                ShowPreview(MemoryCaptureService.Q1Mailbox);
            if (standaloneDevelopment && keyboard != null && keyboard.f8Key.wasPressedThisFrame)
                ShowPreview(MemoryCaptureService.Q1Door);
            if (standaloneDevelopment && keyboard != null && keyboard.f9Key.wasPressedThisFrame)
                HidePreview();
#endif
            if (StreetChapterTwoIntroController.BlocksInputFor(this) || deliveryHub != null && deliveryHub.IsEntryBusy ||
                controlGate != null && controlGate.InputConsumed) return;
            // This check precedes inspection input's early return and its existing control lease.
            if (convenienceClueActive && (clueAnchor == null || convenienceOwner == null ||
                convenienceVisitActive && (convenienceOwner == null || !convenienceOwner.activeInHierarchy ||
                    convenienceAnimation != null && convenienceAnimation.WasInterrupted)))
                CancelClue();
            if (convenienceVisitActive && convenienceOwner != null && convenienceOwner.activeInHierarchy &&
                !convenienceUsingFallback && (convenienceAnimation == null || convenienceAnimation.IsUnavailable))
                PresentConvenienceFallback();
            // Check before input/inspection early returns; an interrupted reception must never commit.
            if ((stage == Stage.DoorOpening || stage == Stage.Talking || stage == Stage.CapturePending) &&
                (!ValidAttempt(attemptId, sessionGeneration) ||
                    apartmentVisitActive && (elder == null || !elder.activeInHierarchy ||
                        !projectionistUsingFallback && (projectionistAnimation == null || !projectionistAnimation.IsControlling))))
                CancelAttempt();
            if (stage == Stage.Complete &&
                apartmentVisitActive && DistanceToDoor() > conversationRadius)
                StartReturnHome(true);
            // Return owns the open door and actor until both the walk and closing swing finish.
            if (stage == Stage.DoorReturning)
            {
                if (interactionText != null) interactionText.text = string.Empty;
                return;
            }
            if (inspection != null && inspection.IsOpen)
            {
                bool escapePauses = CompactDistrictDemoController.UsesEscapePause(this);
                if (interactionText != null) interactionText.text = LocalizationManager.Get(
                    escapePauses ? "q1.prompt.close_inspection.click" : "q1.prompt.close_inspection");
                if (!escapePauses && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                {
                    input.ConsumeEscape();
                    inspection.RequestClose();
                }
                else if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    inspection.RequestClose();
                return;
            }
            if (convenienceVisitActive && !clueTalking && convenienceStoreDoor != null &&
                (Vector3.Distance(player.transform.position, convenienceStoreDoor.position) > conversationRadius ||
                    convenienceOwner == null || !convenienceOwner.activeInHierarchy ||
                    convenienceAnimation != null && convenienceAnimation.WasInterrupted))
                CloseConvenienceDoor();
            if (laundryClueActive && (q1LaundryBoss == null || !q1LaundryBoss.gameObject.activeInHierarchy))
                CancelClue();
            if (controlGate != null && (!controlGate.Allows(ImPossible.Shared.ControlChannels.Interact) || controlGate.InputConsumed))
            {
                if (interactionText != null) interactionText.text = string.Empty;
                return;
            }

            if (stage == Stage.DoorOpening || stage == Stage.Talking || stage == Stage.CapturePending)
            {
                if (interactionText != null) interactionText.text = string.Empty;
                return;
            }
            if (stage == Stage.Complete)
            {
                if (interactionText != null) interactionText.text = string.Empty;
                return;
            }
            if (clueTalking)
            {
                if (interactionText != null) interactionText.text = string.Empty;
                if (clueAnchor == null || Vector3.Distance(player.transform.position, clueAnchor.position) > conversationRadius)
                    CancelClue();
                return;
            }
            if (stage == Stage.Searching)
            {
                searchElapsed += Time.deltaTime;
                bool laundryDone = GameSessionState.GetFlag(GameSessionState.Q1TalkedLaundry);
                bool directionsDone = GameSessionState.GetFlag(GameSessionState.Q1TalkedConvenience);
                navigation.SetHints(!laundryDone && searchElapsed >= laundryHintAfter,
                    directionsDone && MailboxColliderReady && searchElapsed >= mailboxHintAfterLaundry);
            }

            if (stage != Stage.Searching && stage != Stage.DoorReady)
            {
                if (interactionText != null) interactionText.text = string.Empty;
                return;
            }
            // The configured Street selector owns the single prompt and E dispatch for both quests.
            // Other prototype scenes retain their existing interaction until explicitly configured.
            if (worldInteractionTags != null)
            {
                if (interactionText != null) interactionText.text = string.Empty;
                return;
            }
            bool found = TryFindTarget(out Q1TargetKind target) &&
                (target != Q1TargetKind.Door302 || CanStartDoorAttempt);
            if (interactionText != null)
            {
                bool showPrompt = found && (target != Q1TargetKind.ConvenienceDoor || LaundryConfirmed) &&
                    (target != Q1TargetKind.Mailbox || DirectionsConfirmed);
                string promptKey = showPrompt ?
                    target == Q1TargetKind.Mailbox || target == Q1TargetKind.Theatre ? "q1.prompt.inspect" :
                    target == Q1TargetKind.LaundryOwner ? "q1.prompt.talk" : "q1.prompt.knock" : null;

                interactionText.text = promptKey == null ? string.Empty : LocalizationManager.Get(promptKey);
            }
            if (!found || keyboard == null || !keyboard.eKey.wasPressedThisFrame) return;
            if (interactionText != null) interactionText.text = string.Empty;
            BeginWorldInteraction(target);
        }

        internal bool TryGetWorldInteraction(Q1TargetKind target, out Collider collider, out float range,
            out string actionKey)
        {
            collider = InteractionCollider(target);
            range = interactionDistance;
            actionKey = target == Q1TargetKind.Mailbox || target == Q1TargetKind.Theatre ? "street.action.inspect" :
                target == Q1TargetKind.LaundryOwner ? "street.action.talk" : "street.action.knock";
            if (!started || !isActiveAndEnabled || !player.CursorLocked || player.InputSuppressed ||
                controlGate == null || controlGate.InputConsumed ||
                !controlGate.Allows(ImPossible.Shared.ControlChannels.All) || BlocksExplorationFeedback ||
                CompactDistrictDemoController.BlocksInputFor(this) || StreetChapterTwoIntroController.BlocksFor(this) ||
                deliveryHub != null && deliveryHub.IsEntryBusy ||
                stage != Stage.Searching && stage != Stage.DoorReady || !IsTargetColliderReady(collider)) return false;
            if (target == Q1TargetKind.ConvenienceDoor && !LaundryConfirmed ||
                target == Q1TargetKind.Mailbox && !DirectionsConfirmed ||
                target == Q1TargetKind.Door302 && !CanStartDoorAttempt ||
                target == Q1TargetKind.Theatre && stage != Stage.Searching) return false;
            return true;
        }

        // The scene selector revalidates before consuming input and entering this existing business path.
        internal void BeginWorldInteraction(Q1TargetKind target)
        {
            switch (target)
            {
                case Q1TargetKind.Mailbox:
                    TalkAtMailbox();
                    break;
                case Q1TargetKind.ConvenienceDoor:
                    StartConvenienceAttempt();
                    break;

                case Q1TargetKind.LaundryOwner:
                    TalkToLaundryOwner();
                    break;
                case Q1TargetKind.Door302:
                    // The shops supplied room 302; this collider is the shared apartment entrance.
                    StartDoorAttempt();
                    break;
                case Q1TargetKind.Theatre:
                    OpenTheatreSign();
                    break;
            }
        }

        private GameObject[] CaptureHiddenRoots() => new[]
        {
            navigation != null ? navigation.gameObject : null,
            worldInteractionTags != null ? worldInteractionTags.CaptureHiddenRoot : null
        };

        private bool TryFindTarget(out Q1TargetKind target)
        {
            target = default;
            if (!player.CursorLocked || worldCamera == null) return false;
            var hits = Physics.RaycastAll(worldCamera.transform.position, worldCamera.transform.forward,
                interactionDistance, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(player.transform)) continue;
                if (IsTargetColliderReady(hit.collider))
                {
                    if (hit.collider == laundryOwnerCollider) target = Q1TargetKind.LaundryOwner;
                    else if (hit.collider == convenienceDoorCollider) target = Q1TargetKind.ConvenienceDoor;
                    else if (hit.collider == mailboxCollider) target = Q1TargetKind.Mailbox;
                    else if (hit.collider == apartmentDoorCollider || hit.collider == apartmentDoorInteractionArea)
                        target = Q1TargetKind.Door302;
                    else target = Q1TargetKind.Theatre;
                    return target != Q1TargetKind.Theatre || stage == Stage.Searching;
                }
                // Unbound triggers do not obstruct an interaction; solid scenery still does.
                if (!hit.collider.isTrigger) break;
            }
            return false;
        }

        private static bool IsSceneColliderReady(Collider collider) => collider != null &&
            collider.gameObject.scene.IsValid() && collider.gameObject.scene.isLoaded &&
            collider.enabled && collider.gameObject.activeInHierarchy;

        private bool IsTargetColliderReady(Collider collider)
        {
            if (!IsSceneColliderReady(collider)) return false;
            int bindings = (collider == laundryOwnerCollider && q1LaundryBoss != null &&
                collider.transform.IsChildOf(q1LaundryBoss) ? 1 : 0) +
                (collider == convenienceDoorCollider ? 1 : 0) +
                (collider == mailboxCollider ? 1 : 0) +
                (collider == apartmentDoorCollider || collider == apartmentDoorInteractionArea ? 1 : 0) +
                (collider == theatreSignCollider ? 1 : 0);
            return bindings == 1;
        }

        // Only the E prompt uses the larger door area; swing, doorway and route positions keep the hinged door Collider.
        private Collider InteractionCollider(Q1TargetKind kind) =>
            kind == Q1TargetKind.Door302 && IsSceneColliderReady(apartmentDoorInteractionArea)
                ? apartmentDoorInteractionArea : TargetCollider(kind);

        private Collider TargetCollider(Q1TargetKind kind)
        {
            switch (kind)
            {
                case Q1TargetKind.LaundryOwner: return laundryOwnerCollider;
                case Q1TargetKind.ConvenienceDoor: return convenienceDoorCollider;
                case Q1TargetKind.Mailbox: return mailboxCollider;
                case Q1TargetKind.Door302: return apartmentDoorCollider;
                default: return theatreSignCollider;
            }
        }

        private void ValidateTargetBindings()
        {
            foreach (Q1TargetKind kind in Enum.GetValues(typeof(Q1TargetKind)))
            {
                Collider collider = TargetCollider(kind);
                if (kind == Q1TargetKind.Theatre && collider == null) continue;
                if (!IsTargetColliderReady(collider))
                    Debug.LogWarning($"Q1 {kind}: assign a unique, enabled scene Collider. Only this target is unavailable.", this);
            }
        }

        private static Transform BoundDoor(Collider collider, Transform hinge)
        {
            if (!IsSceneColliderReady(collider)) return null;
            return hinge != null && collider.transform.IsChildOf(hinge) ? hinge : collider.transform;
        }

        public void RestartPrototype()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!standaloneDevelopment) return;
            GameSessionState.BeginNewGame();
            GameSessionState.SetFlag(GameSessionState.BagEquipped, true);
            letterOwned = true;
            player.ResetPose(spawnPoint);
            EnterCurrentSession();
#endif
        }

        private void OnSessionReset(int generation)
        {
            ++entrySerial;
            StreetChapterTwoIntroController.CancelFor(this);
            sessionGeneration = generation;
            if (!started) return;
            ResetPresentation();
            letterOwned = true;
            player.ResetPose(spawnPoint);
            stage = Stage.Inactive;
        }

        private void EnterCurrentSession()
        {
            int token = ++entrySerial;
            StreetChapterTwoIntroController.CancelFor(this);
            ResetPresentation();
            stage = Stage.Inactive;
            sessionGeneration = GameSessionState.Bind();
            int generation = sessionGeneration;
            int sceneHandle = gameObject.scene.handle;
            if (chapterTwoIntro != null && chapterTwoIntro.isActiveAndEnabled &&
                chapterTwoIntro.gameObject.scene == gameObject.scene)
            {
                SetIntroHudVisible(false);
                chapterTwoIntro.Play(controlGate, outcome =>
                {
                    if (!isActiveAndEnabled || !started || token != entrySerial ||
                        generation != GameSessionState.Generation || gameObject.scene.handle != sceneHandle) return;
                    ResumeCurrentSession();
                });
                return;
            }
            if (gameObject.scene.name == "CompactDistrict_dev")
                Debug.LogError("STREET_CH2_INTRO: Q1 Chapter Two Intro reference is missing, disabled or in another scene. Resuming original Street entry.", this);
            ResumeCurrentSession();
        }

        // Only the current entry's normal completion or failure recovery reaches the original task branch.
        private void ResumeCurrentSession()
        {
            DistrictDeliverySession.InitializeCarriedLetters();
            if (!GameSessionState.GetFlag(GameSessionState.BagEquipped))
            {
                stage = Stage.Inactive;
                Debug.LogWarning("Q1 waits for FLAG_BAG_EQUIPPED from the formal S06 entry.", this);
                return;
            }
            int token = entrySerial;
            int generation = sessionGeneration;
            int sceneHandle = gameObject.scene.handle;
            SetIntroHudVisible(false);
            void FinishEntry()
            {
                if (!isActiveAndEnabled || !started || token != entrySerial ||
                    generation != GameSessionState.Generation || gameObject.scene.handle != sceneHandle) return;
                SetIntroHudVisible(true);
                ResumeGameplay();
            }
            if (enableTutorial && deliveryHub != null)
            {
                reminderHub = deliveryHub;
                reminderEntry = entrySerial;
                reminderGeneration = sessionGeneration;
                reminderScene = gameObject.scene.handle;
                reminderHub.EntryConfirmed += OnHubEntryConfirmed;
                deliveryHub.BeginEntry(controlGate, deliveryInspection, FinishEntry);
            }
            else
            {
                deliveryHub?.CancelEntry();
                if (enableTutorial) Debug.LogError("Q1: saved Delivery Hub missing; skipping damaged entry presentation.", this);
                controlGate?.ConsumeInput();
                FinishEntry();
            }
        }

        private void ResumeGameplay()
        {
            if (GameSessionState.GetFlag(GameSessionState.Q1Complete))
            {
                stage = Stage.Complete;
                letterOwned = false;
                navigation.SetComplete();
                return;
            }
            EnterSearchOrDoor();
        }

        private void EnterSearchOrDoor()
        {
            if (MailboxConfirmed)
            {
                stage = Stage.DoorReady;
                navigation.SetDoorReady();
            }
            else
            {
                stage = Stage.Searching;
                searchElapsed = 0f;
                navigation.SetSearching();
            }
        }

        private void TalkAtMailbox()
        {
            if (!MailboxColliderReady || !DirectionsConfirmed || conversationPanel == null || !conversationPanel.IsConfigured) return;
            bool alreadyConfirmed = MailboxConfirmed;
            stage = Stage.MailboxTalking;
            mailboxImageProvisional = false;
            BeginClue(mailboxCollider.transform);
            int operation = clueAttempt, generation = sessionGeneration;
            mailboxDialogueLease = controlGate.Acquire(ImPossible.Shared.ControlChannels.All,
                ImPossible.Shared.SharedCursorPolicy.Locked);
            if (!alreadyConfirmed)
            {
                // Record the real mailbox without placing an inspection proxy in front of the camera.
                CaptureResult result = MemoryCaptureService.Capture(MemoryCaptureService.Q1Mailbox,
                    worldCamera, CaptureHiddenRoots(), generation);
                mailboxImageProvisional = result == CaptureResult.Success;
            }
            if (!ValidMailboxDialogue(operation, generation)) return;
            if (!alreadyConfirmed && !mailboxImageProvisional)
            {
                clueTalking = false;
                ReleaseMailboxDialogueInput();
                EnterSearchOrDoor();
                return;
            }
            PlayMailboxLines(operation, generation, alreadyConfirmed);
        }

        private void PlayMailboxLines(int operation, int generation, bool alreadyConfirmed)
        {
            DialogueLine[] lines = Lines("DLG_Q1_MAILBOX_", 1, 2);
            lines[1].cueId = "look-apartment-door";
            dialogue.Play(lines, "npc", "Q1-mailbox", cue =>
            {
                if (cue != "look-apartment-door" || !ValidMailboxDialogue(operation, generation)) return;
                mailboxLookRoutine = StartCoroutine(TurnFromMailboxToDoor(operation, generation));
            }, () =>
            {
                if (!ValidMailboxDialogue(operation, generation))
                {
                    ReleaseMailboxDialogueInput();
                    return;
                }
                clueTalking = false;
                ReleaseMailboxDialogueInput();
                if (alreadyConfirmed || mailboxImageProvisional)
                    GameSessionState.SetFlag(GameSessionState.Q1SawMailbox, true);
                mailboxImageProvisional = false;
                EnterSearchOrDoor();
            }, () =>
            {
                ReleaseMailboxDialogueInput();
                if (mailboxImageProvisional)
                {
                    MemoryCaptureService.Remove(MemoryCaptureService.Q1Mailbox);
                    mailboxImageProvisional = false;
                }
                if (isActiveAndEnabled && stage == Stage.MailboxTalking && operation == clueAttempt &&
                    generation == sessionGeneration && generation == GameSessionState.Generation)
                {
                    clueTalking = false;
                    EnterSearchOrDoor();
                }
            }, advance: selfAdvanceInput);
        }

        private bool ValidMailboxDialogue(int operation, int generation) => isActiveAndEnabled &&
            stage == Stage.MailboxTalking && clueTalking && operation == clueAttempt &&
            generation == sessionGeneration && generation == GameSessionState.Generation;

        private IEnumerator TurnFromMailboxToDoor(int operation, int generation)
        {
            if (!IsSceneColliderReady(apartmentDoorCollider) && door == null) yield break;
            Vector3 target = IsSceneColliderReady(apartmentDoorCollider)
                ? apartmentDoorCollider.bounds.center : door.position;
            Vector3 direction = target - worldCamera.transform.position;
            if (direction.sqrMagnitude < 0.0001f) yield break;
            Quaternion from = worldCamera.transform.rotation;
            Quaternion to = Quaternion.LookRotation(direction, Vector3.up);
            const float duration = 0.65f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (!ValidMailboxDialogue(operation, generation)) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                player.SetViewRotation(Quaternion.Slerp(from, to, t));
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (ValidMailboxDialogue(operation, generation)) player.SetViewRotation(to);
            mailboxLookRoutine = null;
        }

        private void ReleaseMailboxDialogueInput()
        {
            if (mailboxLookRoutine != null) StopCoroutine(mailboxLookRoutine);
            mailboxLookRoutine = null;
            if (mailboxDialogueLease == null) return;
            mailboxDialogueLease.Dispose();
            mailboxDialogueLease = null;
            controlGate?.ConsumeInput();
        }

        private void OpenTheatreSign()
        {
            int generation = sessionGeneration;
            OpenInspection(theatreProxy, "OST_Q1_THEATRE_SIGN_TITLE", () => { }, () =>
            {
                ReleaseInspectionInput();
                if (!isActiveAndEnabled || stage != Stage.Searching ||
                    generation != sessionGeneration || generation != GameSessionState.Generation) return;
                GameSessionState.SetFlag(GameSessionState.Q1SawLogo, true);
                EnterSearchOrDoor();
            });
        }

        private static string InspectionText(string key)
        {
            if (key != "OST_Q1_THEATRE_SIGN_TITLE") return LocalizationManager.Get(key);
            return "<b>" + LocalizationManager.Get(key) + "</b>\n\n" +
                LocalizationManager.Get("OST_Q1_THEATRE_SIGN_BODY") +
                "\n\n<size=75%><i>" + LocalizationManager.Get("OST_Q1_THEATRE_SIGN_NOTE") + "</i></size>";
        }

        private static DialogueLine[] Lines(string prefix, params int[] lineNumbers)
        {
            var lines = new DialogueLine[lineNumbers.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                string key = prefix + lineNumbers[i].ToString("00");
                string spokenText = LocalizationManager.Get(key);
                const string speakerSuffix = "</color>: ";
                int speakerEnd = spokenText.IndexOf(speakerSuffix, StringComparison.Ordinal);
                if (speakerEnd >= 0)
                    spokenText = spokenText.Substring(speakerEnd + speakerSuffix.Length);
                lines[i] = new DialogueLine { textKey = key,
                    voiceover = Resources.Load<AudioClip>("Sounds/NPCDialogue/" + key),
                    displaySeconds = Mathf.Clamp(spokenText.Length * 0.075f, 2.5f, 5f),
                    afterSeconds = i == lines.Length - 1 ? 0f : 0.4f };
            }
            return lines;
        }

        private void OpenInspection(GameObject content, string textKey, Action stable, Action closed)
        {
            StopLaundryReminderSubtitle();
            inspectionLease?.Dispose();
            inspectionLease = controlGate.Acquire(ImPossible.Shared.ControlChannels.All);
            input.Acquire(() => { }, () => { inspectionLease?.Dispose(); inspectionLease = null; });
            proxyKey = textKey;
            TextMeshPro templateText = content.GetComponentInChildren<TextMeshPro>(true);
            if (templateText != null) templateText.text = InspectionText(textKey);
            inspection.OpenFixed(content, worldCamera, 0.55f, 1f, stable, closed);
            proxyText = inspection.ActiveProxy.GetComponentInChildren<TextMeshPro>(true);
        }

        private void ReleaseInspectionInput()
        {
            input.Release();
            proxyText = null;
            proxyKey = null;
        }

        private void TalkToLaundryOwner()
        {
            if (!BeginConversation(laundryPlayerStandingPoint, laundryStandingPoint)) return;
            // A returning animation keeps its current yaw/pose when approached again.
            if (laundryAnimation == null || !laundryAnimation.IsReady)
                ApplyStandingPoint(q1LaundryBoss, laundryStandingPoint);
            BeginClue(q1LaundryBoss);
            laundryClueActive = true;
            laundryAnimation?.BeginConversation();
            clueRoutine = StartCoroutine(PositionThenTalkToLaundry(clueAttempt, sessionGeneration));
        }

        private IEnumerator PositionThenTalkToLaundry(int operation, int generation)
        {
            yield return PositionForConversation(laundryPlayerStandingPoint, CancelClue);
            if (!ValidClue(operation, generation)) yield break;
            clueRoutine = null;
            var lines = Lines("DLG_Q1_LAUNDRY_", 1, 2, 4, 6, 8);
            // Cues run after the line is actually presented, not while walking into place.
            lines[0].cueId = "laundry-conversation-started";
            dialogue.Play(lines, "npc", "Q1-laundry", cue =>
            {
                if (cue != "laundry-conversation-started" || !ValidClue(operation, generation)) return;
                laundryConversationStarted = true;
                reminderConsumed = true;
            }, () =>
            {
                if (!ValidClue(operation, generation)) return;
                laundryClueActive = false;
                laundryAnimation?.EndConversation();
                EndConversation();
                clueTalking = false;
                GameSessionState.SetFlag(GameSessionState.Q1TalkedLaundry, true);
                EnterSearchOrDoor();
            }, advance: npcAdvanceInput);
        }

        private bool CanAdvanceNpcDialogue()
        {
            if (!isActiveAndEnabled || player == null || player.InputSuppressed || conversationLease == null ||
                CompactDistrictDemoController.BlocksInputFor(this) ||
                deliveryHub != null && deliveryHub.IsEntryBusy || inspection != null && inspection.IsOpen ||
                controlGate == null || controlGate.HasBlockingOwnerExcept(conversationLease, ImPossible.Shared.ControlChannels.All)) return false;
            return stage == Stage.Talking && DoorAttemptAlive(attemptId, sessionGeneration) ||
                (laundryClueActive || convenienceClueActive) && ValidClue(clueAttempt, sessionGeneration);
        }

        private bool CanAdvanceSelfDialogue()
        {
            if (!started || !isActiveAndEnabled || player == null || player.InputSuppressed || controlGate == null ||
                CompactDistrictDemoController.BlocksInputFor(this) ||
                deliveryHub != null && deliveryHub.IsEntryBusy || inspection != null && inspection.IsOpen) return false;
            if (stage == Stage.MailboxTalking)
                return mailboxDialogueLease != null && ValidMailboxDialogue(clueAttempt, sessionGeneration) &&
                    !controlGate.HasBlockingOwnerExcept(mailboxDialogueLease, ImPossible.Shared.ControlChannels.All);
            return reminderShowing && ReminderEntryAlive && !BlocksExplorationFeedback &&
                (deliveryInspection == null || !deliveryInspection.IsOpen) &&
                !StreetChapterTwoIntroController.BlocksFor(this) && controlGate.Allows(ImPossible.Shared.ControlChannels.All);
        }

        private bool BeginConversation(Transform standingPoint, Transform lookTarget)
        {
            if (conversationPanel == null || !conversationPanel.IsConfigured) return false;
            if (standingPoint == null || lookTarget == null)
            {
                Debug.LogWarning("Q1 conversation requires player and NPC standing points.", this);
                return false;
            }
            StopLaundryReminderSubtitle();
            conversationLease = controlGate.Acquire(ImPossible.Shared.ControlChannels.All);
            conversationLookTarget = lookTarget;
            return true;
        }

        private IEnumerator PositionForConversation(Transform standingPoint, Action failed)
        {
            float deadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + 6f;
            while (conversationLease != null)
            {
                if (!CompactDistrictDemoController.BlocksInputFor(this) &&
                    !controlGate.HasBlockingOwnerExcept(conversationLease, ImPossible.Shared.ControlChannels.All))
                {
                    if (standingPoint != null && player.StepToConversationPoint(standingPoint)) yield break;
                    if (standingPoint == null || CompactDistrictDemoController.ActiveRealtimeFor(this) >= deadline)
                    {
                        string target = standingPoint != null
                            ? $"{standingPoint.name} at {standingPoint.position:F2}" : "an unassigned standing point";
                        Debug.LogWarning($"Q1 could not reach {target} from {player.transform.position:F2}.", this);
                        failed();
                        yield break;
                    }
                }
                yield return null;
            }
        }

        private void EndConversation()
        {
            conversationPanel?.Hide(dialogue);
            if (conversationLease != null) controlGate.ConsumeInput();
            conversationLease?.Dispose();
            conversationLease = null;
            conversationLookTarget = null;
        }

        private void BeginClue(Transform anchor)
        {
            laundryClueActive = false;
            convenienceClueActive = false;
            clueTalking = true;
            clueAnchor = anchor;
            clueAttempt++;
        }

        private bool ValidClue(int operation, int generation) => isActiveAndEnabled &&
            clueTalking && operation == clueAttempt && generation == sessionGeneration &&
            generation == GameSessionState.Generation && clueAnchor != null &&
            (!laundryClueActive || q1LaundryBoss != null && q1LaundryBoss.gameObject.activeInHierarchy) &&
            (!convenienceClueActive || convenienceOwner != null && (!convenienceVisitActive || convenienceOwner.activeInHierarchy)) &&
            (conversationLease != null || Vector3.Distance(player.transform.position, clueAnchor.position) <= conversationRadius);

        private void CancelClue()
        {
            if (audioFeedback != null) audioFeedback.StopDoor(convenienceStoreDoor);
            bool cancelConvenienceInspection = convenienceClueActive && stage == Stage.LetterInspect;
            EndConversation();
            if (laundryClueActive) laundryAnimation?.EndConversation();
            laundryClueActive = false;
            convenienceClueActive = false;
            clueAttempt++;
            clueTalking = false;
            if (clueRoutine != null) StopCoroutine(clueRoutine);
            clueRoutine = null;
            ReleaseMailboxDialogueInput();
            dialogue?.Cancel();
            CloseConvenienceDoor();
            if (cancelConvenienceInspection)
            {
                inspection?.Cancel();
                ReleaseInspectionInput();
                if (isActiveAndEnabled && navigation != null) EnterSearchOrDoor();
            }
            if (mailboxImageProvisional)
            {
                MemoryCaptureService.Remove(MemoryCaptureService.Q1Mailbox);
                mailboxImageProvisional = false;
            }
            if (stage == Stage.MailboxTalking && isActiveAndEnabled && navigation != null &&
                sessionGeneration == GameSessionState.Generation)
                EnterSearchOrDoor();
        }

        private void CloseConvenienceDoor()
        {
            convenienceAnimation?.Release();
            convenienceArms.Restore();
            convenienceUsingFallback = false;
            if (convenienceStoreDoor != null) convenienceStoreDoor.localRotation = convenienceClosedRotation;
            convenienceVisitActive = false;
            if (convenienceOwner != null)
            {
                convenienceOwner.transform.position = convenienceOutsidePosition;
                convenienceOwner.transform.rotation = convenienceOutsideRotation;
                ApplyStandingPoint(convenienceOwner.transform, convenienceStoreStandingPoint);
                convenienceOwner.SetActive(false);
            }
        }

        private void StartConvenienceAttempt()
        {
            if (!LaundryConfirmed || !BeginConversation(conveniencePlayerStandingPoint, convenienceStoreStandingPoint)) return;
            if (convenienceVisitActive) CloseConvenienceDoor();
            Knock(convenienceStoreDoor);
            BeginClue(convenienceStoreDoor);
            convenienceClueActive = true;
            int operation = clueAttempt;
            clueRoutine = StartCoroutine(OpenConvenienceThenTalk(operation, sessionGeneration));
        }

        private IEnumerator OpenConvenienceThenTalk(int operation, int generation)
        {
            yield return PositionForConversation(conveniencePlayerStandingPoint, CancelClue);
            if (!ValidClue(operation, generation)) yield break;
            // Cache the opening while the door is closed; its Collider bounds move during the swing.
            var options = convenienceAnimationSettings ?? new ConvenienceOwnerAnimation.Settings();
            Physics.SyncTransforms();
            Bounds closedOpening = convenienceDoorCollider.bounds;
            Vector3 through = TargetPosition(convenienceDoorCollider, convenienceStoreDoor, convenienceOutsidePosition);
            float outsideHeight = convenienceStoreStandingPoint != null ? convenienceStoreStandingPoint.position.y : convenienceOutsidePosition.y;
            // The indoor floor/sill sits above this shop's sidewalk. Explicit anchors still take precedence.
            through.y = Mathf.Max(outsideHeight, closedOpening.min.y +
                (convenienceAnimation != null ? convenienceAnimation.RootGroundClearance : 0f));
            through += Vector3.Cross(Vector3.up, convenienceFront) * Mathf.Clamp(options.doorwaySideOffset, -0.5f, 0.5f);
            if (convenienceDoorwayPoint != null) through = convenienceDoorwayPoint.position;
            Vector3 start = convenienceEntranceStart != null ? convenienceEntranceStart.position :
                through - convenienceFront * Mathf.Clamp(options.insideDistance, 0.2f, 2f);
            Vector3 end = convenienceStoreStandingPoint != null ? convenienceStoreStandingPoint.position : convenienceOutsidePosition;
            Quaternion endRotation = convenienceStoreStandingPoint != null ? convenienceStoreStandingPoint.rotation : convenienceOutsideRotation;
            yield return new WaitForSeconds(0.65f);
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            if (audioFeedback != null) audioFeedback.PlayOpen(convenienceStoreDoor);
            yield return SwingDoor(convenienceStoreDoor, convenienceDoorCollider, convenienceFront, reverse: true);
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            convenienceVisitActive = true;
            convenienceOpenRotation = convenienceStoreDoor.localRotation;
            convenienceArms.Restore();
            bool validAnchors = (convenienceEntranceStart == null || !convenienceEntranceStart.IsChildOf(q1ConvStoreBoss)) &&
                (convenienceDoorwayPoint == null || !convenienceDoorwayPoint.IsChildOf(q1ConvStoreBoss));
            if (!validAnchors)
                Debug.LogWarning("Q1 convenience entrance anchors must be outside the NPC hierarchy. Using the existing standing presentation.", this);
            // Route queries must see the final open door, including when no FixedUpdate ran during its last frame.
            Physics.SyncTransforms();
            bool walking = validAnchors && convenienceAnimation != null &&
                convenienceAnimation.BeginEntrance(start, through, end, endRotation, closedOpening, convenienceStoreBuilding);
            if (!walking) PresentConvenienceFallback();
            convenienceOwner.SetActive(true);
            while (walking && convenienceAnimation != null && convenienceAnimation.IsEntering)
            {
                if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (walking && convenienceAnimation != null && convenienceAnimation.WasInterrupted) { CancelClue(); yield break; }
            if (walking && (convenienceAnimation == null || convenienceAnimation.IsUnavailable)) PresentConvenienceFallback();
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            if (audioFeedback != null) audioFeedback.PlayClose(convenienceStoreDoor);
            yield return RotateDoorTo(convenienceStoreDoor, convenienceClosedRotation, () => ValidClue(operation, generation));
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            convenienceAnimation?.BeginConversation();
            bool dialogueDone = false;
            dialogue.Play(Lines("DLG_Q1_CONVENIENCE_", 1, 2, 4, 5, 7), "npc", "Q1-convenience", null, () =>
            {
                if (!ValidClue(operation, generation)) return;
                convenienceAnimation?.EndConversation();
                conversationPanel?.Hide(dialogue);
                dialogue.ClearRetainedSubtitle();
                GameSessionState.SetFlag(GameSessionState.Q1TalkedConvenience, true);
                dialogueDone = true;
            }, advance: npcAdvanceInput);
            while (!dialogueDone)
            {
                if (!ValidClue(operation, generation) || !dialogue.IsPlaying) { CancelClue(); yield break; }
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            // Turn toward the shop first, then open the door, then walk in.
            bool turning = !convenienceUsingFallback && convenienceAnimation != null && convenienceAnimation.BeginReturnTurn();
            float turnDeadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + 3f;
            while (turning && convenienceAnimation != null && convenienceAnimation.IsControlling &&
                !convenienceAnimation.IsTurnedForReturn && CompactDistrictDemoController.ActiveRealtimeFor(this) <= turnDeadline)
            {
                if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            if (audioFeedback != null) audioFeedback.PlayOpen(convenienceStoreDoor);
            yield return RotateDoorTo(convenienceStoreDoor, convenienceOpenRotation, () => ValidClue(operation, generation));
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            Physics.SyncTransforms();
            bool returning = turning && convenienceAnimation != null && convenienceAnimation.IsTurnedForReturn &&
                convenienceAnimation.ContinueReturn();
            if (!returning)
                Debug.LogWarning("Q1 convenience owner cannot walk home because its animation/route is unavailable. Closing with cleanup.", this);
            float deadline = CompactDistrictDemoController.ActiveRealtimeFor(this) +
                (returning ? convenienceAnimation.ReturnTimeoutSeconds : 0f);
            while (returning && convenienceAnimation != null && convenienceAnimation.IsControlling &&
                !convenienceAnimation.HasReturnedInside && CompactDistrictDemoController.ActiveRealtimeFor(this) <= deadline)
            {
                if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            if (returning && (convenienceAnimation == null || !convenienceAnimation.HasReturnedInside))
                Debug.LogWarning("Q1 convenience owner return was interrupted or timed out. Cleaning up this departure.", this);
            convenienceAnimation?.Release();
            convenienceOwner.SetActive(false);
            // ValidClue requires the actor to remain visible until the return is complete.
            convenienceClueActive = false;
            if (audioFeedback != null) audioFeedback.PlayClose(convenienceStoreDoor);
            yield return RotateDoorTo(convenienceStoreDoor, convenienceClosedRotation, () => ValidClue(operation, generation));
            if (!ValidClue(operation, generation)) { CancelClue(); yield break; }
            CloseConvenienceDoor();
            EndConversation();
            clueTalking = false;
            clueRoutine = null;
            EnterSearchOrDoor();
        }

        private void PresentConvenienceFallback()
        {
            if (convenienceAnimation == null)
                Debug.LogWarning("Q1 convenience animation component is missing. Using the existing standing presentation.", this);
            convenienceAnimation?.Release();
            if (convenienceOwner == null) return;
            convenienceOwner.transform.SetPositionAndRotation(convenienceOutsidePosition, convenienceOutsideRotation);
            ApplyStandingPoint(convenienceOwner.transform, convenienceStoreStandingPoint);
            convenienceArms.Restore();
            convenienceArms.Relax(convenienceOwner.transform);
            convenienceUsingFallback = true;
        }

        private static IEnumerator SwingDoor(Transform hingedDoor, Collider doorSurface, Vector3 front,
            bool reverse = false, float openingDegrees = 78f)
        {
            Quaternion from = hingedDoor.rotation;
            Vector3 width = doorSurface != null ? doorSurface.bounds.center - hingedDoor.position : hingedDoor.right;
            float direction = Vector3.Dot(Vector3.Cross(width, front), Vector3.up) >= 0f ? 1f : -1f;
            if (reverse) direction = -direction;
            Quaternion to = Quaternion.AngleAxis(openingDegrees * direction, Vector3.up) * from;
            float elapsed = 0f;
            while (elapsed < 0.45f)
            {
                elapsed += Time.deltaTime;
                hingedDoor.rotation = Quaternion.Slerp(from, to, Mathf.Clamp01(elapsed / 0.45f));
                yield return null;
                while (CompactDistrictDemoController.PausedFor(hingedDoor)) yield return null;
            }
            hingedDoor.rotation = to;
        }

        private static IEnumerator RotateDoorTo(Transform hingedDoor, Quaternion rotation, Func<bool> valid)
        {
            if (hingedDoor == null) yield break;
            Quaternion from = hingedDoor.localRotation;
            float elapsed = 0f;
            while (elapsed < 0.45f)
            {
                if (hingedDoor == null || !valid()) yield break;
                while (CompactDistrictDemoController.PausedFor(hingedDoor)) yield return null;
                if (!valid()) yield break;
                elapsed += Time.deltaTime;
                hingedDoor.localRotation = Quaternion.Slerp(from, rotation, Mathf.Clamp01(elapsed / 0.45f));
                yield return null;
            }
            if (hingedDoor != null && valid()) hingedDoor.localRotation = rotation;
        }

        private void StartDoorAttempt()
        {
            if (!CanStartDoorAttempt) return;
            if (!BeginConversation(apartmentPlayerStandingPoint, apartmentStandingPoint)) return;
            Knock(door);
            stage = Stage.DoorOpening;
            int attempt = ++attemptId;
            doorRoutine = StartCoroutine(OpenDoorThenTalk(attempt, sessionGeneration));
        }

        private IEnumerator OpenDoorThenTalk(int attempt, int generation)
        {
            yield return PositionForConversation(apartmentPlayerStandingPoint, CancelAttempt);
            if (!ValidAttempt(attempt, generation)) yield break;
            var options = projectionistAnimationSettings ?? new NpcInteractionAnimation.Settings();
            Physics.SyncTransforms();
            Vector3 front = HorizontalFacing(apartmentStandingPoint != null ? apartmentStandingPoint :
                apartmentBuilding != null ? apartmentBuilding : door);
            Vector3 end = apartmentStandingPoint != null ? apartmentStandingPoint.position : elderOutsidePosition;
            Quaternion endRotation = apartmentStandingPoint != null ? apartmentStandingPoint.rotation : elderOutsideRotation;
            Bounds closedOpening = apartmentDoorCollider != null ? apartmentDoorCollider.bounds : new Bounds(door.position, Vector3.zero);
            Vector3 through = TargetPosition(apartmentDoorCollider, door, end);
            through.y = Mathf.Max(end.y, closedOpening.min.y +
                (projectionistAnimation != null ? projectionistAnimation.RootGroundClearance : 0f));
            through += Vector3.Cross(Vector3.up, front) * Mathf.Clamp(options.doorwaySideOffset, -0.5f, 0.5f);
            if (projectionistDoorwayPoint != null) through = projectionistDoorwayPoint.position;
            Vector3 start = projectionistEntranceStart != null ? projectionistEntranceStart.position :
                through - front * Mathf.Clamp(options.insideDistance, 0.2f, 2f);
            yield return new WaitForSeconds(0.65f);
            if (!ValidAttempt(attempt, generation)) yield break;
            if (audioFeedback != null) audioFeedback.PlayOpen(door);
            // The apartment's thick door collider blocks the outdoor standing route when swung outward.
            // Open it fully inward before querying the walk, keeping the door collision checks intact.
            yield return SwingDoor(door, apartmentDoorCollider,
                HorizontalFacing(apartmentBuilding != null ? apartmentBuilding : door), reverse: true, openingDegrees: 90f);

            if (!ValidAttempt(attempt, generation)) yield break;
            apartmentVisitActive = true;
            apartmentOpenRotation = door.localRotation;
            fatherArms.Restore();
            bool anchorsValid = (projectionistEntranceStart == null || !projectionistEntranceStart.IsChildOf(q1OldMan)) &&
                (projectionistDoorwayPoint == null || !projectionistDoorwayPoint.IsChildOf(q1OldMan)) &&
                (apartmentStandingPoint == null || !apartmentStandingPoint.IsChildOf(q1OldMan));
            if (!anchorsValid) Debug.LogWarning("Q1 projectionist route anchors must be outside the NPC hierarchy. Using the static presentation.", this);
            Physics.SyncTransforms();
            bool walking = anchorsValid && projectionistAnimation != null &&
                projectionistAnimation.BeginEntrance(start, through, end, endRotation, closedOpening, apartmentBuilding,
                    allowShorterEntrance: projectionistEntranceStart == null);
            projectionistUsingFallback = !walking;
            if (!walking) PresentProjectionistFallback();
            elder.SetActive(true);
            while (walking)
            {
                if (!DoorAttemptAlive(attempt, generation)) { CancelAttempt(); yield break; }
                if (!projectionistAnimation.IsEntering) break;
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (!DoorAttemptAlive(attempt, generation)) { CancelAttempt(); yield break; }
            if (audioFeedback != null) audioFeedback.PlayClose(door);
            yield return RotateDoorTo(door, closedDoorRotation, () => DoorAttemptAlive(attempt, generation));
            if (!DoorAttemptAlive(attempt, generation)) { CancelAttempt(); yield break; }
            stage = Stage.Talking;
            int[] elderLineNumbers = { 1, 2, 3, 4, 6, 7, 10, 11, 12, 13, 14, 16, 19, 20 };
            DialogueLine[] lines = Lines("DLG_Q1_ELDER_", elderLineNumbers);
            for (int i = 0; i < lines.Length; i++)
            {
                string text = LocalizationManager.Get(lines[i].textKey);
                int speakerEnd = text.IndexOf("</color>: ", StringComparison.Ordinal);
                if (speakerEnd >= 0) text = text.Substring(speakerEnd + 10);
                // Existing Inspector timings follow the original dialogue IDs.
                int timingIndex = elderLineNumbers[i] - 1;
                lines[i].displaySeconds = elderLineSeconds != null && timingIndex < elderLineSeconds.Length && elderLineSeconds[timingIndex] > 0f
                    ? elderLineSeconds[timingIndex] : Mathf.Clamp(text.Length * elderSecondsPerCharacter, 3f, elderMaximumLineSeconds);
            }
            lines[1].cueId = "identity";
            lines[2].cueId = "receive-letter";
            lines[3].preCueId = "recognise";
            lines[3].beforeSeconds = 3f;
            lines[5].cueId = "recall";
            lines[6].cueId = "recall";
            lines[7].cueId = "illness";
            lines[8].cueId = "sale";
            lines[10].cueId = "illness";
            lines[11].cueId = "address";
            lines[12].cueId = "relief";
            lines[13].cueId = "final-hold";
            lines[13].afterSeconds = 1f;
            float receiveDeadline = float.PositiveInfinity;
            Action<string> cueHandler = cue =>
            {
                if (!DoorAttemptAlive(attempt, generation)) return;
                if (cue == "receive-letter" && walking)
                    receiveDeadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + options.reachSeconds +
                        options.receiveHoldSeconds + options.retractSeconds + options.supportSeconds + 2f;
                ApplyElderCue(cue);
            };
            if (!walking)
            {
                doorRoutine = null;
                dialogue.Play(lines, "npc", "Q1-door-" + attempt, cueHandler,
                    () => CompleteDoorAttempt(attempt, generation), advance: npcAdvanceInput,
                    protectFinalGap: true);
                yield break;
            }
            DialogueLine[] identity = new DialogueLine[3], memories = new DialogueLine[lines.Length - 3];
            Array.Copy(lines, 0, identity, 0, identity.Length);
            Array.Copy(lines, identity.Length, memories, 0, memories.Length);
            // Explicitly retain the planned pause at the boundary between the two sequences.
            identity[2].afterSeconds = 0f;
            bool finished = false;
            dialogue.Play(identity, "npc", "Q1-door-" + attempt, cueHandler,
                () => { if (ValidAttempt(attempt, generation)) finished = true; },
                advance: npcAdvanceInput, canLeaveLine: index => index != 2 || projectionistAnimation.HasReceivedLetter);
            while (!finished)
            {
                if (!DoorAttemptAlive(attempt, generation) || !dialogue.IsPlaying ||
                    (!projectionistAnimation.HasReceivedLetter && CompactDistrictDemoController.ActiveRealtimeFor(this) > receiveDeadline))
                { CancelAttempt(); yield break; }
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (!DoorAttemptAlive(attempt, generation)) { CancelAttempt(); yield break; }
            finished = false;
            dialogue.Play(memories, "npc", "Q1-door-" + attempt, cueHandler,
                () => { if (ValidAttempt(attempt, generation)) finished = true; },
                advance: npcAdvanceInput, protectFinalGap: true);
            while (!finished)
            {
                if (!DoorAttemptAlive(attempt, generation) || !dialogue.IsPlaying) { CancelAttempt(); yield break; }
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            float finalDeadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + options.finalHoldSeconds + 2f;
            while (true)
            {
                if (!DoorAttemptAlive(attempt, generation) || CompactDistrictDemoController.ActiveRealtimeFor(this) > finalDeadline)
                { CancelAttempt(); yield break; }
                if (projectionistAnimation.IsFinalStable) break;
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            doorRoutine = null;
            CompleteDoorAttempt(attempt, generation);
        }

        private bool DoorAttemptAlive(int attempt, int generation) => ValidAttempt(attempt, generation) &&
            conversationLease != null && elder != null && elder.activeInHierarchy &&
            (projectionistUsingFallback || projectionistAnimation != null && projectionistAnimation.IsControlling);

        private void PresentProjectionistFallback()
        {
            projectionistAnimation?.Release();
            projectionistUsingFallback = true;
            elder.transform.SetPositionAndRotation(elderOutsidePosition, elderOutsideRotation);
            ApplyStandingPoint(elder.transform, apartmentStandingPoint);
            fatherArms = new ArmPose(q1OldMan, projectionistBones);
            fatherArms.Relax(q1OldMan);
        }

        private void ApplyElderCue(string cue)
        {
            if (projectionistUsingFallback)
            {
                if (cue == "recognise") cue = "look-envelope";
                else if (cue == "illness" || cue == "sale" || cue == "address") cue = "look-envelope";
                else if (cue == "relief") cue = "smile";
                else if (cue == "final-hold") cue = "final-letter";
                else if (cue == "receive-letter") { heldLetter.SetActive(true); return; }
            }
            if (!projectionistUsingFallback)
            {
                projectionistAnimation?.ApplyCue(cue);
                return;
            }
            if (cue == "look-envelope" || cue == "final-letter") heldLetter.SetActive(true);
            if (elderHead == null) return;
            elderHead.localRotation = elderHeadRestRotation;
            if (cue == "look-envelope")
            {
                elderHead.rotation = Quaternion.AngleAxis(18f, elder.transform.right) * elderHead.rotation;
            }
            else if (cue == "smile")
            {
                elderHead.rotation = Quaternion.AngleAxis(12f, Vector3.up) * elderHead.rotation;
            }
            else if (cue == "look-theatre")
            {
                Vector3 toward = theatreLookTarget != null ? theatreLookTarget.position - elderHead.position : elder.transform.right;
                toward.y = 0f;
                if (toward.sqrMagnitude > 0.01f)
                {
                    float angle = Vector3.SignedAngle(elder.transform.forward, toward, Vector3.up);
                    elderHead.rotation = Quaternion.AngleAxis(Mathf.Clamp(angle, -55f, 55f),
                        Vector3.up) * elderHead.rotation;
                }
            }
        }

        private void CompleteDoorAttempt(int attempt, int generation)
        {
            // A delayed completion from an old attempt must not cancel a newer one.
            if (!ValidAttempt(attempt, generation)) return;
            if (!DoorAttemptAlive(attempt, generation) ||
                !projectionistUsingFallback && !projectionistAnimation.IsFinalStable)
            {
                CancelAttempt();
                return;
            }
            stage = Stage.CapturePending;
            conversationPanel?.Hide(dialogue);
            dialogue.ClearRetainedSubtitle();
            doorImageProvisional = false;
            Quaternion originalView = worldCamera.transform.rotation;
            CaptureResult result;
            try
            {
                // Compose the capture on Henry's head and restore the live conversation view.
                worldCamera.transform.LookAt(ElderLookPosition());
                result = MemoryCaptureService.Capture(MemoryCaptureService.Q1Door,
                    worldCamera, CaptureHiddenRoots(), generation);
            }
            finally { worldCamera.transform.rotation = originalView; }
            if (!ValidAttempt(attempt, generation)) return;
            doorImageProvisional = result == CaptureResult.Success;
            if (!doorImageProvisional || !DoorAttemptAlive(attempt, generation) ||
                !projectionistUsingFallback && !projectionistAnimation.IsFinalStable)
            {
                CancelAttempt();
                return;
            }
            doorImageProvisional = false;
            letterOwned = false;
            stage = Stage.Complete;
            EndConversation();
            GameSessionState.SetFlag(GameSessionState.Q1Complete, true);
            navigation.SetComplete();
            BeginDeliverySuccess(this, () => QuestCompleted?.Invoke("Q1"));
        }

        public void BeginDeliverySuccess(MonoBehaviour owner, Action continued)
        {
            CancelDeliverySuccess();
            if (!isActiveAndEnabled || owner == null || completionPanel == null || completionNextButton == null || controlGate == null)
            {
                continued?.Invoke();
                return;
            }
            completionOwner = owner;
            completionContinued = continued;
            completionClickArmed = false;
            completionPointerPressed = false;
            completionNextButton.interactable = false;
            completionLease = controlGate.Acquire(ImPossible.Shared.ControlChannels.All,
                ImPossible.Shared.SharedCursorPolicy.Free);
            controlGate.ConsumeInput();
            RefreshDeliverySuccess();
            completionPanel.SetActive(true);
            if (interactionText != null) interactionText.text = string.Empty;
        }

        public void CancelDeliverySuccess(MonoBehaviour owner = null)
        {
            if (owner != null && completionOwner != owner) return;
            completionOwner = null;
            completionContinued = null;
            completionClickArmed = false;
            completionPointerPressed = false;
            if (completionNextButton != null) completionNextButton.interactable = false;
            if (completionPanel != null) completionPanel.SetActive(false);
            if (completionLease != null) controlGate?.ConsumeInput();
            completionLease?.Dispose();
            completionLease = null;
        }

        private void UpdateDeliverySuccess()
        {
            if (completionOwner == null || !completionOwner.isActiveAndEnabled)
            {
                CancelDeliverySuccess();
                return;
            }
            if (!CanContinueDeliverySuccess())
            {
                completionClickArmed = completionPointerPressed = false;
                completionNextButton.interactable = false;
                return;
            }
            var mouse = Mouse.current;
            if (mouse != null && !mouse.leftButton.isPressed) completionClickArmed = true;
            completionNextButton.interactable = completionClickArmed;
        }

        private bool CanContinueDeliverySuccess()
        {
            var keyboard = Keyboard.current;
            return completionLease != null && completionOwner != null && completionOwner.isActiveAndEnabled &&
                controlGate != null && !controlGate.InputConsumed && Time.timeScale > 0f &&
                !CompactDistrictDemoController.BlocksInputFor(this) &&
                !controlGate.HasBlockingOwnerExcept(completionLease, ImPossible.Shared.ControlChannels.All) &&
                !(keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame));
        }

        private void ClickDeliverySuccessNext()
        {
            bool validClick = completionPointerPressed && completionClickArmed && CanContinueDeliverySuccess();
            completionPointerPressed = false;
            if (!validClick) return;
            var continued = completionContinued;
            CancelDeliverySuccess();
            continued?.Invoke();
        }

        private void RefreshDeliverySuccess()
        {
            if (completionTitle != null) completionTitle.text = LocalizationManager.Get("district.delivery.success");
            if (completionHint != null) completionHint.text = LocalizationManager.Get("district.delivery.continue");
        }

        private void UpdateExitTransition()
        {
            if (exitTransitionContent == null || controlGate == null) return;
            if (exitTransitionHandedOff) return;
            if (!DistrictDeliverySession.ReadyForS07)
            {
                CancelExitTransition();
                return;
            }
            if (CompactDistrictDemoController.BlocksInputFor(this) || Time.timeScale <= 0f) return;
            if (exitTransitionLease != null)
            {
                exitTransitionContent.alpha = Mathf.MoveTowards(exitTransitionContent.alpha, 1f,
                    Time.deltaTime / ExitTransitionFadeSeconds);
                if (exitTransitionContent.alpha >= 1f)
                {
                    exitTransitionHandedOff = true;
                    if (chapterThreeHandoff == null) chapterThreeHandoff = GetComponent<StreetChapterThreeHandoffController>();
                    if (chapterThreeHandoff != null && chapterThreeHandoff.Begin(this,
                        completionTitle != null ? completionTitle.font : interactionText != null ? interactionText.font : null))
                    {
                        // S07 owns input and its opaque placeholder before the original fade is removed.
                        exitTransitionContent.gameObject.SetActive(false);
                        exitTransitionLease.Dispose();
                        exitTransitionLease = null;
                        controlGate.ConsumeInput();
                    }
                    else
                    {
                        Debug.LogError("S07/Ch3 could not start. Check the handoff component/configuration and preceding diagnostics. " +
                            "Real delivery results are preserved; use the Street menu to recover.", this);
                        CancelExitTransition();
                        exitTransitionHandedOff = true;
                        CompactDistrictDemoController.ShowEndingMenuFor(this);
                    }
                }
                return;
            }
            // Let the final success prompt finish before counting the five seconds.
            // Inspections and other presentations also retain their own input ownership.
            if (IsStoryBusy || deliveryHub != null && deliveryHub.IsEntryBusy ||
                !controlGate.Allows(ImPossible.Shared.ControlChannels.All) || controlGate.InputConsumed) return;
            exitTransitionElapsed += Time.deltaTime;
            if (exitTransitionElapsed < ExitTransitionDelay) return;
            HidePreview();
            if (subtitles != null) subtitles.ClearAll();
            if (interactionText != null) interactionText.text = string.Empty;
            exitTransitionLease = controlGate.Acquire(ImPossible.Shared.ControlChannels.All,
                ImPossible.Shared.SharedCursorPolicy.Locked);
            controlGate.ConsumeInput();
            exitTransitionContent.alpha = 0f;
            exitTransitionContent.gameObject.SetActive(true);
            // Hand off only once the black curtain has fully faded in.
        }

        private void CancelExitTransition()
        {
            StreetChapterTwoEndingController.CancelFor(this);
            StreetChapterThreeHandoffController.CancelFor(this);
            exitTransitionHandedOff = false;
            exitTransitionElapsed = 0f;
            if (exitTransitionContent != null)
            {
                exitTransitionContent.alpha = 0f;
                exitTransitionContent.gameObject.SetActive(false);
            }
            if (exitTransitionLease != null) controlGate?.ConsumeInput();
            exitTransitionLease?.Dispose();
            exitTransitionLease = null;
        }

        private bool ValidAttempt(int attempt, int generation)
        {
            return attempt == attemptId && generation == sessionGeneration &&
                generation == GameSessionState.Generation &&
                (stage == Stage.DoorOpening || stage == Stage.Talking || stage == Stage.CapturePending);
        }

        private void CancelAttempt()
        {
            if (stage != Stage.DoorOpening && stage != Stage.Talking && stage != Stage.CapturePending)
                return;
            if (audioFeedback != null) audioFeedback.StopDoor(door);
            EndConversation();
            attemptId++;
            if (doorRoutine != null) StopCoroutine(doorRoutine);
            doorRoutine = null;
            dialogue.Cancel();
            if (doorImageProvisional) MemoryCaptureService.Remove(MemoryCaptureService.Q1Door);
            doorImageProvisional = false;
            letterOwned = true;
            if (apartmentVisitActive)
            {
                StartReturnHome(false);
                return;
            }
            projectionistAnimation?.Release();
            heldLetter.SetActive(false);
            if (elderHead != null) elderHead.localRotation = elderHeadRestRotation;
            elder.SetActive(false);
            CloseDoorImmediately();
            EnterSearchOrDoor();
        }

        public void ReturnHomeAfterDelivery()
        {
            if (stage == Stage.Complete && apartmentVisitActive && sessionGeneration == GameSessionState.Generation &&
                GameSessionState.GetFlag(GameSessionState.Q1Complete))
                StartReturnHome(true);
        }

        private void StartReturnHome(bool completed)
        {
            if (stage == Stage.DoorReturning) return;
            int attempt = ++attemptId;
            int generation = sessionGeneration;
            stage = Stage.DoorReturning;
            if (interactionText != null) interactionText.text = string.Empty;
            returnRoutine = StartCoroutine(ReturnHomeThenClose(attempt, generation, completed));
        }

        private bool ReturnAttemptAlive(int attempt, int generation) => stage == Stage.DoorReturning &&
            attempt == attemptId && generation == sessionGeneration && generation == GameSessionState.Generation;

        private IEnumerator ReturnHomeThenClose(int attempt, int generation, bool completed)
        {
            // Always yield once so the coroutine handle is assigned before a reset can clear it.
            yield return null;
            while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            if (!ReturnAttemptAlive(attempt, generation)) yield break;
            // Turn toward the apartment first, then open the door, then walk in.
            bool turning = elder != null && elder.activeInHierarchy && !projectionistUsingFallback &&
                projectionistAnimation != null && projectionistAnimation.BeginReturnTurn(completed);
            float turnDeadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + 3f;
            while (turning && ReturnAttemptAlive(attempt, generation) && projectionistAnimation != null &&
                projectionistAnimation.IsControlling && !projectionistAnimation.IsTurnedForReturn &&
                CompactDistrictDemoController.ActiveRealtimeFor(this) <= turnDeadline)
            {
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (!ReturnAttemptAlive(attempt, generation)) yield break;
            if (audioFeedback != null) audioFeedback.PlayOpen(door);
            yield return RotateDoorTo(door, apartmentOpenRotation, () => ReturnAttemptAlive(attempt, generation));
            if (!ReturnAttemptAlive(attempt, generation)) yield break;
            Physics.SyncTransforms();
            bool walking = turning && projectionistAnimation != null && projectionistAnimation.IsTurnedForReturn &&
                projectionistAnimation.ContinueReturn();
            if (!walking && elder != null && elder.activeInHierarchy)
                Debug.LogWarning("Q1 projectionist cannot walk home because its animation/route is unavailable. Closing with cleanup; return animation is not validated.", this);
            float deadline = CompactDistrictDemoController.ActiveRealtimeFor(this) + (walking ? projectionistAnimation.ReturnTimeoutSeconds : 0f);
            while (walking && ReturnAttemptAlive(attempt, generation) && projectionistAnimation != null &&
                projectionistAnimation.IsControlling && !projectionistAnimation.HasReturnedInside &&
                CompactDistrictDemoController.ActiveRealtimeFor(this) <= deadline)
            {
                yield return null;
                while (CompactDistrictDemoController.PausedFor(this)) yield return null;
            }
            if (!ReturnAttemptAlive(attempt, generation)) yield break;
            if (walking && (projectionistAnimation == null || !projectionistAnimation.HasReturnedInside))
                Debug.LogWarning("Q1 projectionist return was interrupted or timed out. Cleaning up this departure without changing delivery completion.", this);
            // Release while the hierarchy is active: cleanup reparents the letter away from
            // hand_r, which Unity forbids during the actor's SetActive/OnDisable traversal.
            // Both operations happen before the next rendered frame, once the actor is inside.
            projectionistAnimation?.Release();
            if (elder != null) elder.SetActive(false);
            if (heldLetter != null) heldLetter.SetActive(false);
            if (elderHead != null) elderHead.localRotation = elderHeadRestRotation;
            if (audioFeedback != null) audioFeedback.PlayClose(door);
            yield return RotateDoorTo(door, closedDoorRotation, () => ReturnAttemptAlive(attempt, generation));
            if (!ReturnAttemptAlive(attempt, generation)) yield break;
            apartmentVisitActive = false;
            if (completed) stage = Stage.Complete;
            else EnterSearchOrDoor();
            returnRoutine = null;
        }

        private void CloseDoorImmediately()
        {
            projectionistAnimation?.Release();
            if (door != null) door.localRotation = closedDoorRotation;
            apartmentVisitActive = false;
            if (elder != null)
            {
                elder.transform.position = elderOutsidePosition;
                ApplyStandingPoint(elder.transform, apartmentStandingPoint);
                elder.SetActive(false);
            }
        }

        private float DistanceToDoor() => door == null ? float.PositiveInfinity :
            Vector3.Distance(player.transform.position, door.position);

        private void OnLanguageChanged(string _)
        {
            RefreshDeliverySuccess();
            if (proxyText != null && !string.IsNullOrEmpty(proxyKey))
                proxyText.text = InspectionText(proxyKey);
        }

        private void OnImageChanged(string id)
        {
            if (id != previewId) return;
            if (MemoryCaptureService.TryGet(id, out Texture2D image)) previewImage.texture = image;
            else HidePreview();
        }

        private void ShowPreview(string id)
        {
            if (previewImage == null || !MemoryCaptureService.TryGet(id, out Texture2D image))
            {
                HidePreview();
                Debug.Log("Q1 still not available: " + id, this);
                return;
            }
            previewId = id;
            previewImage.texture = image;
            previewImage.gameObject.SetActive(true);
        }

        private void HidePreview()
        {
            previewId = null;
            if (previewImage == null) return;
            previewImage.texture = null;
            previewImage.gameObject.SetActive(false);
        }

        private void ResetPresentation()
        {
            ResetLaundryReminder();
            CancelExitTransition();
            CancelDeliverySuccess();
            deliveryHub?.CancelEntry();
            if (audioFeedback != null) audioFeedback.StopDoors();
            if (interactionText != null) interactionText.text = string.Empty;
            ApplyStandingPoint(q1LaundryBoss, laundryStandingPoint);
            if (deliveryInspection != null) deliveryInspection.Close();
            CancelClue();
            if (isActiveAndEnabled) laundryAnimation?.ResetIdle();
            if (knockAudio != null) knockAudio.Stop();
            attemptId++;
            if (doorRoutine != null) StopCoroutine(doorRoutine);
            doorRoutine = null;
            if (returnRoutine != null) StopCoroutine(returnRoutine);
            returnRoutine = null;
            if (dialogue != null) dialogue.Cancel();
            projectionistAnimation?.Release();
            clueTalking = false;
            if (inspection != null) inspection.Cancel();
            ReleaseInspectionInput();
            if (mailboxImageProvisional && !GameSessionState.GetFlag(GameSessionState.Q1SawMailbox))
                MemoryCaptureService.Remove(MemoryCaptureService.Q1Mailbox);
            if (doorImageProvisional) MemoryCaptureService.Remove(MemoryCaptureService.Q1Door);
            mailboxImageProvisional = doorImageProvisional = false;
            if (heldLetter != null) heldLetter.SetActive(false);
            if (elderHead != null) elderHead.localRotation = elderHeadRestRotation;
            CloseDoorImmediately();
            if (subtitles != null) subtitles.ClearAll();
            HidePreview();
            if (navigation != null) navigation.SetComplete();
        }

        private void OnDisable()
        {
            ++entrySerial;
            StreetChapterTwoIntroController.CancelFor(this);
            GameSessionState.SessionReset -= OnSessionReset;
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            MemoryCaptureService.ImageChanged -= OnImageChanged;
            ResetPresentation();
            laundryAnimation?.Release();
            convenienceAnimation?.Release();
            projectionistAnimation?.Release();
            if (heldLetter != null) Destroy(heldLetter);
            if (runtimeRoot != null)
            {
                runtimeRoot.SetActive(false);
                Destroy(runtimeRoot);
            }
            if (knockClip != null) Destroy(knockClip);
            knockClip = null;
            knockAudio = null;
            runtimeRoot = null;
            navigation = null;
            overlayContent = null;
            introHudHidden = false;
            inspection = null;
            dialogue = null;
            subtitles = null;
            fatherArms.Restore();
            daughterArms.Restore();
            convenienceArms.Restore();
            fatherArms = default(ArmPose);
            daughterArms = default(ArmPose);
            convenienceArms = default(ArmPose);
            if (hasOriginalPoses && q1OldMan != null)
            {
                fatherOriginalPose.Restore(q1OldMan);
                q1OldMan.gameObject.SetActive(fatherOriginalActive);
            }
            if (hasOriginalPoses && q1LaundryBoss != null)
            {
                daughterOriginalPose.Restore(q1LaundryBoss);
                q1LaundryBoss.gameObject.SetActive(daughterOriginalActive);
            }
            if (hasOriginalPoses && q1ConvStoreBoss != null)
            {
                convenienceOriginalPose.Restore(q1ConvStoreBoss);
                q1ConvStoreBoss.gameObject.SetActive(convenienceOriginalActive);
            }
            if (mailboxFlap != null) mailboxFlap.localRotation = mailboxFlapRestRotation;
            convenienceOwner = null;
            elder = cleaner = null;
            elderHead = null;
            heldLetter = null;
            projectionistUsingFallback = false;
            stage = Stage.Inactive;
        }

        private void BuildRuntime()
        {
            if (laundryOwnerCollider == null && q1LaundryBoss != null)
                laundryOwnerCollider = q1LaundryBoss.GetComponentInChildren<Collider>();
            ValidateTargetBindings();
            door = BoundDoor(apartmentDoorCollider, apartmentDoor);
            if (door != null) closedDoorRotation = door.localRotation;
            convenienceStoreDoor = BoundDoor(convenienceDoorCollider, convenienceStoreDoor);
            if (convenienceStoreDoor != null) convenienceClosedRotation = convenienceStoreDoor.localRotation;
            Transform storeFacing = convenienceStoreBuilding != null && convenienceStoreDoor != null &&
                convenienceStoreDoor.IsChildOf(convenienceStoreBuilding) ? convenienceStoreBuilding : convenienceStoreDoor;
            // Polygon building roots can have a vertical forward; the standing pose has the author-facing yaw.
            convenienceFront = HorizontalFacing(convenienceStoreStandingPoint != null ? convenienceStoreStandingPoint : storeFacing);
            runtimeRoot = new GameObject("Q1 Runtime (disable Q1 component for K1 walk)");
            if (audioFeedback == null) audioFeedback = StreetAudioFeedback.For(this);
            // Missing feedback remains silent; never create an unrouted synthesized fallback.
            inspection = runtimeRoot.AddComponent<ObjectInspectionPresenter>();
            if (deliveryHub != null) deliveryHub.Configure(this);
            else Debug.LogWarning("Q1: assign the saved scene Delivery Hub. No replacement UI was generated.", this);
            runtimeRoot.AddComponent<DistrictDeliveryHandoff>().Configure(this);
            subtitles = runtimeRoot.AddComponent<SubtitlePresenter>();
            dialogue = runtimeRoot.AddComponent<DialogueSequencePlayer>();
            dialogue.Configure(subtitles, npcVoiceSource);
            npcAdvanceInput = new DialogueSequencePlayer.AdvanceInput(controlGate, CanAdvanceNpcDialogue, buttonOnly: true);
            selfAdvanceInput = new DialogueSequencePlayer.AdvanceInput(controlGate, CanAdvanceSelfDialogue, buttonOnly: true);
            BuildOverlay();
            theatreProxy = MakePaperProxy("Q1 Theatre Sign Reading", "OST_Q1_THEATRE_SIGN_TITLE");
            envelopeProxy = MakePaperProxy("Q1 Envelope Address", "district.letter.1.front");
            if (mailboxFlap != null)
                mailboxFlap.localRotation = mailboxFlapRestRotation * Quaternion.Euler(0f, 28f, -8f);
            ConfigureSceneCharacters();
            Vector3 apartmentPosition = TargetPosition(apartmentDoorCollider, apartmentDoor, elderOutsidePosition);
            Vector3 mailboxPosition = MailboxColliderReady
                ? mailboxCollider.bounds.center : apartmentPosition;
            Vector3 storePosition = TargetPosition(convenienceDoorCollider, convenienceStoreDoor, mailboxPosition);
            Vector3 searchCenter = IsTargetColliderReady(theatreSignCollider)
                ? (theatreSignCollider.bounds.center + mailboxPosition) * 0.5f
                : (mailboxPosition + storePosition + cleaner.transform.position) / 3f;
            navigation = new GameObject("Q1 Navigation").AddComponent<Q1NavigationPresenter>();
            navigation.transform.SetParent(runtimeRoot.transform);
            navigation.Initialize(searchCenter, searchRadius,
                apartmentPosition, cleaner.transform.position, mailboxPosition);
            navigation.SetComplete();
            // Use the assigned scene NPC; do not clone the laundry owner for this role.
            convenienceOwner = q1ConvStoreBoss.gameObject;
            Vector3 ownerPosition = storePosition + convenienceFront * 0.8f;
            ownerPosition.y = convenienceOriginalPose.Position.y;
            convenienceOwner.transform.SetPositionAndRotation(ownerPosition, Quaternion.LookRotation(convenienceFront, Vector3.up));
            ApplyStandingPoint(convenienceOwner.transform, convenienceStoreStandingPoint);
            convenienceArms = new ArmPose(q1ConvStoreBoss);
            convenienceOutsidePosition = convenienceOwner.transform.position;
            convenienceOutsideRotation = convenienceOwner.transform.rotation;
            convenienceAnimation = q1ConvStoreBoss.GetComponent<ConvenienceOwnerAnimation>();
            if (convenienceAnimation == null) convenienceAnimation = q1ConvStoreBoss.gameObject.AddComponent<ConvenienceOwnerAnimation>();
            convenienceAnimation.Configure(this, player.transform, convenienceAnimationSettings);
            convenienceUsingFallback = false;
            convenienceOwner.SetActive(false);
        }

        private void BuildKnockAudio()
        {
            var source = new GameObject("Q1 Door Knock Audio");
            source.transform.SetParent(runtimeRoot.transform);
            knockAudio = source.AddComponent<AudioSource>();
            knockAudio.playOnAwake = false;
            knockAudio.spatialBlend = 1f;
            knockAudio.minDistance = 1f;
            knockAudio.maxDistance = 12f;
            // Three short wooden knocks; no new audio asset or package is required.
            const int rate = 22050;
            var samples = new float[(int)(rate * 0.55f)];
            var noise = new System.Random(302);
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)rate;
                for (int hit = 0; hit < 3; hit++)
                {
                    float local = time - hit * 0.18f;
                    if (local < 0f || local > 0.055f) continue;
                    samples[i] += Mathf.Exp(-local * 95f) *
                        (0.35f * Mathf.Sin(local * 2f * Mathf.PI * 190f) +
                         0.10f * ((float)noise.NextDouble() * 2f - 1f));
                }
            }
            knockClip = AudioClip.Create("Q1 three knocks", samples.Length, 1, rate, false);
            knockClip.SetData(samples, 0);
            knockAudio.clip = knockClip;
        }

        private void Knock(Transform entrance)
        {
            if (audioFeedback != null) { audioFeedback.PlayKnock(entrance); return; }
            if (knockAudio == null || entrance == null) return;
            knockAudio.transform.position = entrance.position;
            if (SharedAudioManager.Prepare(knockAudio, "door.knock")) knockAudio.Play();
        }

        private void BuildOverlay()
        {
            var canvasObject = new GameObject("Q1 Text Overlay", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            overlayContent = canvasObject.GetComponent<CanvasGroup>();
            canvasObject.transform.SetParent(runtimeRoot.transform);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            npcText = MakeOverlayText(canvasObject.transform, "Q1 NPC subtitle",
                new Vector2(0f, -255f), new Vector2(900f, 100f), 28);
            npcText.richText = true;
            cornerText = MakeOverlayText(canvasObject.transform, "Q1 complete corner",
                new Vector2(470f, 300f), new Vector2(300f, 50f), 21);
            interactionText = MakeOverlayText(canvasObject.transform, "Q1 interaction prompt",
                new Vector2(0f, -215f), new Vector2(500f, 45f), 20);
            if (player != null && player.GetComponent<DistrictInteractionReticle>() != null)
                DistrictFirstPersonStyle.ApplyPrompt(interactionText, interactionText.rectTransform);
            var previewObject = new GameObject("Q1 still preview (development only)",
                typeof(RectTransform), typeof(RawImage));
            previewObject.transform.SetParent(canvasObject.transform, false);
            RectTransform previewRect = (RectTransform)previewObject.transform;
            previewRect.anchorMin = previewRect.anchorMax = new Vector2(0.5f, 0.5f);
            previewRect.sizeDelta = new Vector2(640f, 360f);
            previewRect.anchoredPosition = Vector2.zero;
            previewImage = previewObject.GetComponent<RawImage>();
            previewImage.raycastTarget = false;
            previewObject.SetActive(false);
            subtitles.Bind("npc", npcText);
            if (conversationPanel != null && conversationPanel.Configure(controlGate))
                dialogue.ConfigureConversationText(value => conversationPanel.SetText(dialogue, value));
            else Debug.LogWarning("Q1: assign the saved NPC subtitle panel on DistrictDeliveryHubCanvas.", this);
            subtitles.Bind("corner", cornerText);

            var completionCanvas = DistrictDeliveryUI.Canvas(runtimeRoot.transform, "Delivery Success Overlay", 75, interactive: true);
            var panel = DistrictDeliveryUI.Rect(completionCanvas.transform, "Delivery Success",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(540f, 200f), Vector2.zero);
            var background = panel.gameObject.AddComponent<UnityEngine.UI.Image>();
            background.color = new Color(.055f, .07f, .078f, .9f);
            background.raycastTarget = true;
            completionTitle = MakeOverlayText(panel, "Success Title", new Vector2(0f, 25f), new Vector2(500f, 65f), 32f);
            completionNextButton = DistrictDeliveryUI.Button(panel, "NextButton", new Vector2(0f, -52f),
                new Vector2(112f, 40f), ClickDeliverySuccessNext, out completionHint);
            completionNextButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            var pointerEvents = completionNextButton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var pointerDown = new UnityEngine.EventSystems.EventTrigger.Entry
            { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
            pointerDown.callback.AddListener(data =>
            {
                completionPointerPressed = completionClickArmed && CanContinueDeliverySuccess() &&
                    data is UnityEngine.EventSystems.PointerEventData pointer &&
                    pointer.button == UnityEngine.EventSystems.PointerEventData.InputButton.Left;
            });
            pointerEvents.triggers.Add(pointerDown);
            completionTitle.color = completionHint.color = new Color(.96f, .93f, .85f, 1f);
            completionPanel = panel.gameObject;
            RefreshDeliverySuccess();
            completionPanel.SetActive(false);

            var transitionCanvas = DistrictDeliveryUI.Canvas(runtimeRoot.transform, "District Exit Transition", 100);
            exitTransitionContent = transitionCanvas.AddComponent<CanvasGroup>();
            exitTransitionContent.interactable = exitTransitionContent.blocksRaycasts = false;
            var cover = DistrictDeliveryUI.Rect(transitionCanvas.transform, "Black Curtain",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            cover.anchorMin = Vector2.zero;
            cover.anchorMax = Vector2.one;
            cover.offsetMin = cover.offsetMax = Vector2.zero;
            var coverImage = cover.gameObject.AddComponent<UnityEngine.UI.Image>();
            coverImage.color = Color.black;
            coverImage.raycastTarget = false;
            CancelExitTransition();
        }

        private void LateUpdate()
        {
            if (conversationLookTarget != null && !CompactDistrictDemoController.BlocksInputFor(this) &&
                !controlGate.HasBlockingOwnerExcept(conversationLease, ImPossible.Shared.ControlChannels.All))
                player.AimConversationAt(conversationLookTarget.position + Vector3.up * 1.45f);
            conversationPanel?.Refresh(dialogue, CanAdvanceNpcDialogue() || CanAdvanceSelfDialogue());
            UpdateExitTransition();
            PresentLaundryReminderWhenIdle();
            // Every frame, including card changes and the final reveal; the pause Canvas is separate.
            SetIntroHudVisible(exitTransitionLease == null && !StreetChapterTwoIntroController.BlocksFor(this) &&
                !StreetChapterTwoEndingController.BlocksFor(this) &&
                !StreetChapterThreeHandoffController.BlocksFor(this) &&
                (deliveryHub == null || !deliveryHub.IsEntryBusy));
        }

        private bool ReminderEntryAlive => reminderHub != null && reminderHub.isActiveAndEnabled &&
            started && isActiveAndEnabled && reminderEntry == entrySerial &&
            reminderGeneration == sessionGeneration && sessionGeneration == GameSessionState.Generation &&
            reminderScene == gameObject.scene.handle && reminderHub.gameObject.scene == gameObject.scene;

        private void OnHubEntryConfirmed()
        {
            if (!ReminderEntryAlive || reminderStarted) return;
            reminderStarted = true;
            reminderLastTick = Time.timeAsDouble;
            reminderElapsed = 0d;
            reminderConsumed = laundryConversationStarted || LaundryConfirmed ||
                GameSessionState.GetFlag(GameSessionState.Q1Complete);
        }

        private void TickLaundryReminder()
        {
            if (reminderHub == null) return;
            if (!ReminderEntryAlive || exitTransitionLease != null || exitTransitionHandedOff ||
                StreetChapterTwoEndingController.BlocksFor(this))
            {
                ResetLaundryReminder();
                return;
            }
            if (!reminderStarted) return;
            double now = Time.timeAsDouble;
            double delta = Math.Max(0d, now - reminderLastTick);
            reminderLastTick = now;
            if (laundryConversationStarted || LaundryConfirmed || GameSessionState.GetFlag(GameSessionState.Q1Complete))
            {
                reminderConsumed = true;
                StopLaundryReminderSubtitle();
                return;
            }
            if (!reminderConsumed && !CompactDistrictDemoController.PausedFor(this) && Time.timeScale > 0f)
                reminderElapsed += delta;
        }

        private void PresentLaundryReminderWhenIdle()
        {
            if (!reminderStarted || !ReminderEntryAlive || conversationPanel == null || !conversationPanel.IsConfigured) return;
            // Pausing preserves both the request and the sequence's remaining scaled time.
            if (CompactDistrictDemoController.PausedFor(this) || Time.timeScale <= 0f) return;
            bool busy = BlocksExplorationFeedback ||
                deliveryInspection != null && deliveryInspection.IsOpen ||
                deliveryHub.IsEntryBusy || StreetChapterTwoIntroController.BlocksFor(this) ||
                controlGate == null || !controlGate.Allows(ImPossible.Shared.ControlChannels.All) ||
                dialogue == null || dialogue.IsPlaying && !reminderShowing;
            if (busy)
            {
                StopLaundryReminderSubtitle();
                return;
            }
            if (reminderConsumed || laundryConversationStarted || LaundryConfirmed ||
                GameSessionState.GetFlag(GameSessionState.Q1Complete) ||
                reminderElapsed <= laundryReminderAfter || controlGate.InputConsumed ||
                CompactDistrictDemoController.BlocksInputFor(this)) return;
            // LateUpdate follows all normal interaction input; formal interactions get priority.
            reminderConsumed = true;
            reminderShowing = true;
            int entry = reminderEntry, generation = reminderGeneration;
            void Finished()
            {
                if (entry == reminderEntry && generation == reminderGeneration) reminderShowing = false;
            }
            dialogue.Play(new[] { new DialogueLine
            {
                textKey = "DLG_Q1_LAUNDRY_REMINDER",
                displaySeconds = Mathf.Max(0.1f, laundryReminderSeconds), afterSeconds = 0f
            } }, "npc", "Q1-laundry-reminder", null, Finished, Finished, advance: selfAdvanceInput);
        }

        private void StopLaundryReminderSubtitle()
        {
            if (!reminderShowing) return;
            reminderShowing = false;
            dialogue?.Cancel();
            subtitles?.ClearNow("npc", "Q1-laundry-reminder");
        }

        private void ResetLaundryReminder()
        {
            if (reminderHub != null) reminderHub.EntryConfirmed -= OnHubEntryConfirmed;
            StopLaundryReminderSubtitle();
            reminderHub = null;
            reminderStarted = reminderConsumed = laundryConversationStarted = false;
            reminderElapsed = reminderLastTick = 0d;
        }

        private void SetIntroHudVisible(bool visible)
        {
            if (!visible)
            {
                if (!introHudHidden)
                {
                    introOverlayAlpha = overlayContent != null ? overlayContent.alpha : 1f;
                    introNavigationWasActive = navigation != null && navigation.gameObject.activeSelf;
                    introHudHidden = true;
                }
                if (overlayContent != null) overlayContent.alpha = 0f;
                if (navigation != null) navigation.gameObject.SetActive(false);
            }
            else if (introHudHidden)
            {
                if (overlayContent != null) overlayContent.alpha = introOverlayAlpha;
                if (navigation != null) navigation.gameObject.SetActive(introNavigationWasActive);
                introHudHidden = false;
            }
        }

        private static TextMeshProUGUI MakeOverlayText(Transform parent, string name,
            Vector2 position, Vector2 size, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private GameObject MakePaperProxy(string name, string key)
        {
            var root = new GameObject(name);
            root.transform.SetParent(runtimeRoot.transform);
            var paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "Readable world paper";
            paper.transform.SetParent(root.transform, false);
            paper.transform.localScale = new Vector3(0.82f, 0.54f, 0.02f);
            Destroy(paper.GetComponent<Collider>());
            Tint(paper.GetComponent<Renderer>(), new Color(0.91f, 0.86f, 0.72f));
            var textObject = new GameObject("Handwritten content", typeof(TextMeshPro));
            textObject.transform.SetParent(root.transform, false);
            textObject.transform.localPosition = new Vector3(0f, 0f, 0.018f);
            // TMP's readable face points along local -Z; the inspection proxy faces
            // the camera with +Z, so turn only the text to show its front face.
            textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            TextMeshPro text = textObject.GetComponent<TextMeshPro>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontStyle = FontStyles.Italic;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.13f, 0.16f, 0.19f);
            text.fontSize = 2f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.5f;
            text.fontSizeMax = 2.5f;
            text.rectTransform.sizeDelta = new Vector2(0.7f, 0.45f);
            text.text = InspectionText(key);
            root.SetActive(false);
            return root;
        }

        private void ConfigureSceneCharacters()
        {
            projectionistBones = projectionistBones ?? new NpcBoneBindings();
            laundryBones = laundryBones ?? new NpcBoneBindings();
            elder = q1OldMan.gameObject;
            cleaner = q1LaundryBoss.gameObject;
            Vector3 apartmentFront = HorizontalFacing(apartmentBuilding != null ? apartmentBuilding : door);
            Vector3 apartmentRight = Vector3.Cross(Vector3.up, apartmentFront);
            Vector3 fatherPosition = TargetPosition(apartmentDoorCollider, apartmentDoor, fatherOriginalPose.Position) +
                apartmentRight * fatherSideOffset + apartmentFront * fatherFrontOffset;
            fatherPosition.y = fatherOriginalPose.Position.y;
            q1OldMan.position = fatherPosition;
            q1OldMan.rotation = Quaternion.LookRotation(apartmentFront, Vector3.up);
            ApplyStandingPoint(q1OldMan, apartmentStandingPoint);
            elderOutsidePosition = q1OldMan.position;
            elderOutsideRotation = q1OldMan.rotation;
            Vector3 laundryFront = HorizontalFacing(laundryBuilding != null ? laundryBuilding :
                laundryDoorCollider != null ? laundryDoorCollider.transform : laundryDoor);
            Vector3 daughterPosition = TargetPosition(laundryDoorCollider, laundryDoor, daughterOriginalPose.Position) +
                laundryFront * laundryOwnerFrontOffset;
            daughterPosition.y = daughterOriginalPose.Position.y;
            q1LaundryBoss.position = daughterPosition;
            q1LaundryBoss.rotation = Quaternion.LookRotation(laundryFront, Vector3.up);
            ApplyStandingPoint(q1LaundryBoss, laundryStandingPoint);
            fatherArms = default(ArmPose);
            cleaner.SetActive(true);
            laundryAnimation = q1LaundryBoss.GetComponent<LaundryOwnerAnimation>();
            if (laundryAnimation == null) laundryAnimation = q1LaundryBoss.gameObject.AddComponent<LaundryOwnerAnimation>();
            daughterArms = default(ArmPose);
            if (!laundryAnimation.Configure(this, laundryStandingPoint, player.transform, laundryAnimationSettings, laundryBones))
            {
                // Preserve the original static presentation if the rig cannot be driven.
                daughterArms = new ArmPose(q1LaundryBoss, laundryBones);
                daughterArms.Relax(q1LaundryBoss);
            }
            elderHead = projectionistBones.Resolve(q1OldMan, HumanBodyBones.Head, "head");
            if (elderHead == null)
                Debug.LogWarning("Q1 projectionist head could not be resolved. Head gestures are skipped and the photo uses model bounds. " +
                    "Configure a Humanoid Avatar or assign the Head bone under Projectionist Bones.", this);
            elderHeadRestRotation = elderHead != null ? elderHead.localRotation : Quaternion.identity;
            if (projectionistLetterTemplate == null)
                throw new InvalidOperationException("Assign the Q2 letter model as the projectionist's letter template.");
            // Preserve the imported model's world scale and all authored Q2 materials/children.
            heldLetter = Instantiate(projectionistLetterTemplate, q1OldMan, true);
            heldLetter.name = "Q1 letter prop";
            heldLetter.transform.localPosition = new Vector3(0f, 1.15f, 0.32f);
            heldLetter.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            heldLetter.SetActive(false);
            projectionistAnimation = q1OldMan.GetComponent<NpcInteractionAnimation>();
            if (projectionistAnimation == null) projectionistAnimation = q1OldMan.gameObject.AddComponent<NpcInteractionAnimation>();
            if (!projectionistAnimation.Configure(this, player.transform, heldLetter, null, theatreLookTarget, projectionistAnimationSettings, projectionistBones))
                PresentProjectionistFallback();
            projectionistAnimation.SetLetterPalmOffset(new Vector3(0f, -.02f, 0f));
            elder.SetActive(false);
        }

        private Vector3 ElderLookPosition()
        {
            if (elderHead != null) return elderHead.position;
            Bounds bounds = default;
            bool found = false;
            foreach (Renderer renderer in q1OldMan.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                    heldLetter != null && renderer.transform.IsChildOf(heldLetter.transform)) continue;
                if (!found) bounds = renderer.bounds;
                else bounds.Encapsulate(renderer.bounds);
                found = true;
            }
            return found ? bounds.center + Vector3.up * bounds.extents.y * 0.7f :
                q1OldMan.position + q1OldMan.up * Mathf.Abs(q1OldMan.lossyScale.y);
        }

        private static void ApplyStandingPoint(Transform npc, Transform standingPoint)
        {
            if (npc != null && standingPoint != null)
                npc.SetPositionAndRotation(standingPoint.position, standingPoint.rotation);
        }

        private static Vector3 HorizontalFacing(Transform building)
        {
            Vector3 forward = Vector3.ProjectOnPlane(building != null ? building.forward : Vector3.forward, Vector3.up);
            return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
        }

        private static Vector3 TargetPosition(Collider collider, Transform fallback, Vector3 defaultPosition) =>
            IsSceneColliderReady(collider) ? collider.bounds.center : fallback != null ? fallback.position : defaultPosition;

        private bool MailboxColliderReady => IsTargetColliderReady(mailboxCollider);
        private bool LaundryConfirmed => GameSessionState.GetFlag(GameSessionState.Q1TalkedLaundry);
        private bool DirectionsConfirmed => LaundryConfirmed && GameSessionState.GetFlag(GameSessionState.Q1TalkedConvenience);
        private bool CanStartDoorAttempt => letterOwned && door != null && DirectionsConfirmed &&
            (stage == Stage.Searching || stage == Stage.DoorReady);
        private bool MailboxConfirmed => DirectionsConfirmed && GameSessionState.GetFlag(GameSessionState.Q1SawMailbox) &&
            MemoryCaptureService.TryGet(MemoryCaptureService.Q1Mailbox, out _);



        private readonly struct ArmPose
        {
            private readonly Transform left;
            private readonly Transform right;
            private readonly Quaternion leftRotation;
            private readonly Quaternion rightRotation;

            public ArmPose(Transform character, NpcBoneBindings bindings = null)
            {
                bindings = bindings ?? new NpcBoneBindings();
                left = bindings.Resolve(character, HumanBodyBones.LeftUpperArm, "upperarm_l");
                right = bindings.Resolve(character, HumanBodyBones.RightUpperArm, "upperarm_r");
                leftRotation = left != null ? left.localRotation : Quaternion.identity;
                rightRotation = right != null ? right.localRotation : Quaternion.identity;
            }

            public void Relax(Transform character)
            {
                if (left == null || right == null || left == right) return;
                left.rotation = Quaternion.AngleAxis(65f, character.forward) * left.rotation;
                right.rotation = Quaternion.AngleAxis(-65f, character.forward) * right.rotation;
            }

            public void Restore()
            {
                if (left != null) left.localRotation = leftRotation;
                if (right != null) right.localRotation = rightRotation;
            }
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        private static void Tint(Renderer renderer, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }
    }
}
