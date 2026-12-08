using System;
using System.Collections;
using System.Collections.Generic;
using ImPossible.PostOffice.Common;
using ImPossible.PostOffice.H3;
using ImPossible.Shared;
using ImPossible.Shared.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ImPossible.PostOffice.S1
{
    /// <summary>The playable S1 desk flow in Assets/Scenes/PostOffice.unity.</summary>
    public sealed class S1OpeningController : MonoBehaviour, IPostOfficeDesk
    {
        private enum Mode { Video, Desk, LiftingLetter, Inspect, FlippingLetter, ReturningLetter, PlacingLetter, Stamping, AutoSort, End }
        private enum FlowStage { Intro, Tutorial, TimeCard, CraneLanding, VideoOne, Auto, Complete }
        private const float InspectionDistance = 0.36f;
        private const float InspectionDragPixelsPerFlip = 420f;
        private const float InspectionSnapDuration = 0.36f;
        private const float InspectionMaxTurnDegreesPerSecond = 240f;
        private const int SortingTutorialPromptLetterCount = 2;
        private const float AutomaticFrameScreenFraction = .08f;
        private const float AutomaticFrameTransitionSeconds = .6f;
        public const int OpeningTimeMinutes = 8 * 60 + 43;
        private static readonly int[] AutomaticTimesMinutes = { 9 * 60 + 16, 10 * 60 + 48, 12 * 60 + 3 };

        public static int GetAutomaticTimeMinutes(int index) => AutomaticTimesMinutes[index];
        public int CurrentTimeMinutes { get; private set; } = OpeningTimeMinutes;
        public Quaternion OpeningDeskRotation => deskStartRotation;

        [Header("Prototype content")]
        public LetterDefinition[] letters = S1PrototypeContent.CreateLetters();

        [Header("Selected envelope atlases (same order as letters)")]
        public Texture2D[] unstampedLetterTextures;
        public Texture2D[] stampedLetterTextures;

        [Header("Scene references")]
        public Camera deskCamera;
        public Transform letterPile;
        public GameObject coffeeCup;
        public GameObject craneOnTable;
        [SerializeField] private WeekGame seatedProps;
        public TMP_FontAsset videoFont;
        [Tooltip("Optional S01 time-card font. Falls back to videoFont when unassigned.")]
        public TMP_FontAsset timeCardFont;
        [Tooltip("Chapter-one body font. Time cards use their separate timeCardFont.")]
        public TMP_FontAsset chapterTextFont;
        [Tooltip("Independent outline preset for chapter prompts; never edits the shared font material.")]
        public Material chapterPromptMaterial;

        public static float ChapterUISize(float baseSize) => baseSize * 1.1f;
        public static Color ChapterPromptColor => new Color32(232, 241, 255, 255);
        public static Color ChapterUIForeground(Color color)
        {
            if (color.r > .75f && color.g > .5f && color.r - color.b > .06f)
            {
                var readable = ChapterPromptColor;
                readable.a = color.a;
                return readable;
            }
            return color;
        }

        public void ApplyChapterPromptStyle(TMP_Text text)
        {
            if (text == null || chapterTextFont == null) return;
            text.color = ChapterUIForeground(text.color);
            if (chapterPromptMaterial != null) text.fontSharedMaterial = chapterPromptMaterial;
        }

        [Header("Delivered S01 videos")]
        public VideoClip video00Clip;
        public VideoClip video01Clip;

        [Header("Delivered office sounds")]
        public S1AudioFeedback audioFeedback;
        [Range(0f, 0.25f)] public float craneLandingSoundLeadSeconds = 0.1f;

        [Header("Paper crane entrance")]
        [Min(0.1f)] public float craneCameraReturnSeconds = 0.8f;

        [Header("Opening exit")]
        [SerializeField] private bool continuousChapterExit;
        private bool deskLookOwned = true;
        private bool quietDeskLook;
        private PostOfficeS02Choice seatedPropsChoice;
        private Quaternion deskLookBaseRotation;
        private Vector2 deskLookTarget, deskLookVelocity;
        private readonly LeftDragGesture deskGesture = new LeftDragGesture();
        private Mode deskGestureMode;
        private bool deskGestureCanLook, deskGestureCanTap;
        public bool OpeningFinished => flowStage == FlowStage.Complete;
        public bool ContinuousChapterExit => continuousChapterExit;
        private bool externalDeskStartRequested;
        public bool ExternalDeskStartPrepared { get; private set; }
        public TMP_Text TimeCardTemplate => timeCardText;
        public TMP_Text SortingPromptTemplate => statusText;

        /// <summary>Arrival owners request before Awake; unlike NewGame this preserves the shared run.</summary>
        public bool RequestExternalDeskStart()
        {
            if (run != null) return false;
            externalDeskStartRequested = true;
            return true;
        }
#if UNITY_EDITOR
        private bool developmentWeekStartRequested;
        public bool DevelopmentWeekStartPrepared { get; private set; }

        /// <summary>Only the chapter's early Awake may request this initial Editor shortcut.</summary>
        public void RequestDevelopmentWeekStart() => developmentWeekStartRequested = true;
#endif

        /// <summary>Configure before S01 ends; standalone remains the default.</summary>
        public void SetContinuousChapterExit(bool continuous)
        {
            continuousChapterExit = continuous;
            if (endPanel != null && OpeningFinished && externalDesk == null)
                endPanel.SetActive(!continuous);
        }

        /// <summary>Hand off look without disabling the desk's animation/sequence owner.</summary>
        public void SetDeskLookOwnership(bool owned, bool allowQuietDesk = false)
        {
            if (deskLookOwned != owned || quietDeskLook != allowQuietDesk) StopDeskLook();
            if (!owned) ClearSeatedDeskProps();
            deskLookOwned = owned;
            quietDeskLook = allowQuietDesk;
        }

        public void SetDeskViewPose(Transform pose)
        {
            if (pose != null) SetDeskViewPose(pose.position, pose.rotation);
        }
        public void SetDeskViewPose(Vector3 position, Quaternion rotation)
        {
            if (deskCamera == null) return;
            deskCamera.transform.SetPositionAndRotation(position, rotation);
            deskLookBaseRotation = rotation;
            yaw = pitch = 0f;
            StopDeskLook();
        }

        /// <summary>Called behind S04's opaque day cover before moving the seated view.</summary>
        public void BeginDeskViewReframe()
        {
            StopDeskLook();
            inspectOutsidePressed = inspectOutsideDragged = false;
            if (activeLetter != null && mode == Mode.LiftingLetter)
            {
                if (letterRoutine != null) StopCoroutine(letterRoutine);
                var view = deskCamera.transform;
                var back = Quaternion.LookRotation(-view.up, -view.forward) *
                    Quaternion.AngleAxis(180f, Vector3.forward);
                activeLetter.SetPositionAndRotation(view.position + view.forward * InspectionDistance, back);
                FinishLetterInspection();
            }
            else if (activeLetter != null && mode == Mode.Inspect && inspectDragging)
            {
                // A held mouse gesture must not resume against the old screen coordinates.
                activeLetter.rotation = inspectDragStartRotation;
                inspectTurn = inspectDragStartTurn;
                inspectDragAngle = 0f;
            }
            inspectDragging = false;
        }

        /// <summary>Move the view while keeping an inspected envelope in the same camera space.</summary>
        public void ReframeDeskViewPose(Vector3 position, Quaternion rotation)
        {
            if (deskCamera == null) return;
            var previousPosition = deskCamera.transform.position;
            var difference = rotation * Quaternion.Inverse(deskCamera.transform.rotation);
            bool inspecting = activeLetter != null && (mode == Mode.Inspect || mode == Mode.FlippingLetter);
            var letterPosition = inspecting ? activeLetter.position : Vector3.zero;
            var letterRotation = inspecting ? activeLetter.rotation : Quaternion.identity;
            SetDeskViewPose(position, rotation);
            if (!inspecting) return;
            activeLetter.SetPositionAndRotation(position + difference * (letterPosition - previousPosition),
                difference * letterRotation);
            inspectDragStartRotation = difference * inspectDragStartRotation;
            Physics.SyncTransforms();
        }

        public event Action RunStarted;
        /// <summary>Narrative minutes after midnight, shared by the time label and office visuals.</summary>
        public event Action<int> DeskTimeChanged;
        public event Action TutorialCompleted;
        public event Action<string> VideoStarted;
        public event Action<string> VideoCompleted;
        public event Action OpeningCompleted;
        /// <summary>In-game animation hook (Assets/InGameAnimation, BodhiAutoStamp): when set and it returns a routine
        /// (controller, letter index, letter count, letter visual), that routine shows one automatic letter with Bodhi's
        /// hands instead of the flying stamp and letter. The imprint and the run state below stay as they are.</summary>
        public static Func<S1OpeningController, int, int, Transform, IEnumerator> AutomaticLetterOverride;
        private PlayerControlGate sharedControl;
        private SharedSequencePresenter sharedSequence;
        private S1VideoPlayback videoPlayback;
        private Func<bool> developmentVideoSkip;
        private object developmentVideoOwner;
        private string developmentVideoId;
        public string DevelopmentVideoId => CanSkipDevelopmentVideo ? developmentVideoId : null;
        public bool CanSkipDevelopmentVideo => isActiveAndEnabled && developmentVideoSkip != null &&
            sharedSequence != null && sharedSequence.IsPlaying;

        /// <summary>Only the temporary development UI calls this; normal playback never changes.</summary>
        public bool TrySkipDevelopmentVideo()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!CanSkipDevelopmentVideo || Time.timeScale <= 0f) return false;
            var request = developmentVideoSkip;
            if (!request()) return false;
            if (developmentVideoSkip == request) developmentVideoSkip = null;
            sharedControl?.ConsumeInput();
            return true;
#else
            return false;
#endif
        }

        private S1RunState run;
        private S1DeskMailSession s1Desk;
        private PostOfficeMailDeck externalDesk;
        private PostOfficeAutomaticWork preparedAutomaticWork;
        private Coroutine externalWorkRoutine;
        private Vector3[] externalHomePositions;
        private Quaternion[] externalHomeRotations;
        private int externalRevision;
        private int externalGeneration;
        private bool externalWorkFinished;
        private Transform automaticWorkProp;
        private const string S10BackgroundWorkSegment = "S10.2/background";
        private readonly Queue<(int AuthoredIndex, Transform Visual, Texture Texture)> s10EnvelopePreviews =
            new Queue<(int AuthoredIndex, Transform Visual, Texture Texture)>();
        public Transform AutomaticWorkProp => automaticWorkProp;
        private SharedGameSession deskSession;
        public PostOfficeMailReadMemory ReadMemory { get; } = new PostOfficeMailReadMemory();
        public bool HasExternalDeskSession => externalDesk != null;
        public PostOfficeMailDeck ExternalDeskState => externalDesk;
        public bool IsRepeatingAutomaticDesk { get; private set; }
        public int AutomaticLetterCompletedCount { get; private set; }
        public bool AutomaticWorkPausedByView { get; private set; }
        public bool AutomaticWorkPausedForPhone { get; private set; }
        public float AutomaticWorkClock { get; private set; }
        private bool AutomaticWorkSuspended => IsRepeatingAutomaticDesk &&
            (AutomaticWorkPausedByView || Time.timeScale <= 0f);
        private float DeskAnimationDelta => AutomaticWorkSuspended ? 0f : Time.deltaTime;
        private bool AutomaticStepBlocked => AutomaticWorkSuspended ||
            IsRepeatingAutomaticDesk && AutomaticWorkPausedForPhone;
        // A stamp already in motion must settle on the desk before the view pause takes effect.
        // The automatic-work coroutine still gates the next pickup or stamp on that pause.
        private float StampAnimationDelta => Time.timeScale <= 0f ? 0f : Time.deltaTime;

        public void SetAutomaticWorkPausedByView(bool paused)
        {
            AutomaticWorkPausedByView = paused && (IsRepeatingAutomaticDesk ||
                preparedAutomaticWork != null && preparedAutomaticWork.repeatUntilCancelled);
        }

        public void SetAutomaticWorkPausedForPhone(bool paused)
        {
            AutomaticWorkPausedForPhone = paused && (IsRepeatingAutomaticDesk ||
                preparedAutomaticWork != null && preparedAutomaticWork.repeatUntilCancelled);
        }

        private IEnumerator WaitForAutomaticWork(bool includePhone = false)
        {
            while (includePhone ? AutomaticStepBlocked : AutomaticWorkSuspended) yield return null;
        }

        public bool CanUseDeskPhone => isActiveAndEnabled && DeskInputAvailable() &&
            (mode == Mode.Desk || IsRepeatingAutomaticDesk && mode == Mode.AutoSort ||
                mode == Mode.End && externalDesk != null &&
                !externalDesk.IsAutomatic && externalDesk.IsFinished);
        public bool HasPreparedAutomaticDesk => preparedAutomaticWork != null && externalDesk != null &&
            externalDesk.IsAutomatic && mode == Mode.End && ExternalWorkIsCurrent(externalRevision);
        public event Action DeskWorkCompleted;
        public event Action DeskWorkCancelled;
        private IPostOfficeMailSession DeskState => (IPostOfficeMailSession)externalDesk ?? s1Desk;
        private bool ShowSortingTutorialPrompts => externalDesk == null &&
            flowStage == FlowStage.Tutorial && run != null &&
            run.CompletedCount < SortingTutorialPromptLetterCount;
        private Transform CurrentDeskVisual => externalDesk != null
            ? externalDesk.CurrentAuthoredIndex < 0 ? null : authoredVisuals[externalDesk.CurrentAuthoredIndex]
            : run.CurrentLetter == null ? null : letterVisuals[run.CurrentLetterIndex];
        private Mode mode;
        private FlowStage flowStage;
        private Transform[] letterVisuals;
        private Transform[] authoredVisuals;
        private Material[] automaticEnvelopeMaterials;
        private GameObject canvas;
        private GameObject automaticFrame;
        private RectTransform automaticFrameTop, automaticFrameBottom;
        private float automaticFrameAmount, automaticFrameTarget;
        private GameObject videoPanel;
        private GameObject endPanel;
        private TextMeshProUGUI statusText;
        private TextMeshProUGUI timeCardText;
        private TextMeshProUGUI videoTitle;
        private TextMeshProUGUI videoSubtitle;
        private Image videoProgress;
        private TextMeshProUGUI endText;
        private Coroutine statusRoutine;
        private Coroutine sequenceRoutine;
        private Coroutine stampRoutine;
        private Coroutine letterRoutine;
        private Transform activeStamp;
        private Transform activeLetter;
        private Vector3 stampHomePosition;
        private Quaternion stampHomeRotation;
        private Vector3 letterHomePosition;
        private Quaternion letterHomeRotation;
        private Quaternion inspectDragStartRotation;
        private float inspectTurn;
        private float inspectDragStartTurn;
        private float inspectDragAngle;
        private float inspectDragStartX;
        private float inspectDragPixels;
        private bool inspectDragging;
        private bool inspectOutsidePressed;
        private bool inspectOutsideDragged;
        private Vector2 inspectOutsidePressPosition;
        private bool inspectFlipSoundPlayed;
        private Vector3 deskStartPosition;
        private Quaternion deskStartRotation;
        private float deskStartFieldOfView;
        private float yaw;
        private float pitch;
        private int autoTimeIndex;
        private float idleElapsed;
        private bool firstHighlightShown;
        private bool firstPromptShown;
        private bool openingInteractPromptActive;
        private Transform highlightedTarget;
        private Vector3 highlightedScale;
        private Vector3 craneHomePosition;
        private Quaternion craneHomeRotation;

        private static readonly string[] IntroLines =
        {
            "A misspelled address.", "Someone who moved.", "A building that is gone.", "A letter no one would accept.", "A letter that came too late."
        };
        private static readonly string[] CraneLines =
        {
            "A Little Paper Crane Falls. Emilia is standing there, two coffees in one hand.", "Emilia：You missed one.",
            "Me：That's not a letter.", "Emilia：It's paper.", "Me：That's not the rule.",
            "Emilia：Then hold it.", "Bodhi laughs. Emilia turns and goes."
        };

        private void Awake()
        {
            if (seatedProps != null && seatedProps.chapter != null)
                seatedPropsChoice = seatedProps.chapter.GetComponent<PostOfficeS02Choice>();
            if (deskCamera == null) deskCamera = Camera.main;
            if (letterPile == null || deskCamera == null)
            {
                Debug.LogError("S1 opening needs a desk camera and letter pile.", this);
                enabled = false;
                return;
            }

            int authoredCount = S1RunState.AuthoredCount;
            if (letterPile.childCount != authoredCount || letters == null || letters.Length != authoredCount)
            {
                Debug.LogError("S1 needs five selected Letter objects and five serialized letters in matching order.", this);
                enabled = false;
                return;
            }
            if (unstampedLetterTextures == null || stampedLetterTextures == null ||
                unstampedLetterTextures.Length != authoredCount || stampedLetterTextures.Length != authoredCount ||
                Array.Exists(unstampedLetterTextures, texture => texture == null) ||
                Array.Exists(stampedLetterTextures, texture => texture == null))
            {
                Debug.LogError("S1 needs five envelope atlas pairs in the selected L01, L02, L03, L05, L08 order.", this);
                enabled = false;
                return;
            }
            letterVisuals = new Transform[authoredCount + S1RunState.AutomaticCount];
            authoredVisuals = new Transform[authoredCount];
            for (int i = 0; i < authoredCount; i++)
                authoredVisuals[i] = letterPile.GetChild(i);
            for (int i = 0; i < authoredCount; i++)
                letterVisuals[i] = authoredVisuals[i];

            automaticEnvelopeMaterials = new Material[S1RunState.AutomaticCount];
            for (int i = 0; i < S1RunState.AutomaticCount; i++)
            {
                var sourceRenderer = authoredVisuals[i].GetComponentInChildren<Renderer>(true);
                if (sourceRenderer == null || sourceRenderer.sharedMaterial == null)
                {
                    Debug.LogError("S1 needs rendered L01-L03 envelopes for automatic sorting.", this);
                    enabled = false;
                    return;
                }
                automaticEnvelopeMaterials[i] = new Material(sourceRenderer.sharedMaterial)
                {
                    name = "S1 Automatic Envelope L0" + (i + 1) + " (Runtime)"
                };
                ApplyAutomaticTexture(i, false);
                var original = authoredVisuals[authoredCount - S1RunState.AutomaticCount + i];
                var automatic = Instantiate(original.gameObject, letterPile).transform;
                automatic.name = "Automatic Letter L0" + (i + 1) + " Visual";
                automatic.GetComponent<S1WorldTarget>().letterIndex = authoredCount + i;
                foreach (var renderer in automatic.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (int j = 0; j < materials.Length; j++) materials[j] = automaticEnvelopeMaterials[i];
                    renderer.sharedMaterials = materials;
                }
                letterVisuals[authoredCount + i] = automatic;
            }
            if (craneOnTable != null)
            {
                craneHomePosition = craneOnTable.transform.position;
                craneHomeRotation = craneOnTable.transform.rotation;
            }
            deskStartPosition = deskCamera.transform.position;
            deskStartRotation = deskCamera.transform.rotation;
            deskLookBaseRotation = deskStartRotation;
            deskStartFieldOfView = deskCamera.fieldOfView;
            sharedControl = GetComponent<PlayerControlGate>();
            if (sharedControl == null) sharedControl = gameObject.AddComponent<PlayerControlGate>();
            var bridge = GetComponent<S1SharedBridge>();
            if (bridge == null) bridge = gameObject.AddComponent<S1SharedBridge>();
            bridge.Connect(this);
            deskSession = SharedGameSession.Ensure();
            deskSession.RunResetting += CancelDeskSession;
            deskSession.RunReset += ReadMemory.Clear;
            BuildInterface();
            if (externalDeskStartRequested)
            {
                ResetOpening(false, false);
                return;
            }
#if UNITY_EDITOR
            NewGame(!developmentWeekStartRequested);
#else
            NewGame();
#endif
        }

        private void OnDisable()
        {
            videoPlayback?.Cancel();
            audioFeedback?.StopAll();
            CancelDeskSession();
            StopStampAnimation();
            StopLetterMotion();
            if (sequenceRoutine != null) StopCoroutine(sequenceRoutine);
            if (sharedSequence != null) sharedSequence.Cancel();
            ClearHighlight();
        }

        private void OnDestroy()
        {
            if (deskSession != null)
            {
                deskSession.RunResetting -= CancelDeskSession;
                deskSession.RunReset -= ReadMemory.Clear;
            }
            if (automaticEnvelopeMaterials == null) return;
            foreach (var material in automaticEnvelopeMaterials)
                if (material != null) Destroy(material);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) StopDeskLook();
        }

        private void Update()
        {
            UpdateAutomaticFrame();
            if (externalDesk != null && externalGeneration != SharedGameSession.Ensure().RunGeneration)
                CancelDeskSession();
            if (IsRepeatingAutomaticDesk && !AutomaticWorkPausedForPhone)
                AutomaticWorkClock += Mathf.Max(0f, DeskAnimationDelta);
            var mouse = Mouse.current;
            bool controlsAvailable = Application.isFocused && Time.timeScale > 0f &&
                (sharedControl == null || !sharedControl.InputConsumed);
            bool tutorialDesk = externalDesk == null && flowStage == FlowStage.Tutorial;
            bool choiceDesk = seatedPropsChoice != null && seatedPropsChoice.HasSeatedPropOwnership;
            bool propScope = deskLookOwned && seatedProps != null && seatedProps.isActiveAndEnabled &&
                (tutorialDesk || choiceDesk);
            if (!propScope) ClearSeatedDeskProps();
            bool viewingProp = propScope && seatedProps.SeatedPropViewing;
            bool canLook = controlsAvailable && mouse != null && deskLookOwned &&
                !viewingProp &&
                (sharedControl == null || sharedControl.Allows(ControlChannels.Look)) &&
                (mode == Mode.Desk || mode == Mode.AutoSort ||
                 (quietDeskLook && mode == Mode.End && OpeningFinished));
            bool canInteract = controlsAvailable && (sharedControl == null || sharedControl.Allows(ControlChannels.Interact));
            bool canTapProp = propScope && (tutorialDesk
                ? viewingProp || (mode == Mode.Desk && !DeskState.SelectedStamp.HasValue)
                : seatedPropsChoice.CanUseSeatedProps);
            bool canTap = canInteract && (mode == Mode.Desk || canTapProp);
            if (deskGestureMode != mode || deskGestureCanLook != canLook || deskGestureCanTap != canTap)
            {
                StopDeskLook();
                deskGestureMode = mode;
                deskGestureCanLook = canLook;
                deskGestureCanTap = canTap;
            }
            bool overUi = (canLook || canTap) && mouse != null &&
                (mouse.leftButton.wasPressedThisFrame || mouse.leftButton.wasReleasedThisFrame) &&
                EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            deskGesture.Sample(mouse, canLook || canTap, !overUi);
            if (canLook) FollowDeskLook(deskGesture.DragDelta);
            if (!canInteract) return;
            if (mode == Mode.Inspect)
            {
                UpdateLetterInspection();
                return;
            }
            if (tutorialDesk && run.CompletedCount == 0 && mode == Mode.Desk && !viewingProp)
                UpdateFirstLetterHint();
            if (!canTap || !deskGesture.ClickReleased || overUi) return;
            if (viewingProp)
            {
                if (canTapProp) seatedProps.CloseSeatedProp();
                return;
            }

            var ray = deskCamera.ScreenPointToRay(deskGesture.ClickPoint);
            if (mode != Mode.Desk)
            {
                if (canTapProp && seatedProps.TryClickSeatedProp(ray)) StopDeskLook();
                return;
            }
            var hits = Physics.RaycastAll(ray, 20f);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                var target = hit.collider.GetComponentInParent<S1WorldTarget>();
                if (target == null || !target.gameObject.activeInHierarchy) continue;
                if (target.kind == S1TargetKind.Letter && target.transform != CurrentDeskVisual) continue;
                Activate(target);
                return;
            }
            if (canTapProp && seatedProps.TryClickSeatedProp(ray))
            {
                StopDeskLook();
                return;
            }
            if (DeskState.SelectedStamp.HasValue)
            {
                DeskState.ClearStampSelection();
                StopStampAnimation();
            }
        }

        internal void ClearSeatedDeskProps()
        {
            if (seatedProps != null && seatedProps.ClearSeatedProps()) StopDeskLook();
            if (statusText != null) statusText.enabled = true;
        }

        internal bool ShowsSeatedPropCaption => seatedProps != null && seatedProps.SeatedPropCaptionVisible;

        private void FollowDeskLook(Vector2 dragPixels)
        {
            if (dragPixels != Vector2.zero)
            {
                var turn = new Vector2(dragPixels.x, -dragPixels.y) * SeatedLookMotion.DegreesPerPixel;
                deskLookTarget = SeatedLookMotion.ReviewWeek.DragTarget(deskLookTarget, turn, deskLookBaseRotation);
            }

            var current = new Vector2(yaw, pitch);
            var next = SeatedLookMotion.Follow(current, deskLookTarget, ref deskLookVelocity,
                SeatedLookMotion.SmoothSeconds, Time.deltaTime);
            if (next.Equals(current)) return;
            yaw = next.x;
            pitch = next.y;
            deskCamera.transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) *
                deskLookBaseRotation * Quaternion.AngleAxis(pitch, Vector3.right);
        }

        private void StopDeskLook()
        {
            deskGesture.Reset();
            deskLookTarget = new Vector2(yaw, pitch);
            deskLookVelocity = Vector2.zero;
        }

        private bool CanPutDownLetter => isActiveAndEnabled && mode == Mode.Inspect &&
            activeLetter != null && DeskState?.CurrentLetter != null &&
            !inspectDragging && Time.timeScale > 0f && DeskInputAvailable();

        private void LateUpdate()
        {
            if (statusText != null) statusText.enabled = !ShowsSeatedPropCaption;
            // A press interrupted by a modal, pause or phase change cannot close a later view.
            if (!CanPutDownLetter || Mouse.current == null || !Mouse.current.leftButton.isPressed)
                inspectOutsidePressed = inspectOutsideDragged = false;
        }

        private bool IsPointerOverInspectedLetter(Vector2 pointer)
        {
            if (activeLetter == null || deskCamera == null) return false;
            var ray = deskCamera.ScreenPointToRay(pointer);
            foreach (var renderer in activeLetter.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                // Test the model's oriented local box, independent of desk/world colliders.
                var localRay = new Ray(renderer.transform.InverseTransformPoint(ray.origin),
                    renderer.transform.InverseTransformVector(ray.direction));
                if (renderer.localBounds.IntersectRay(localRay)) return true;
            }
            return false;
        }

        private void UpdateLetterInspection()
        {
            if (Time.timeScale <= 0f) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CloseLetterView();
                return;
            }
            if (Mouse.current == null) return;
            var pointer = Mouse.current.position.ReadValue();
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                inspectOutsidePressed = inspectOutsideDragged = false;
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
                if (!IsPointerOverInspectedLetter(pointer))
                {
                    inspectOutsidePressed = CanPutDownLetter;
                    inspectOutsidePressPosition = pointer;
                }
                else
                {
                    inspectDragging = true;
                    inspectDragStartTurn = inspectTurn;
                    inspectDragStartRotation = activeLetter.rotation;
                    inspectDragAngle = 0f;
                    inspectDragStartX = pointer.x;
                    inspectDragPixels = 0f;
                    inspectFlipSoundPlayed = false;
                }
            }
            if (inspectOutsidePressed)
            {
                float clickSlop = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 5f;
                if ((pointer - inspectOutsidePressPosition).sqrMagnitude > clickSlop * clickSlop)
                    inspectOutsideDragged = true;
                if (Mouse.current.leftButton.wasReleasedThisFrame)
                {
                    bool close = !inspectOutsideDragged && !IsPointerOverInspectedLetter(pointer) &&
                        (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
                    inspectOutsidePressed = inspectOutsideDragged = false;
                    if (close) CloseLetterView();
                }
                return;
            }
            if (!inspectDragging) return;
            if (Mouse.current.leftButton.isPressed || Mouse.current.leftButton.wasReleasedThisFrame)
            {
                inspectDragPixels = Mouse.current.position.ReadValue().x - inspectDragStartX;
                if (!Mouse.current.leftButton.wasReleasedThisFrame)
                {
                    float targetAngle = Mathf.Clamp(inspectDragPixels / InspectionDragPixelsPerFlip, -1f, 1f) * 180f;
                    inspectDragAngle = Mathf.MoveTowards(inspectDragAngle, targetAngle,
                        InspectionMaxTurnDegreesPerSecond * Time.deltaTime);
                    SetInspectionRotation();
                }
            }
            if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                inspectDragging = false;
                float targetAngle = Mathf.Abs(inspectDragPixels) >= InspectionDragPixelsPerFlip * 0.5f ?
                    180f * Mathf.Sign(inspectDragPixels) : 0f;
                mode = Mode.FlippingLetter;
                letterRoutine = StartCoroutine(SnapInspectedLetter(targetAngle));
            }
        }

        private void SetInspectionRotation()
        {
            if (!inspectFlipSoundPlayed && Mathf.Abs(inspectDragAngle) >= 12f)
            {
                inspectFlipSoundPlayed = true;
                audioFeedback?.Play(S1AudioCue.LetterFlip);
            }
            // Local forward points down the screen, so the edge on the drag side
            // recedes on both envelope faces.
            activeLetter.rotation = inspectDragStartRotation *
                Quaternion.AngleAxis(inspectDragAngle, Vector3.forward);
        }

        private IEnumerator SnapInspectedLetter(float targetAngle)
        {
            float start = inspectDragAngle;
            float elapsed = 0f;
            while (elapsed < InspectionSnapDuration || inspectDragAngle != targetAngle)
            {
                elapsed += Time.deltaTime;
                float easedAngle = Mathf.Lerp(start, targetAngle,
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / InspectionSnapDuration)));
                inspectDragAngle = Mathf.MoveTowards(inspectDragAngle, easedAngle,
                    InspectionMaxTurnDegreesPerSecond * Time.deltaTime);
                SetInspectionRotation();
                yield return null;
            }
            inspectDragAngle = targetAngle;
            SetInspectionRotation();
            inspectTurn = Mathf.Abs(targetAngle) > 90f ? 1f - inspectDragStartTurn : inspectDragStartTurn;
            if (inspectTurn > 0.5f)
            {
                DeskState.ViewBack();
                DeskState.ViewArchive();
                ReadMemory.MarkBack(DeskState.CurrentLetter.id);
                ReadMemory.MarkArchive(DeskState.CurrentLetter.id);
                ShowInspectionHint("Drag to turn back, or click outside the letter to put it down.");
            }
            else
                ShowInspectionHint("Drag to turn the letter, or click outside the letter to put it down.");
            letterRoutine = null;
            mode = Mode.Inspect;
        }

        private void Activate(S1WorldTarget target)
        {
            if (mode != Mode.Desk) return;
            if (externalDesk == null && flowStage != FlowStage.Tutorial) return;
            if (externalDesk != null && (externalDesk.IsAutomatic || externalDesk.IsFinished)) return;
            if (target.kind == S1TargetKind.Basket) return;
            idleElapsed = 0f;
            ClearHighlight();
            switch (target.kind)
            {
                case S1TargetKind.Letter:
                    if (target.transform == CurrentDeskVisual)
                    {
                        if (DeskState.IsStamped) TryDropDeskLetter(DeskState.CurrentLetter.category);
                        else if (DeskState.SelectedStamp.HasValue) ImprintLetter();
                        else InspectLetter();
                    }
                    break;
                case S1TargetKind.Stamp:
                    Stamp(target);
                    break;
            }
        }

        public void NewGame() => NewGame(true);

        /// <summary>Retire desk presentation without publishing a new shared run or starting V00.</summary>
        public void PrepareForStartMenu()
        {
            if (run == null) return;
            ResetOpening(false, false);
            SetDeskLookOwnership(false);
        }

        private void NewGame(bool playIntro) => ResetOpening(playIntro, true);

        private void ResetOpening(bool playIntro, bool publishNewRun)
        {
            if (publishNewRun) SetDeskLookOwnership(true);
            externalDeskStartRequested = false;
            ExternalDeskStartPrepared = false;
#if UNITY_EDITOR
            DevelopmentWeekStartPrepared = false;
#endif
            videoPlayback?.Cancel();
            audioFeedback?.StopAll();
            CancelDeskSession();
            if (sequenceRoutine != null) StopCoroutine(sequenceRoutine);
            if (sharedSequence != null) sharedSequence.Cancel();
            StopStampAnimation();
            StopLetterMotion();
            ClearHighlight();
            ReadMemory.Clear();
            CurrentTimeMinutes = OpeningTimeMinutes;
            if (publishNewRun) RunStarted?.Invoke();
            DeskTimeChanged?.Invoke(CurrentTimeMinutes);
            run = S1SessionMemory.NewGame(S1PrototypeContent.CreateSessionLetters(letters));
            s1Desk = new S1DeskMailSession(run);
            Physics.SyncTransforms();
            for (int i = 0; i < authoredVisuals.Length; i++)
                ApplyAuthoredTexture(authoredVisuals[i], false);
            for (int i = 0; i < S1RunState.AutomaticCount; i++)
                ApplyAutomaticTexture(i, false);
            mode = Mode.Video;
            flowStage = FlowStage.Intro;
            yaw = pitch = 0f;
            deskLookBaseRotation = deskStartRotation;
            StopDeskLook();
            autoTimeIndex = 0;
            idleElapsed = 0f;
            firstHighlightShown = firstPromptShown = openingInteractPromptActive = false;
            deskCamera.transform.position = deskStartPosition;
            deskCamera.transform.rotation = deskStartRotation;
            deskCamera.fieldOfView = deskStartFieldOfView;
            if (statusRoutine != null) StopCoroutine(statusRoutine);
            inspectDragging = false;
            inspectTurn = 0f;
            if (coffeeCup != null) coffeeCup.SetActive(false);
            if (craneOnTable != null)
            {
                craneOnTable.transform.position = craneHomePosition;
                craneOnTable.transform.rotation = craneHomeRotation;
                craneOnTable.SetActive(false);
            }
            endPanel.SetActive(false);
            timeCardText.gameObject.SetActive(false);
            statusText.text = string.Empty;
            RefreshWorld();
            if (playIntro)
                sequenceRoutine = StartCoroutine(PlayVideoSlot("V00", 18f, IntroLines, 3f, StartTutorial));
            else if (!publishNewRun) PrepareExternalDeskStart();
#if UNITY_EDITOR
            else PrepareDevelopmentWeekStart();
#endif
        }

        private void PrepareExternalDeskStart()
        {
            sequenceRoutine = null;
            mode = Mode.End;
            flowStage = FlowStage.Complete;
            videoPanel.SetActive(false);
            if (craneOnTable != null)
            {
                craneOnTable.transform.SetPositionAndRotation(craneHomePosition, craneHomeRotation);
                craneOnTable.SetActive(true);
            }
            ExternalDeskStartPrepared = true;
        }

#if UNITY_EDITOR
        private void PrepareDevelopmentWeekStart()
        {
            // Make only the internal desk handoff ready. No letters are consumed,
            // and no TutorialCompleted / OpeningCompleted story events are emitted.
            sequenceRoutine = null;
            mode = Mode.End;
            flowStage = FlowStage.Complete;
            videoPanel.SetActive(false);
            CurrentTimeMinutes = AutomaticTimesMinutes[AutomaticTimesMinutes.Length - 1];
            DeskTimeChanged?.Invoke(CurrentTimeMinutes);
            if (coffeeCup != null) coffeeCup.SetActive(true);
            if (craneOnTable != null)
            {
                craneOnTable.transform.SetPositionAndRotation(craneHomePosition, craneHomeRotation);
                craneOnTable.SetActive(true);
            }
            DevelopmentWeekStartPrepared = true;
        }
#endif

        private void InspectLetter()
        {
            if (!DeskState.PickLetter()) return;
            inspectOutsidePressed = inspectOutsideDragged = false;
            openingInteractPromptActive = false;
            if (ShowSortingTutorialPrompts) ClearStatus();
            CaptureLetter(CurrentDeskVisual);
            audioFeedback?.Play(S1AudioCue.LetterPickup);
            mode = Mode.LiftingLetter;
            letterRoutine = StartCoroutine(LiftLetterForInspection());
        }

        private IEnumerator LiftLetterForInspection()
        {
            var cameraTransform = deskCamera.transform;
            var position = cameraTransform.position + cameraTransform.forward * InspectionDistance;
            var stampedSideRotation = Quaternion.LookRotation(-cameraTransform.up, -cameraTransform.forward);
            // Flip around the envelope's screen-vertical axis so its back stays upright.
            var backSideRotation = stampedSideRotation * Quaternion.AngleAxis(180f, Vector3.forward);
            yield return MoveLetter(activeLetter, letterHomePosition, position,
                letterHomeRotation, backSideRotation, 0.3f);
            FinishLetterInspection();
        }

        private void FinishLetterInspection()
        {
            letterRoutine = null;
            inspectTurn = 0f;
            inspectDragAngle = 0f;
            inspectDragging = false;
            mode = Mode.Inspect;
            ShowInspectionHint("Drag left or right to turn the letter, or click outside the letter to put it down.");
            RefreshWorld();
        }

        private void ApplyAuthoredTexture(Transform visual, bool stamped)
        {
            int index = Array.IndexOf(authoredVisuals, visual);
            if (index < 0) return;
            ApplyEnvelopeTexture(visual, stamped ? stampedLetterTextures[index] : unstampedLetterTextures[index]);
        }

        private static void ApplyEnvelopeTexture(Transform visual, Texture texture)
        {
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.materials)
                    SetEnvelopeMaterialTexture(material, texture);
        }

        private static void SetEnvelopeMaterialTexture(Material material, Texture texture)
        {
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            material.color = Color.white;
        }

        private void ApplyAutomaticTexture(int index, bool stamped)
        {
            var material = automaticEnvelopeMaterials[index];
            var texture = stamped ? stampedLetterTextures[index] : unstampedLetterTextures[index];
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            material.color = Color.white;
        }

        private void CaptureLetter(Transform letter)
        {
            activeLetter = letter;
            letterHomePosition = letter.position;
            letterHomeRotation = letter.rotation;
        }

        private IEnumerator PlaceLetterIntoBasket(MailCategory category, Collider basket)
        {
            yield return FlyLetterIntoBasket(activeLetter, basket, 0.45f, 0.28f);
            yield return new WaitForSeconds(0.12f);
            mode = Mode.Desk;
            RestoreActiveLetter();
            letterRoutine = null;
            Place(category, true);
        }

        private static IEnumerator MoveLetter(Transform letter, Vector3 from, Vector3 to,
            Quaternion fromRotation, Quaternion toRotation, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                letter.position = Vector3.LerpUnclamped(from, to, t);
                letter.rotation = Quaternion.SlerpUnclamped(fromRotation, toRotation, t);
                yield return null;
            }
            letter.position = to;
            letter.rotation = toRotation;
        }

        private void StartLetterReturn()
        {
            inspectDragging = false;
            mode = Mode.ReturningLetter;
            inspectOutsidePressed = inspectOutsideDragged = false;
            letterRoutine = StartCoroutine(ReturnLetterHome());
        }

        private IEnumerator ReturnLetterHome()
        {
            yield return MoveLetter(activeLetter, activeLetter.position, letterHomePosition,
                activeLetter.rotation, letterHomeRotation, 0.22f);
            audioFeedback?.Play(S1AudioCue.LetterDrop);
            letterRoutine = null;
            RestoreActiveLetter();
            mode = Mode.Desk;
            RefreshWorld();
            ShowSortingTutorialStatus("Choose the correct stamp to imprint the letter.");
        }

        private void RestoreActiveLetter()
        {
            if (activeLetter == null) return;
            activeLetter.position = letterHomePosition;
            activeLetter.rotation = letterHomeRotation;
            activeLetter = null;
            Physics.SyncTransforms();
        }

        private void StopLetterMotion()
        {
            if (letterRoutine != null) StopCoroutine(letterRoutine);
            letterRoutine = null;
            RestoreActiveLetter();
            inspectDragging = false;
            inspectOutsidePressed = inspectOutsideDragged = false;
        }

        private void CloseLetterView()
        {
            if (!CanPutDownLetter) return;
            if (ShowSortingTutorialPrompts) ClearStatus();
            StartLetterReturn();
        }

        private void Stamp(S1WorldTarget target)
        {
            var category = target.category;
            var result = DeskState.SelectStamp(category);
            if (result == MailActionResult.Accepted)
            {
                StopStampAnimation();
                activeStamp = target.transform;
                stampHomePosition = activeStamp.position;
                stampHomeRotation = activeStamp.rotation;
                ImprintLetter();
            }
            else if (result == MailActionResult.NeedsInspection)
                ShowSortingTutorialStatus("Open the letter before stamping.");
            else if (result == MailActionResult.WrongCategory)
            {
                StopStampAnimation();
                var letterType = category == MailCategory.Close
                    ? "an UNDELIVERED"
                    : "a " + category.ToString().ToUpperInvariant();
                ShowStatus($"This is not {letterType} letter. Check both sides.");
                stampRoutine = StartCoroutine(BounceWrongStamp(target.transform));
            }
            else if (result != MailActionResult.AlreadyProcessed && !openingInteractPromptActive)
                ShowSortingTutorialStatus("Pick up and inspect the top letter first.");
        }

        private IEnumerator BounceWrongStamp(Transform stamp)
        {
            audioFeedback?.Play(S1AudioCue.StampWrong);
            mode = Mode.Stamping;
            activeStamp = stamp;
            stampHomePosition = stamp.position;
            stampHomeRotation = stamp.rotation;
            var bumped = stampHomePosition + Vector3.up * 0.045f;
            yield return MoveStamp(stamp, stampHomePosition, bumped, stampHomeRotation, stampHomeRotation, 0.08f);
            yield return MoveStamp(stamp, bumped, stampHomePosition, stampHomeRotation, stampHomeRotation, 0.11f);
            activeStamp = null;
            stampRoutine = null;
            mode = Mode.Desk;
        }

        private void ImprintLetter()
        {
            if (!DeskState.SelectedStamp.HasValue || activeStamp == null) return;
            if (stampRoutine != null) StopCoroutine(stampRoutine);
            stampRoutine = null;
            mode = Mode.Stamping;
            stampRoutine = StartCoroutine(AnimateStamp(activeStamp, DeskState.SelectedStamp.Value, false));
        }

        private IEnumerator AnimateStamp(Transform stamp, MailCategory category, bool automatic, bool playSound = true)
        {
            var letter = CurrentDeskVisual;
            var letterRenderer = letter.GetComponentInChildren<Renderer>();
            var stampRenderer = stamp.GetComponentInChildren<Renderer>();
            var paperCenter = letterRenderer == null ? letter.position : letterRenderer.bounds.center;
            float paperTop = letterRenderer == null ? letter.position.y : letterRenderer.bounds.max.y;
            var stampOffset = stamp.position - stampHomePosition;
            var visibleStampCenter = stampRenderer == null ? stampHomePosition : stampRenderer.bounds.center - stampOffset;
            float stampBottom = stampRenderer == null ? stampHomePosition.y - 0.075f : stampRenderer.bounds.min.y - stampOffset.y;
            var contact = stampHomePosition + new Vector3(
                paperCenter.x - visibleStampCenter.x,
                paperTop - stampBottom + 0.003f,
                paperCenter.z - visibleStampCenter.z);
            var lifted = stampHomePosition + Vector3.up * 0.25f;
            var hover = contact + Vector3.up * 0.28f;
            var tilt = stampHomeRotation * Quaternion.Euler(-12f, 0f, 10f);

            yield return MoveStamp(stamp, stamp.position, lifted, stamp.rotation, tilt, 0.13f);
            yield return MoveStamp(stamp, lifted, hover, tilt, stampHomeRotation, 0.22f);
            yield return MoveStamp(stamp, hover, contact, stampHomeRotation, stampHomeRotation, 0.09f);

            if (!automatic)
            {
                if (DeskState.ImprintSelectedStamp() != MailActionResult.Accepted)
                {
                    StopStampAnimation();
                    mode = Mode.Desk;
                    yield break;
                }
                ApplyAuthoredTexture(letter, true);
                RefreshWorld();
                ClearStatus();
            }
            else if (externalDesk != null)
            {
                if (!externalDesk.ImprintAutomatically())
                    throw new InvalidOperationException("H3 automatic imprint cannot be committed twice.");
                ApplyAuthoredTexture(letter, true);
            }
            else ApplyAutomaticTexture(run.CurrentLetterIndex - S1RunState.AuthoredCount, true);
            if (playSound) audioFeedback?.Play(S1AudioCue.StampImpact);
            yield return new WaitForSeconds(0.07f);

            yield return MoveStamp(stamp, contact, hover, stampHomeRotation, stampHomeRotation, 0.10f);
            var returnLift = stampHomePosition + Vector3.up * 0.17f;
            yield return MoveStamp(stamp, hover, returnLift, stampHomeRotation, tilt, 0.16f);
            yield return MoveStamp(stamp, returnLift, stampHomePosition, tilt, stampHomeRotation, 0.12f);

            Physics.SyncTransforms();
            activeStamp = null;
            stampRoutine = null;
            if (!automatic)
            {
                if (externalDesk == null && flowStage == FlowStage.Tutorial && TryStartDeskLetterDelivery(category))
                    yield break;
                mode = Mode.Desk;
                RefreshWorld();
            }
        }

        private IEnumerator MoveStamp(Transform stamp, Vector3 from, Vector3 to,
            Quaternion fromRotation, Quaternion toRotation, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += StampAnimationDelta;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                stamp.position = Vector3.LerpUnclamped(from, to, t);
                stamp.rotation = Quaternion.SlerpUnclamped(fromRotation, toRotation, t);
                yield return null;
            }
            while (Time.timeScale <= 0f) yield return null;
            stamp.position = to;
            stamp.rotation = toRotation;
        }

        private void StopStampAnimation()
        {
            if (stampRoutine != null) StopCoroutine(stampRoutine);
            if (activeStamp != null)
            {
                activeStamp.position = stampHomePosition;
                activeStamp.rotation = stampHomeRotation;
                Physics.SyncTransforms();
            }
            activeStamp = null;
            stampRoutine = null;
        }

        private void Place(MailCategory category, bool basketSoundAlreadyPlayed = false)
        {
            var result = DeskState.PlaceInBasket(category);
            if (result == MailActionResult.Accepted)
            {
                if (!basketSoundAlreadyPlayed) audioFeedback?.Play(S1AudioCue.BasketDrop);
                RefreshWorld();
                if (externalDesk != null)
                {
                    if (externalDesk.IsFinished) CompleteExternalWork();
                }
                else if (flowStage == FlowStage.Tutorial && run.TutorialComplete)
                {
                    TutorialCompleted?.Invoke();
                    BeginTimeCard();
                }
            }
            else if (result == MailActionResult.WrongCategory)
                ShowStatus("The stamp and basket do not agree. Correct the basket.");
            else if (result == MailActionResult.NeedsStamp)
                ShowSortingTutorialStatus("Stamp the letter before placing it.");
            else if (result == MailActionResult.NeedsInspection)
                ShowSortingTutorialStatus("Open the letter before placing it.");
        }

        private void StartTutorial()
        {
            audioFeedback?.SetOfficeActive(true);
            mode = Mode.Desk;
            flowStage = FlowStage.Tutorial;
            videoPanel.SetActive(false);
            RefreshWorld();
            ShowInspectionHint("Left-click the letter to interact. Hold and drag the left mouse button to look around.");
            openingInteractPromptActive = true;
            // Keep the opening instruction visible until the first letter is picked up.
            firstPromptShown = true;
        }

        private void BeginTimeCard()
        {
            if (flowStage != FlowStage.Tutorial || !run.TutorialComplete || mode != Mode.Desk) return;
            flowStage = FlowStage.TimeCard;
            mode = Mode.Video;
            DeskState.ClearStampSelection();
            StopStampAnimation();
            run.CancelLetter();
            ClearHighlight();
            if (statusRoutine != null) StopCoroutine(statusRoutine);
            statusText.text = string.Empty;
            sequenceRoutine = StartCoroutine(ShowTimeCard());
        }

        private IEnumerator ShowTimeCard()
        {
            timeCardText.text = FormatOpeningTimeLabel();
            timeCardText.color = Color.white;
            timeCardText.gameObject.SetActive(true);
            yield return new WaitForSeconds(3f);
            timeCardText.gameObject.SetActive(false);
            // Let the same desk view breathe before the crane arrives; no extra click is required.
            yield return new WaitForSeconds(0.8f);
            sequenceRoutine = StartCoroutine(LandCrane());
        }

        /// <summary>Only accepts the original authored content and this run's inspection memory.</summary>
        public bool BeginManualDesk(PostOfficeMailDeck deck)
        {
            if (deck == null || deck.IsAutomatic || deck.IsFinished ||
                !ReferenceEquals(deck.ReadMemory, ReadMemory) || !deck.MatchesAuthored(letters)) return false;
            if (!PrepareExternalDesk(deck)) return false;
            mode = Mode.Desk;
            return true;
        }

        public bool BeginAutomaticDesk(PostOfficeAutomaticWork work, Action onCompleted = null)
        {
            ClearSeatedDeskProps();
            if (!PrepareAutomaticDesk(work)) return false;
            var plan = preparedAutomaticWork;
            preparedAutomaticWork = null;
            mode = Mode.AutoSort;
            IsRepeatingAutomaticDesk = plan.repeatUntilCancelled;
            externalWorkRoutine = StartCoroutine(PlayExternalAutomaticWork(plan, externalRevision, onCompleted));
            return true;
        }

        /// <summary>Shows an inert batch now; BeginAutomaticDesk starts that same batch later.</summary>
        public bool PrepareAutomaticDesk(PostOfficeAutomaticWork work)
        {
            if (work == null) return false;
            var plan = work.Copy();
            var session = SharedGameSession.Ensure();
            if (plan.mode == PostOfficeAutomaticMode.S10UnstampedTransfer)
            {
                if (session.SceneId != "S10" || session.SegmentId != "AutomaticFifthBasketTransfer" ||
                    !plan.transferEntry.gameObject.activeInHierarchy || !plan.transferLanding.gameObject.activeInHierarchy)
                    return false;
            }
            bool backgroundWork = plan.segment == S10BackgroundWorkSegment;
            if (backgroundWork && (session.SceneId != "S10" || session.SegmentId != "Pullback" ||
                plan.mode != PostOfficeAutomaticMode.SortIntoBaskets || plan.authoredIndices.Length != 1 ||
                plan.repeatUntilCancelled)) return false;
            if (HasPreparedAutomaticDesk && SameAutomaticWork(preparedAutomaticWork, plan)) return true;
            // Reserve the last envelope as visible scenery throughout the ending.
            if (backgroundWork && s10EnvelopePreviews.Count < 2) return false;
            var deck = PostOfficeMailDeck.CreateAutomatic(letters, ReadMemory, plan);
            foreach (int index in plan.authoredIndices)
            {
                if (plan.mode == PostOfficeAutomaticMode.S10UnstampedTransfer) continue;
                var category = letters[index].category;
                if (FindDeskStamp(category) == null ||
                    (plan.mode == PostOfficeAutomaticMode.SortIntoBaskets && FindDeskBasket(category) == null))
                {
                    Debug.LogError("H3 automatic work needs the matching " + category + " stamp/basket.", this);
                    return false;
                }
            }
            // A completed S10 step may replace only the next matching physical preview.
            bool advanceS10Stack = s10EnvelopePreviews.Count != 0 && session.SceneId == "S10" && IsS10StackStep(plan);
            if (advanceS10Stack)
            {
                var next = s10EnvelopePreviews.Peek();
                if (plan.authoredIndices.Length != 1 || plan.repeatUntilCancelled || next.AuthoredIndex != plan.authoredIndices[0] ||
                    (next.Texture != null && plan.mode != PostOfficeAutomaticMode.S10UnstampedTransfer) ||
                    next.Visual == null || externalDesk == null || !externalWorkFinished || !externalDesk.IsFinished ||
                    !ExternalWorkIsCurrent(externalRevision)) return false;
            }
            if (!PrepareExternalDesk(deck, advanceS10Stack)) return false;
            preparedAutomaticWork = plan;
            mode = Mode.End;
            return true;
        }

        private static bool IsS10StackStep(PostOfficeAutomaticWork plan) =>
            plan.mode == PostOfficeAutomaticMode.S10UnstampedTransfer ||
            (plan.mode == PostOfficeAutomaticMode.SortIntoBaskets &&
                (plan.segment == "S10.1/public" || plan.segment == S10BackgroundWorkSegment));

        private static bool SameAutomaticWork(PostOfficeAutomaticWork first, PostOfficeAutomaticWork second)
        {
            if (first.segment != second.segment || first.mode != second.mode ||
                first.transferEntry != second.transferEntry || first.transferLanding != second.transferLanding ||
                first.repeatUntilCancelled != second.repeatUntilCancelled ||
                !Mathf.Approximately(first.seconds, second.seconds) ||
                first.authoredIndices.Length != second.authoredIndices.Length) return false;
            for (int i = 0; i < first.authoredIndices.Length; i++)
                if (first.authoredIndices[i] != second.authoredIndices[i]) return false;
            return true;
        }

        private bool PrepareExternalDesk(PostOfficeMailDeck deck, bool advanceS10Stack = false)
        {
            // The real S01 endpoint is the earliest permitted handoff. Never interrupt its tutorial.
            if (!isActiveAndEnabled || run == null || flowStage != FlowStage.Complete) return false;
            ResetDeskSession(advanceS10Stack);
            if (externalDesk != null) return false;
            StopStampAnimation();
            StopLetterMotion();
            ClearHighlight();
            externalHomePositions = new Vector3[authoredVisuals.Length];
            externalHomeRotations = new Quaternion[authoredVisuals.Length];
            for (int i = 0; i < authoredVisuals.Length; i++)
            {
                externalHomePositions[i] = authoredVisuals[i].position;
                externalHomeRotations[i] = authoredVisuals[i].rotation;
                ApplyAuthoredTexture(authoredVisuals[i], false);
            }
            for (int i = 0; i < deck.TotalCount; i++)
                authoredVisuals[deck.GetAuthoredIndexAt(i)].SetPositionAndRotation(
                    externalHomePositions[i], externalHomeRotations[i]);
            if (advanceS10Stack)
            {
                var reserved = s10EnvelopePreviews.Dequeue();
                var preview = reserved.Visual;
                var liveEnvelope = authoredVisuals[reserved.AuthoredIndex];
                liveEnvelope.SetPositionAndRotation(preview.position, preview.rotation);
                if (reserved.Texture != null) ApplyEnvelopeTexture(liveEnvelope, reserved.Texture);
                RetireEnvelope(ref preview);
            }
            externalDesk = deck;
            externalGeneration = SharedGameSession.Ensure().RunGeneration;
            ++externalRevision;
            externalWorkFinished = false;
            AutomaticLetterCompletedCount = 0;
            AutomaticWorkPausedByView = false;
            AutomaticWorkPausedForPhone = false;
            AutomaticWorkClock = 0f;
            endPanel.SetActive(false);
            timeCardText.gameObject.SetActive(false);
            if (statusRoutine != null) StopCoroutine(statusRoutine);
            statusRoutine = null;
            statusText.text = string.Empty;
            sharedControl?.ConsumeInput();
            RefreshWorld();
            Physics.SyncTransforms();
            return true;
        }

        public bool TryInspectDeskLetter()
        {
            if (!CanUseDesk() || DeskState.IsStamped || DeskState.SelectedStamp.HasValue) return false;
            InspectLetter();
            return mode == Mode.LiftingLetter;
        }
        public bool TryReturnDeskLetter()
        {
            if (!CanPutDownLetter) return false;
            CloseLetterView();
            return mode == Mode.ReturningLetter;
        }
        public bool TrySelectDeskStamp(MailCategory category)
        {
            if (!CanUseDesk()) return false;
            var stamp = FindDeskStamp(category);
            if (stamp == null) return false;
            Stamp(stamp.GetComponent<S1WorldTarget>());
            return true; // Wrong selections also start the same physical feedback.
        }
        public bool TryImprintDeskLetter()
        {
            if (!CanUseDesk() || !DeskState.SelectedStamp.HasValue || activeStamp == null) return false;
            ImprintLetter();
            return mode == Mode.Stamping;
        }
        public bool TryDropDeskLetter(MailCategory category)
        {
            if (!CanUseDesk() || !DeskState.IsStamped) return false;
            if (DeskState.CurrentLetter.category != category) { Place(category); return false; }
            return TryStartDeskLetterDelivery(category);
        }

        private bool TryStartDeskLetterDelivery(MailCategory category)
        {
            var basket = FindDeskBasket(category);
            if (basket == null) return false;
            CaptureLetter(CurrentDeskVisual);
            audioFeedback?.Play(S1AudioCue.LetterPickup);
            mode = Mode.PlacingLetter;
            letterRoutine = StartCoroutine(PlaceLetterIntoBasket(category, basket));
            return true;
        }
        private bool DeskInputAvailable() => sharedControl == null ||
            (sharedControl.Allows(ControlChannels.Interact) && !sharedControl.InputConsumed);
        private bool CanUseDesk() => DeskInputAvailable() && mode == Mode.Desk && DeskState?.CurrentLetter != null &&
            (externalDesk != null ? !externalDesk.IsAutomatic :
                flowStage == FlowStage.Tutorial);

        private Transform FindDeskStamp(MailCategory category)
        {
            foreach (var target in GetComponentsInChildren<S1WorldTarget>(true))
                if (target.kind == S1TargetKind.Stamp && target.category == category) return target.transform;
            return null;
        }
        private Collider FindDeskBasket(MailCategory category)
        {
            foreach (var target in GetComponentsInChildren<S1WorldTarget>(true))
                if (target.kind == S1TargetKind.Basket && target.category == category) return target.GetComponent<Collider>();
            return null;
        }

        private IEnumerator PlayExternalAutomaticWork(PostOfficeAutomaticWork plan, int revision, Action onCompleted)
        {
            bool unstampedTransfer = plan.mode == PostOfficeAutomaticMode.S10UnstampedTransfer;
            bool playSounds = plan.segment != S10BackgroundWorkSegment;
            // Lock the explicit target once; later Inspector edits cannot redirect a flying envelope.
            Vector3 transferEntry = unstampedTransfer ? plan.transferEntry.position : Vector3.zero;
            Vector3 transferLanding = unstampedTransfer ? plan.transferLanding.position : Vector3.zero;
            Quaternion transferRotation = unstampedTransfer ? plan.transferLanding.rotation : Quaternion.identity;
            do
            {
                float started = plan.repeatUntilCancelled ? AutomaticWorkClock : Time.time;
                float slot = plan.seconds / plan.authoredIndices.Length;
                for (int i = 0; i < plan.authoredIndices.Length; i++)
                {
                    if (!ExternalWorkIsCurrent(revision)) yield break;
                    if (AutomaticStepBlocked) yield return WaitForAutomaticWork(true);
                    RefreshWorld();
                    var category = externalDesk.CurrentLetter.category;
                    if (!unstampedTransfer)
                    {
                        var stamp = FindDeskStamp(category);
                        activeStamp = stamp;
                        stampHomePosition = stamp.position;
                        stampHomeRotation = stamp.rotation;
                        yield return AnimateStamp(stamp, category, true, playSounds);
                    }
                    if (!ExternalWorkIsCurrent(revision)) yield break;
                    if (AutomaticStepBlocked) yield return WaitForAutomaticWork(true);
                    if (plan.mode == PostOfficeAutomaticMode.SortIntoBaskets || unstampedTransfer)
                    {
                        CaptureLetter(CurrentDeskVisual);
                        if (playSounds) audioFeedback?.Play(S1AudioCue.LetterPickup);
                        if (unstampedTransfer)
                            yield return FlyLetterIntoBasket(activeLetter, transferEntry, transferLanding, .58f, .16f, false,
                                transferRotation);
                        else
                            yield return FlyLetterIntoBasket(activeLetter, FindDeskBasket(category), playLandingSound: playSounds);
                        if (AutomaticWorkSuspended) yield return WaitForAutomaticWork();
                        if (!ExternalWorkIsCurrent(revision)) yield break;
                        RestoreActiveLetter();
                        if (!(unstampedTransfer ? externalDesk.CompleteUnstampedTransfer() : externalDesk.CompleteAutomatically()))
                            throw new InvalidOperationException("Automatic mail did not meet its explicit completion rule.");
                        ++AutomaticLetterCompletedCount;
                        RefreshWorld();
                    }
                    // Wait for this slot's boundary; animations themselves never get truncated.
                    while (ExternalWorkIsCurrent(revision) &&
                        (plan.repeatUntilCancelled ? AutomaticWorkClock : Time.time) - started < (i + 1) * slot)
                        yield return null;
                }
                if (!ExternalWorkIsCurrent(revision)) yield break;
                if (plan.repeatUntilCancelled)
                {
                    if (AutomaticStepBlocked) yield return WaitForAutomaticWork(true);
                    if (!ExternalWorkIsCurrent(revision)) yield break;
                    externalDesk = PostOfficeMailDeck.CreateAutomatic(letters, ReadMemory, plan);
                    for (int i = 0; i < plan.authoredIndices.Length; i++)
                    {
                        var visual = authoredVisuals[plan.authoredIndices[i]];
                        visual.SetPositionAndRotation(externalHomePositions[i], externalHomeRotations[i]);
                        ApplyAuthoredTexture(visual, false);
                    }
                    RefreshWorld();
                    Physics.SyncTransforms();
                }
            } while (plan.repeatUntilCancelled && ExternalWorkIsCurrent(revision));
            externalWorkRoutine = null;
            CompleteExternalWork(onCompleted);
        }

        /// <summary>Stage each later S10 envelope in order before the entry cover lifts.</summary>
        public bool PrepareS10EnvelopeStack(int[] authoredOrder, Texture firstFifthTexture = null,
            Texture secondFifthTexture = null, int[] reserveOrder = null)
        {
            var session = SharedGameSession.Ensure();
            if (!HasPreparedAutomaticDesk || session.SceneId != "S10" || session.SegmentId != "Preparing" ||
                preparedAutomaticWork.mode != PostOfficeAutomaticMode.SortIntoBaskets ||
                preparedAutomaticWork.segment != "S10.1/public" || preparedAutomaticWork.repeatUntilCancelled ||
                externalDesk.TotalCount != 1 || authoredOrder == null || authoredOrder.Length != 4 ||
                authoredOrder[0] != externalDesk.CurrentAuthoredIndex || authoredVisuals.Length < authoredOrder.Length ||
                Array.Exists(authoredOrder, index => index < 0 || index >= authoredVisuals.Length) ||
                (reserveOrder != null && (reserveOrder.Length != 3 ||
                    Array.Exists(reserveOrder, index => index < 0 || index >= authoredVisuals.Length))) ||
                s10EnvelopePreviews.Count != 0) return false;

            int count = authoredOrder.Length + (reserveOrder?.Length ?? 0);
            var stack = new List<Transform>(count) { CurrentDeskVisual };
            for (int i = 1; i < count; i++)
            {
                int authoredIndex = i < authoredOrder.Length ? authoredOrder[i] : reserveOrder[i - authoredOrder.Length];
                var texture = i == 1 ? firstFifthTexture : i == 3 ? secondFifthTexture : null;
                var visual = CreateS10EnvelopeVisual(authoredIndex, i, "S10 Reserved Envelope " + (i + 1), texture);
                s10EnvelopePreviews.Enqueue((authoredIndex, visual, texture));
                stack.Add(visual);
            }

            // The envelope meshes must rest above the actual supporting desk surface.
            float lowest = float.PositiveInfinity;
            foreach (var envelope in stack)
                foreach (var renderer in envelope.GetComponentsInChildren<Renderer>())
                    if (renderer.enabled) lowest = Mathf.Min(lowest, renderer.bounds.min.y);
            var rayOrigin = externalHomePositions[0] + Vector3.up * .25f;
            float surface = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(rayOrigin, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<S1WorldTarget>() == null &&
                    hit.point.y <= externalHomePositions[0].y)
                    surface = Mathf.Max(surface, hit.point.y);
            if (float.IsNegativeInfinity(surface)) surface = externalHomePositions[externalHomePositions.Length - 1].y;
            float lift = Mathf.Max(0f, surface + .001f - lowest);
            if (!float.IsInfinity(lift))
                foreach (var envelope in stack) envelope.position += Vector3.up * lift;
            Physics.SyncTransforms();
            return true;
        }

        private Transform CreateS10EnvelopeVisual(int authoredIndex, int stackIndex, string objectName, Texture texture = null)
        {
            var source = authoredVisuals[authoredIndex];
            ApplyAuthoredTexture(source, false);
            var visual = Instantiate(source, transform, true);
            visual.name = objectName;
            // The original may be stamped while this envelope still waits in the stack.
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null) continue;
                    materials[i] = new Material(materials[i]);
                    if (texture != null) SetEnvelopeMaterialTexture(materials[i], texture);
                }
                renderer.sharedMaterials = materials;
            }
            foreach (var collider in visual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var target in visual.GetComponentsInChildren<S1WorldTarget>(true)) Destroy(target);
            int slot = Mathf.Min(stackIndex, externalHomePositions.Length - 1);
            var position = externalHomePositions[slot];
            if (stackIndex > slot)
                position += (externalHomePositions[slot] - externalHomePositions[slot - 1]) * (stackIndex - slot);
            visual.SetPositionAndRotation(position, externalHomeRotations[slot]);
            visual.gameObject.SetActive(true);
            return visual;
        }

        private static void RetireEnvelope(ref Transform visual)
        {
            if (visual != null)
            {
                visual.gameObject.SetActive(false);
                foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (material != null) Destroy(material);
                Destroy(visual.gameObject);
            }
            visual = null;
        }

        private void ClearS10EnvelopeStack()
        {
            while (s10EnvelopePreviews.Count != 0)
            {
                var preview = s10EnvelopePreviews.Dequeue().Visual;
                RetireEnvelope(ref preview);
            }
        }

        /// <summary>S10's next envelope is a non-interactive visual, never a fifth work item.</summary>
        public bool BeginAutomaticDeskWorkProp(int authoredIndex, Action onLifted = null)
        {
            var session = SharedGameSession.Ensure();
            if (!isActiveAndEnabled || externalDesk == null || !externalDesk.IsFinished || !externalWorkFinished ||
                mode != Mode.End || automaticWorkProp != null || authoredIndex < 0 || authoredIndex >= authoredVisuals.Length ||
                session.SceneId != "S10" || session.SegmentId != "FifthLetterPickup") return false;
            automaticWorkProp = CreateS10EnvelopeVisual(authoredIndex, 0, "S10 Held Work Envelope");
            automaticWorkProp.name = "S10 Held Work Envelope";
            mode = Mode.AutoSort;
            letterRoutine = StartCoroutine(LiftAutomaticDeskWorkProp(externalRevision, onLifted));
            return true;
        }

        private IEnumerator LiftAutomaticDeskWorkProp(int revision, Action onLifted)
        {
            var prop = automaticWorkProp;
            var start = prop.position;
            var towardPlayer = Vector3.ProjectOnPlane(-deskCamera.transform.forward, Vector3.up).normalized;
            yield return MoveLetter(prop, start, start + Vector3.up * .18f + towardPlayer * .12f,
                prop.rotation, prop.rotation, .3f);
            if (!ExternalWorkIsCurrent(revision) || prop != automaticWorkProp) yield break;
            letterRoutine = null;
            mode = Mode.End;
            onLifted?.Invoke();
        }

        private void ClearAutomaticDeskWorkProp()
        {
            RetireEnvelope(ref automaticWorkProp);
        }

        private bool ExternalWorkIsCurrent(int revision) => externalDesk != null &&
            revision == externalRevision && externalGeneration == SharedGameSession.Ensure().RunGeneration;

        private void CompleteExternalWork(Action onCompleted = null)
        {
            if (externalDesk == null || externalWorkFinished) return;
            externalWorkFinished = true;
            mode = Mode.End;
            sharedControl?.ConsumeInput();
            int revision = externalRevision;
            DeskWorkCompleted?.Invoke();
            if (ExternalWorkIsCurrent(revision)) onCompleted?.Invoke();
        }

        public void CancelDeskSession() => ResetDeskSession(false);

        private void ResetDeskSession(bool preserveS10Stack)
        {
            ClearSeatedDeskProps();
            StopDeskLook();
            if (!preserveS10Stack) ClearS10EnvelopeStack();
            ResetAutomaticFrame();
            IsRepeatingAutomaticDesk = false;
            AutomaticWorkPausedByView = false;
            AutomaticWorkPausedForPhone = false;
            AutomaticWorkClock = 0f;
            if (externalDesk == null) { ClearAutomaticDeskWorkProp(); return; }
            // A prepared batch has not started work, so retiring it is not a work cancellation.
            bool notifyCancellation = !externalWorkFinished && preparedAutomaticWork == null;
            preparedAutomaticWork = null;
            ++externalRevision;
            if (externalWorkRoutine != null) StopCoroutine(externalWorkRoutine);
            externalWorkRoutine = null;
            StopStampAnimation();
            StopLetterMotion();
            ClearAutomaticDeskWorkProp();
            externalDesk.ClearStampSelection();
            externalDesk = null;
            inspectDragging = false;
            for (int i = 0; i < authoredVisuals.Length; i++)
            {
                authoredVisuals[i].SetPositionAndRotation(externalHomePositions[i], externalHomeRotations[i]);
                ApplyAuthoredTexture(authoredVisuals[i], false);
            }
            if (statusRoutine != null) StopCoroutine(statusRoutine);
            statusRoutine = null;
            statusText.text = string.Empty;
            mode = Mode.End;
            RefreshWorld();
            endPanel.SetActive(!continuousChapterExit);
            Physics.SyncTransforms();
            sharedControl?.ConsumeInput();
            if (notifyCancellation) DeskWorkCancelled?.Invoke();
        }

        private IEnumerator LandCrane()
        {
            flowStage = FlowStage.CraneLanding;
            mode = Mode.Video;
            // Ease from the player's actual view; reveal the crane only after the camera arrives.
            var cameraTransform = deskCamera.transform;
            var cameraStartPosition = cameraTransform.position;
            var cameraStartRotation = cameraTransform.rotation;
            float cameraReturnSeconds = Mathf.Max(0.1f, craneCameraReturnSeconds);
            for (float cameraElapsed = 0f; cameraElapsed < cameraReturnSeconds;)
            {
                if (Time.timeScale <= 0f) { yield return null; continue; }
                float blend = Mathf.SmoothStep(0f, 1f, cameraElapsed / cameraReturnSeconds);
                cameraTransform.SetPositionAndRotation(
                    Vector3.Lerp(cameraStartPosition, deskStartPosition, blend),
                    Quaternion.Slerp(cameraStartRotation, deskStartRotation, blend));
                cameraElapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            // Align the look baseline at the end so resumed input cannot restore the old turn.
            SetDeskViewPose(deskStartPosition, deskStartRotation);
            // All five manual letters have left the desk. Land on their original pile spot;
            // the automatic envelopes are still hidden until V01 prepares the return.
            var landing = authoredVisuals[0].position + Vector3.up * 0.05f;
            // Establish the cinematic frame during the fall, before V01's baked-in bars take over.
            SetAutomaticWorkFrame(true);
            if (craneOnTable != null)
            {
                var crane = craneOnTable.transform;
                crane.position = landing + Vector3.up * 0.65f;
                crane.rotation = craneHomeRotation;
                craneOnTable.SetActive(true);
                float elapsed = 0f;
                bool landingSoundTriggered = false;
                float landingSoundSeconds = 0f, landingSoundElapsed = 0f;
                while (elapsed < 1f)
                {
                    if (Time.timeScale <= 0f) { yield return null; continue; }
                    if (landingSoundTriggered) landingSoundElapsed += Time.unscaledDeltaTime;
                    elapsed += Time.deltaTime;
                    crane.position = Vector3.Lerp(landing + Vector3.up * 0.65f, landing,
                        Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed)));
                    if (!landingSoundTriggered && elapsed >= 1f - Mathf.Clamp(craneLandingSoundLeadSeconds, 0f, 0.25f))
                    {
                        landingSoundTriggered = true;
                        landingSoundSeconds = audioFeedback == null ? 0f : audioFeedback.Play(S1AudioCue.LetterDrop);
                    }
                    yield return null;
                }
                crane.position = landing;
                // The cue starts just before contact. Wait only its remaining real time
                // so V01 never truncates it, including when gameplay time is accelerated.
                while (landingSoundElapsed < landingSoundSeconds)
                {
                    if (Time.timeScale > 0f) landingSoundElapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            else yield return new WaitForSeconds(1f);
            flowStage = FlowStage.VideoOne;
            sequenceRoutine = StartCoroutine(PlayVideoSlot("V01", 10f, CraneLines, 0f,
                StartAutoSort, PrepareAutoSortDesk));
        }

        private void PrepareAutoSortDesk()
        {
            if (run.IsAutomaticPhase) return;
            // Rearrange the desk while V01 still fully covers it, before any fade reveals it.
            if (craneOnTable != null)
            {
                craneOnTable.transform.position = craneHomePosition;
                craneOnTable.transform.rotation = craneHomeRotation;
                craneOnTable.SetActive(true);
            }
            if (coffeeCup != null) coffeeCup.SetActive(true);
            run.StartAutomaticPhase();
            RefreshWorld();
            // Continue V01's letterbox before its fade reveals the automatic desk.
            automaticFrame.transform.SetAsLastSibling();
            automaticFrameAmount = automaticFrameTarget = 1f;
            RefreshAutomaticFrame();
        }

        private void StartAutoSort()
        {
            audioFeedback?.SetVideoPaused(false);
            flowStage = FlowStage.Auto;
            mode = Mode.AutoSort;
            automaticFrame.transform.SetAsFirstSibling();
            automaticFrameTarget = 1f;
            sequenceRoutine = StartCoroutine(AutomaticSorting());
        }

        /// <summary>Formal S01 clip with the original numbered slot as a missing/failed media fallback.</summary>
        private IEnumerator PlayVideoSlot(string id, float duration, string[] subtitles, float openingSeconds,
            Action onFinished, Action onBeforeReveal = null)
        {
            var clip = id == "V00" ? video00Clip : video01Clip;
            S1VideoPlayback.Playback movie = null;
            var definition = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
            definition.sequenceId = id;
            definition.titleText = id + "  /  VIDEO PLACEHOLDER";
            // The original presenter keeps controls held while the decoder owns the clock.
            definition.duration = clip == null ? duration : float.MaxValue;
            definition.fadeOutSeconds = id == "V00" ? 0f : 1.5f;
            definition.literalSubtitles = subtitles;
            definition.openingSeconds = openingSeconds;
            definition.openingText = "TEAM LOGO\n\nThe Undelivered";
            var skipOwner = new object();
            bool skipAccepted = false;
            try
            {
                int generation = SharedGameSession.Ensure().RunGeneration;
                if (id == "V01") audioFeedback?.SetVideoPaused(true);
                var playback = sharedSequence.Play(definition, onBeforeReveal);
                if (clip != null)
                    movie = videoPlayback.Begin(clip, sharedSequence, playback, audioFeedback?.router,
                        id == "V00" ? S1VideoPlayback.Framing.FullScreen : S1VideoPlayback.Framing.Fit);
                developmentVideoOwner = skipOwner;
                developmentVideoId = id;
                developmentVideoSkip = () =>
                {
                    if (skipAccepted || developmentVideoOwner != skipOwner || playback.IsDone ||
                        generation != SharedGameSession.Ensure().RunGeneration) return false;
                    skipAccepted = true;
                    if (movie != null && !movie.IsDone) videoPlayback.TrySkip(movie);
                    definition.duration = Mathf.Min(definition.duration,
                        sharedSequence.Elapsed + definition.fadeOutSeconds);
                    sharedSequence.AdvanceClock(0f);
                    return true;
                };
                VideoStarted?.Invoke(id);
                if (movie != null)
                {
                    bool moviePaused = false;
                    while (!movie.IsDone && !playback.IsDone)
                    {
                        if (id == "V01" && movie.Player != null)
                        {
                            if (Time.timeScale <= 0f)
                            {
                                movie.LastProgressAt = Time.realtimeSinceStartup;
                                moviePaused = true;
                                if (movie.Player.isPlaying) movie.Player.Pause();
                                foreach (var source in movie.AudioSources ?? Array.Empty<AudioSource>())
                                    if (source != null) source.mute = true;
                            }
                            else if (moviePaused && movie.Player.isPrepared)
                            {
                                moviePaused = false;
                                movie.Player.Play();
                                foreach (var source in movie.AudioSources ?? Array.Empty<AudioSource>())
                                    if (source != null) source.mute = false;
                            }
                        }
                        yield return null;
                    }
                    if (playback.WasCancelled || generation != SharedGameSession.Ensure().RunGeneration) yield break;
                    // Natural end or the explicit development request starts the original reveal.
                    // A failed decoder restores the existing placeholder for its original duration.
                    definition.duration = sharedSequence.Elapsed +
                        (movie.Succeeded || skipAccepted ? definition.fadeOutSeconds : duration);
                    sharedSequence.AdvanceClock(0f);
                }
                while (!playback.IsDone) yield return null;
                if (playback.WasCancelled || generation != SharedGameSession.Ensure().RunGeneration) yield break;
                VideoCompleted?.Invoke(id);
                if (generation != SharedGameSession.Ensure().RunGeneration) yield break;
                sequenceRoutine = null;
                onFinished();
            }
            finally
            {
                if (developmentVideoOwner == skipOwner)
                { developmentVideoOwner = null; developmentVideoSkip = null; developmentVideoId = null; }
                if (videoPlayback != null) videoPlayback.Release(movie);
                Destroy(definition);
            }
        }

        private IEnumerator AutomaticSorting()
        {
            for (int i = 0; i < S1RunState.AutomaticCount; i++)
            {
                autoTimeIndex = i + 1;
                CurrentTimeMinutes = GetAutomaticTimeMinutes(i);
                RefreshWorld();
                timeCardText.text = TimeLabel();
                timeCardText.color = Color.white;
                timeCardText.gameObject.SetActive(true);
                DeskTimeChanged?.Invoke(CurrentTimeMinutes);
                yield return new WaitForSeconds(1.7f);
                var category = DeskState.CurrentLetter.category;
                Transform stamp = null;
                Collider basket = null;
                foreach (var target in GetComponentsInChildren<S1WorldTarget>())
                {
                    if (target.category != category) continue;
                    if (target.kind == S1TargetKind.Stamp)
                        stamp = target.transform;
                    else if (target.kind == S1TargetKind.Basket)
                        basket = target.GetComponent<Collider>();
                }
                if (stamp == null || basket == null)
                {
                    Debug.LogError("S1 automatic sort needs the " + category + " stamp and basket.", this);
                    yield break;
                }
                var hands = AutomaticLetterOverride?.Invoke(this, i, S1RunState.AutomaticCount,
                    letterVisuals[run.CurrentLetterIndex]);
                if (hands != null)
                {
                    yield return hands;
                    ApplyAutomaticTexture(run.CurrentLetterIndex - S1RunState.AuthoredCount, true);
                }
                else
                {
                    activeStamp = stamp;
                    stampHomePosition = stamp.position;
                    stampHomeRotation = stamp.rotation;
                    yield return AnimateStamp(stamp, category, true);
                    CaptureLetter(letterVisuals[run.CurrentLetterIndex]);
                    audioFeedback?.Play(S1AudioCue.LetterPickup);
                    yield return FlyLetterIntoBasket(activeLetter, basket);
                }
                if (!run.CompleteAutomatically())
                {
                    RestoreActiveLetter();
                    Debug.LogError("Automatic S1 letter could not be completed.", this);
                    ResetAutomaticFrame();
                    yield break;
                }
                RestoreActiveLetter();
                RefreshWorld();
                if (i < S1RunState.AutomaticCount - 1)
                    yield return new WaitForSeconds(1.65f);
            }
            float fadeElapsed = 0f;
            while (fadeElapsed < 2f)
            {
                fadeElapsed += Time.deltaTime;
                timeCardText.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(fadeElapsed / 2f));
                if (!continuousChapterExit && fadeElapsed >= 2f - AutomaticFrameTransitionSeconds)
                {
                    automaticFrameTarget = 0f;
                    automaticFrameAmount = Mathf.Clamp01((2f - fadeElapsed) / AutomaticFrameTransitionSeconds);
                    RefreshAutomaticFrame();
                }
                yield return null;
            }
            timeCardText.gameObject.SetActive(false);
            sequenceRoutine = null;
            FinishOpening();
        }

        private IEnumerator FlyLetterIntoBasket(Transform letter, Collider basket,
            float flightDuration = 0.58f, float dropDuration = 0.16f, bool playLandingSound = true)
        {
            var landing = basket.bounds.center;
            var opening = landing + Vector3.up * (basket.bounds.extents.y + 0.04f);
            return FlyLetterIntoBasket(letter, opening, landing, flightDuration, dropDuration, playLandingSound);
        }

        private IEnumerator FlyLetterIntoBasket(Transform letter, Vector3 opening, Vector3 landing,
            float flightDuration, float dropDuration, bool playLandingSound, Quaternion? landingRotation = null)
        {
            var start = letter.position;
            var rotation = letter.rotation;
            float elapsed = 0f;
            while (elapsed < flightDuration)
            {
                elapsed += DeskAnimationDelta;
                float t = Mathf.Clamp01(elapsed / flightDuration);
                float eased = Mathf.SmoothStep(0f, 1f, t);
                letter.position = Vector3.LerpUnclamped(start, opening, eased) +
                    Vector3.up * (Mathf.Sin(Mathf.PI * t) * 0.18f);
                letter.rotation = landingRotation.HasValue ?
                    Quaternion.Slerp(rotation, landingRotation.Value, eased) : rotation;
                yield return null;
            }
            if (AutomaticWorkSuspended) yield return WaitForAutomaticWork();
            letter.position = opening;
            if (landingRotation.HasValue) letter.rotation = landingRotation.Value;
            elapsed = 0f;
            while (elapsed < dropDuration)
            {
                elapsed += DeskAnimationDelta;
                float t = Mathf.Clamp01(elapsed / dropDuration);
                letter.position = Vector3.LerpUnclamped(opening, landing, t * t);
                yield return null;
            }
            if (AutomaticWorkSuspended) yield return WaitForAutomaticWork();
            letter.position = landing;
            if (playLandingSound) audioFeedback?.Play(S1AudioCue.BasketDrop);
        }

        private void FinishOpening()
        {
            if (flowStage == FlowStage.Complete) return;
            if (!continuousChapterExit) ResetAutomaticFrame();
            audioFeedback?.SetOfficeActive(false);
            flowStage = FlowStage.Complete;
            mode = Mode.End;
            endPanel.SetActive(!continuousChapterExit);
            endText.text = "SCENE 1 COMPLETE\n\nThe Undelivered\nThe desk falls quiet.\nPaper crane stays on the desk.";
            RefreshWorld();
            OpeningCompleted?.Invoke();
        }

        private void RefreshWorld()
        {
            if (externalDesk != null)
            {
                for (int i = 0; i < authoredVisuals.Length; i++)
                {
                    bool visible = false;
                    for (int j = externalDesk.CompletedCount; j < externalDesk.TotalCount; j++)
                        visible |= externalDesk.GetAuthoredIndexAt(j) == i;
                    authoredVisuals[i].gameObject.SetActive(visible);
                }
                for (int i = S1RunState.AuthoredCount; i < letterVisuals.Length; i++)
                    letterVisuals[i].gameObject.SetActive(false);
                return;
            }
            int authoredCount = S1RunState.AuthoredCount;
            for (int i = 0; i < letterVisuals.Length; i++)
            {
                var visual = letterVisuals[i];
                bool visible = run.IsAutomaticPhase
                    ? i >= run.CurrentLetterIndex && i >= authoredCount
                    : i < authoredCount && i >= run.CompletedCount;
                visual.gameObject.SetActive(visible);
                if (i == run.CurrentLetterIndex && visible)
                {
                    var renderer = visual.GetComponentInChildren<Renderer>();
                    if (renderer != null && i < authoredCount)
                        renderer.material.color = Color.white;
                }
            }
        }

        private string TimeLabel()
        {
            var minutes = GetAutomaticTimeMinutes(Mathf.Clamp(autoTimeIndex - 1, 0, AutomaticTimesMinutes.Length - 1));
            return FormatTimeLabel(minutes);
        }

        public static string FormatOpeningTimeLabel() => FormatTimeLabel(OpeningTimeMinutes).Replace(" AM", " a.m.");

        public static string FormatTimeLabel(int minutes)
        {
            int hour = (minutes / 60) % 24;
            int displayHour = hour % 12;
            if (displayHour == 0) displayHour = 12;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}:{1:00} {2}",
                displayHour, minutes % 60, hour < 12 ? "AM" : "PM");
        }

        private void UpdateFirstLetterHint()
        {
            idleElapsed += Time.deltaTime;
            if (!firstHighlightShown && idleElapsed >= 15f)
            {
                highlightedTarget = letterVisuals[run.CurrentLetterIndex];
                if (DeskState.IsHoldingLetter && !DeskState.SelectedStamp.HasValue && !DeskState.IsStamped)
                {
                    foreach (var target in GetComponentsInChildren<S1WorldTarget>())
                        if (target.kind == S1TargetKind.Stamp && target.category == DeskState.CurrentLetter.category)
                        {
                            highlightedTarget = target.transform;
                            break;
                        }
                }
                highlightedScale = highlightedTarget.localScale;
                highlightedTarget.localScale = highlightedScale * 1.06f;
                firstHighlightShown = true;
            }
            if (!firstPromptShown && idleElapsed >= 30f && !openingInteractPromptActive && !DeskState.IsStamped)
            {
                ShowSortingTutorialStatus(DeskState.IsHoldingLetter ? "Please stamp the letter." : "Open the current letter first.");
                firstPromptShown = true;
            }
        }

        private void ClearHighlight()
        {
            if (highlightedTarget != null) highlightedTarget.localScale = highlightedScale;
            highlightedTarget = null;
        }

        private void ShowStatus(string message)
        {
            statusText.text = message;
            if (statusRoutine != null) StopCoroutine(statusRoutine);
            statusRoutine = StartCoroutine(ClearStatusAfterDelay(5f));
        }

        private void ShowSortingTutorialStatus(string message)
        {
            if (ShowSortingTutorialPrompts) ShowStatus(message);
        }

        private void ShowInspectionHint(string message)
        {
            if (!ShowSortingTutorialPrompts)
            {
                // Suppressed H3 hints must not erase the current wrong-stamp feedback.
                if (externalDesk == null) ClearStatus();
                return;
            }
            if (statusRoutine != null) StopCoroutine(statusRoutine);
            statusRoutine = null;
            statusText.text = message;
        }

        private void ClearStatus()
        {
            if (statusRoutine != null) StopCoroutine(statusRoutine);
            statusRoutine = null;
            statusText.text = string.Empty;
        }

        private IEnumerator ClearStatusAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            statusText.text = string.Empty;
            statusRoutine = null;
        }

        private void BuildAutomaticFrame(Transform parent)
        {
            automaticFrame = new GameObject("Automatic Work Frame", typeof(RectTransform));
            var rect = (RectTransform)automaticFrame.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();
            automaticFrameTop = AutomaticFrameBar(rect, "Top", true);
            automaticFrameBottom = AutomaticFrameBar(rect, "Bottom", false);
            ResetAutomaticFrame();
        }

        private static RectTransform AutomaticFrameBar(Transform parent, string name, bool top)
        {
            var bar = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = (RectTransform)bar.transform;
            rect.SetParent(parent, false);
            float edge = top ? 1f : 0f;
            rect.anchorMin = new Vector2(0f, edge); rect.anchorMax = new Vector2(1f, edge);
            rect.pivot = new Vector2(.5f, edge);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = Vector2.zero;
            var image = bar.GetComponent<UnityEngine.UI.Image>();
            image.color = Color.black; image.raycastTarget = false;
            return rect;
        }

        /// <summary>Shared visual only; the caller retains its own phase and input ownership.</summary>
        public void SetAutomaticWorkFrame(bool visible, bool immediate = false)
        {
            if (!immediate) automaticFrameTarget = visible ? 1f : 0f;
            else if (!visible) ResetAutomaticFrame();
            else
            {
                automaticFrameAmount = automaticFrameTarget = 1f;
                RefreshAutomaticFrame();
            }
        }

        private void UpdateAutomaticFrame()
        {
            if (automaticFrame == null) return;
            automaticFrameAmount = Mathf.MoveTowards(automaticFrameAmount, automaticFrameTarget,
                Mathf.Max(0f, Time.deltaTime) / AutomaticFrameTransitionSeconds);
            RefreshAutomaticFrame();
        }

        private void RefreshAutomaticFrame()
        {
            if (automaticFrame == null) return;
            bool visible = automaticFrameAmount > 0f || automaticFrameTarget > 0f;
            automaticFrame.SetActive(visible);
            float height = ((RectTransform)canvas.transform).rect.height * AutomaticFrameScreenFraction *
                Mathf.SmoothStep(0f, 1f, automaticFrameAmount);
            automaticFrameTop.sizeDelta = automaticFrameBottom.sizeDelta = new Vector2(0f, height);
        }

        private void ResetAutomaticFrame()
        {
            automaticFrameAmount = automaticFrameTarget = 0f;
            if (automaticFrame == null) return;
            automaticFrame.transform.SetAsFirstSibling();
            automaticFrameTop.sizeDelta = automaticFrameBottom.sizeDelta = Vector2.zero;
            automaticFrame.SetActive(false);
        }

        private void BuildInterface()
        {
            var canvasObject = new GameObject("S1 Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject;
            var canvasComponent = canvasObject.GetComponent<Canvas>();
            canvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasComponent.sortingOrder = 50;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.GetComponent<GraphicRaycaster>().blockingObjects = GraphicRaycaster.BlockingObjects.None;
            BuildAutomaticFrame(canvasObject.transform);

            if (EventSystem.current == null)
            {
                var eventObject = new GameObject("S1 EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventObject.transform.SetParent(transform, false);
                eventObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            statusText = Text(canvasObject.transform, "Temporary Status", new Vector2(0f, -280f),
                new Vector2(1060f, 58f), 23, TextAlignmentOptions.Center);
            statusText.color = new Color(1f, 0.83f, 0.55f);
            timeCardText = Text(canvasObject.transform, "Time Card", new Vector2(0f, -260f),
                new Vector2(600f, 80f), 44, TextAlignmentOptions.Center);
            var clockFont = timeCardFont != null ? timeCardFont : videoFont;
            if (clockFont != null)
            {
                timeCardText.font = clockFont;
                timeCardText.fontSharedMaterial = clockFont.material;
            }

            videoPanel = Panel(canvasObject.transform, "Video Placeholder", new Vector2(0.5f, 0.5f),
                new Vector2(1600f, 900f), Vector2.zero, new Color(0.02f, 0.03f, 0.05f, 1f));
            var videoRect = (RectTransform)videoPanel.transform;
            videoRect.anchorMin = Vector2.zero;
            videoRect.anchorMax = Vector2.one;
            videoRect.offsetMin = Vector2.zero;
            videoRect.offsetMax = Vector2.zero;
            videoTitle = Text(videoPanel.transform, "Video ID", new Vector2(0f, 210f),
                new Vector2(1000f, 80f), 45, TextAlignmentOptions.Center);
            videoSubtitle = Text(videoPanel.transform, "Subtitle", new Vector2(0f, -20f),
                new Vector2(1050f, 250f), 37, TextAlignmentOptions.Center);
            if (videoFont != null) videoSubtitle.font = videoFont;
            var progressObject = Panel(videoPanel.transform, "Video Progress", new Vector2(0.5f, 0.5f),
                new Vector2(700f, 8f), new Vector2(0f, -275f), Color.white);
            videoProgress = progressObject.GetComponent<Image>();
            videoProgress.type = Image.Type.Filled;
            videoProgress.fillMethod = Image.FillMethod.Horizontal;
            videoProgress.fillAmount = 0f;
            sharedSequence = GetComponent<SharedSequencePresenter>();
            if (sharedSequence == null) sharedSequence = gameObject.AddComponent<SharedSequencePresenter>();
            sharedSequence.controlGate = sharedControl;
            sharedSequence.viewCamera = deskCamera;
            sharedSequence.Bind(videoPanel, videoTitle, videoSubtitle, videoProgress);
            videoPlayback = GetComponent<S1VideoPlayback>();
            if (videoPlayback == null) videoPlayback = gameObject.AddComponent<S1VideoPlayback>();

            endPanel = Panel(canvasObject.transform, "End Panel", new Vector2(0.5f, 0.5f),
                new Vector2(520f, 260f), new Vector2(310f, 110f), new Color(0.10f, 0.15f, 0.17f, 0.96f));
            endText = Text(endPanel.transform, "End Text", new Vector2(0f, 28f), new Vector2(470f, 175f), 25, TextAlignmentOptions.Center);
            Button(endPanel.transform, "Restart S1", new Vector2(0f, -98f), new Vector2(220f, 52f), NewGame);
            if (chapterTextFont != null)
            {
                foreach (var text in canvasObject.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text == timeCardText) continue;
                    text.font = chapterTextFont;
                    text.fontSharedMaterial = chapterTextFont.material;
                    text.fontSize = ChapterUISize(text.fontSize);
                    text.color = ChapterUIForeground(text.color);
                }
                ApplyChapterPromptStyle(statusText);
            }
        }

        private static GameObject Panel(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 position, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var image = obj.GetComponent<UnityEngine.UI.Image>();
            image.color = color;
            image.raycastTarget = false;
            return obj;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var text = obj.GetComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject Button(Transform parent, string label, Vector2 position, Vector2 size, Action callback)
        {
            var obj = new GameObject(label + " Button", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var image = obj.GetComponent<UnityEngine.UI.Image>();
            image.color = new Color(0.50f, 0.25f, 0.18f, 1f);
            var button = obj.GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => callback());
            var text = Text(obj.transform, label + " Label", Vector2.zero, size - new Vector2(12f, 8f), 20, TextAlignmentOptions.Center);
            text.text = label;
            return obj;
        }
    }
}
