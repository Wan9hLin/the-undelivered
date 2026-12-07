using System;
using ImPossible.PostOffice.Common;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;

namespace ImPossible.PostOffice.H5
{
    public enum PostOfficeS10Phase
    {
        Dormant, Preparing, EntryFade, ReadyForAutomaticWork, AutomaticOrdinarySorting,
        AutomaticFifthBasketTransfer, FifthLetterPickup, CoworkerIntro, AwaitMouseTurn,
        AlignToCoworker, BodhiReply, Hesitation, FinalLine, Pullback, FadeOut, Completed, Cancelled
    }

    /// <summary>S10 phase owner, including the final pullback and black completion boundary.</summary>
    [DefaultExecutionOrder(-180)]
    [DisallowMultipleComponent]
    public sealed class PostOfficeS10Controller : MonoBehaviour
    {
        public readonly struct PhaseTicket
        {
            internal readonly PostOfficeS10Controller Owner;
            internal readonly int Serial;
            public readonly int Generation;
            public readonly PostOfficeS10Phase Phase;
            internal PhaseTicket(PostOfficeS10Controller owner, int serial, int generation, PostOfficeS10Phase phase)
            { Owner = owner; Serial = serial; Generation = generation; Phase = phase; }
        }

        public PostOfficeS10Config config = new PostOfficeS10Config();
        public PostOfficeChapterOneController chapter;
        public S1OpeningController opening;
        public PostOfficePlayerModeAdapter playerModes;
        public PlayerControlGate controlGate;
        public PostOfficeS02Controller environment;
        public PostOfficeS10Scene scenePresentation;
        public PostOfficeS10Coworker coworkerPresentation;
        public PostOfficeS10Response responsePresentation;
        public PostOfficeS10Ending endingPresentation;
        [SerializeField] private PostOfficeS10Phase phase;
        [SerializeField] private int generation = -1;
        [SerializeField] private string entrySource = "";
        [SerializeField] private PostOfficeS10EndingVariant endingVariant;
        private SharedGameSession session;
        private PlayerControlGate.Lease inputLease;
        private GameObject entryCanvas;
        private CanvasGroup fade;
        private TMP_Text timeCaption;
        private float entryElapsed, worthHoldElapsed;
        private int serial;
        private bool active;
        private Vector3 originalViewPosition;
        private Quaternion originalViewRotation;
        private bool viewCaptured, entryDeskCut;
        private PostOfficeMailDeck ownedDesk;
        private int[] authoredOrder = Array.Empty<int>();
        private int[] reserveOrder = Array.Empty<int>();
        private float publicLetterSeconds;
        private string[] letterOrder = Array.Empty<string>();
        [SerializeField] private int ordinaryCompletedCount;
        [SerializeField] private bool fifthBasketTransferCompleted;
        [SerializeField] private int fifthBasketArrivals;

        public bool StartupPrepared { get; private set; }
        public PostOfficeS10Phase Phase => phase;
        public int Generation => generation;
        public string EntrySource => entrySource;
        public PostOfficeS10EndingVariant EndingVariant => endingVariant;
        public float EntryElapsed => entryElapsed;
        public float CoverAlpha => fade != null ? fade.alpha : 0f;
        public TMP_Text TimeCaption => timeCaption;
        public string[] LetterOrder => (string[])letterOrder.Clone();
        public int OrdinaryCompletedCount => ordinaryCompletedCount;
        public bool FifthBasketTransferCompleted => fifthBasketTransferCompleted;
        public int FifthBasketArrivalCount => fifthBasketArrivals;
        public int CompletedLetterCount => OrdinaryCompletedCount + fifthBasketArrivals;
        public bool IsActive => active && session != null && generation == session.RunGeneration;
        public bool IsPresentationPaused => Time.timeScale <= 0f ||
            controlGate != null && controlGate.HasBlockingOwnerExcept(inputLease, ControlChannels.All);
        public PhaseTicket CurrentTicket => new PhaseTicket(this, serial, generation, phase);
        public event Action<PhaseTicket> PhaseEntered;
        public event Action<int> FifthBasketLetterArrived;
        public event Action<int> Cancelled;
        public event Action<int> Completed;

        /// <summary>Called by the chapter's early Awake, before the opening can emit RunStarted.</summary>
        public bool TryPrepareStartup(bool editorPreview)
        {
            bool arrival = PostOfficeS10Entry.HasPendingEntry;
            if ((!arrival && !editorPreview) || StartupPrepared || !enabled || !gameObject.activeInHierarchy) return false;
            if (chapter == null) chapter = GetComponent<PostOfficeChapterOneController>();
            if (opening == null && chapter != null) opening = chapter.opening;
            if (playerModes == null && chapter != null) playerModes = chapter.playerModes;
            if (controlGate == null && chapter != null) controlGate = chapter.controlGate;
            if (opening == null || !opening.enabled || !opening.gameObject.activeInHierarchy || controlGate == null ||
                playerModes == null || config == null || !config.IsValid) return false;
            session = SharedGameSession.Ensure();
            generation = session.RunGeneration;
            var selectedEnding = config.editorPreviewEnding;
            if (!arrival && !PostOfficeS10Entry.IsSupported(selectedEnding)) return false;
            if (!opening.RequestExternalDeskStart()) return false;
            if (arrival && !PostOfficeS10Entry.Consume(generation, out selectedEnding)) return false;
            if (!arrival) PostOfficeS10Entry.RegisterPreview(generation);
            endingVariant = selectedEnding;
            entrySource = arrival ? "RuntimeArrival" : "EditorPreview";
            StartupPrepared = true;
            return true;
        }

        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += Cancel;
        }

        private void Start()
        {
            if (!StartupPrepared) return;
            if (opening == null || !opening.ExternalDeskStartPrepared || generation != session.RunGeneration)
            {
                Debug.LogError("S10 could not prepare its opening before scene startup.", this);
                Cancel();
                return;
            }
            BeginEntry();
        }

        private void BeginEntry()
        {
            active = true;
            try
            {
                authoredOrder = config.CreateAuthoredOrder(opening.letters);
                reserveOrder = new[] { authoredOrder[0], authoredOrder[2], authoredOrder[0] };
                letterOrder = Array.ConvertAll(authoredOrder, index => opening.letters[index].id);
                publicLetterSeconds = config.ordinarySortingSeconds / config.ordinaryLetterIds.Length;
            }
            catch (ArgumentException error)
            {
                Debug.LogError("S10 automatic mail configuration is invalid: " + error.Message, this);
                Cancel();
                return;
            }
            ordinaryCompletedCount = 0;
            fifthBasketTransferCompleted = false;
            fifthBasketArrivals = 0;
            worthHoldElapsed = 0f;
            if (scenePresentation == null) scenePresentation = GetComponent<PostOfficeS10Scene>();
            originalViewPosition = opening.deskCamera.transform.position;
            originalViewRotation = opening.deskCamera.transform.rotation;
            viewCaptured = true;
            inputLease = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Free);
            playerModes.Sit(null, false);
            opening.SetDeskViewPose(originalViewPosition, opening.OpeningDeskRotation);
            opening.SetDeskLookOwnership(false);
            opening.SetAutomaticWorkFrame(false, true);
            environment?.RestoreDaytimeLighting();
            opening.audioFeedback?.SetOfficeActive(true);
            Enter(PostOfficeS10Phase.Preparing);
            if (!IsActive) return;
            BuildEntryInterface();
            if (!opening.PrepareAutomaticDesk(BuildPublicWork(0)))
            {
                Debug.LogError("S10 could not prepare the first envelope.", this);
                Cancel();
                return;
            }
            ownedDesk = opening.ExternalDeskState;
            var firstFifthTexture = scenePresentation?.GetFifthBasketDeliveryTexture(1);
            var secondFifthTexture = scenePresentation?.GetFifthBasketDeliveryTexture(2);
            if (!opening.PrepareS10EnvelopeStack(authoredOrder, firstFifthTexture, secondFifthTexture, reserveOrder))
            {
                Debug.LogError("S10 could not prepare its lower envelopes.", this);
                Cancel();
                return;
            }
            if (scenePresentation == null || scenePresentation.basketIntroCamera == null)
            {
                Debug.LogError("Configure S10's independent basket introduction camera anchor.", this);
                Cancel(); return;
            }
            var basketCamera = scenePresentation.basketIntroCamera;
            opening.SetDeskViewPose(basketCamera.position, basketCamera.rotation);
            opening.SetAutomaticWorkFrame(true, true);
            entryElapsed = 0f;
            entryDeskCut = false;
            Enter(PostOfficeS10Phase.EntryFade);
        }

        private void BuildEntryInterface()
        {
            var template = opening.TimeCardTemplate;
            var sourceCanvas = template.GetComponentInParent<Canvas>();
            entryCanvas = new GameObject("S10 Entry Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler));
            entryCanvas.transform.SetParent(transform, false);
            var canvas = entryCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sourceCanvas.sortingOrder + 1;
            var sourceScaler = sourceCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            var scaler = entryCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = sourceScaler.uiScaleMode;
            scaler.referenceResolution = sourceScaler.referenceResolution;
            scaler.screenMatchMode = sourceScaler.screenMatchMode;
            scaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;

            var cover = new GameObject("Entry Cover", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
            cover.transform.SetParent(entryCanvas.transform, false);
            var rect = cover.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = cover.GetComponent<UnityEngine.UI.Image>();
            image.color = Color.black; image.raycastTarget = false;
            fade = cover.GetComponent<CanvasGroup>();
            fade.alpha = 1f; fade.interactable = fade.blocksRaycasts = false;
            timeCaption = Instantiate(template, entryCanvas.transform, false);
            timeCaption.name = "S10 Time Card";
            timeCaption.text = S1OpeningController.FormatOpeningTimeLabel();
            timeCaption.color = Color.white;
            timeCaption.raycastTarget = false;
            timeCaption.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!IsActive || IsPresentationPaused) return;
            if (phase == PostOfficeS10Phase.FifthLetterPickup)
            {
                if (endingVariant == PostOfficeS10EndingVariant.Later) TryCompletePhase(CurrentTicket);
                else
                {
                    worthHoldElapsed += Time.deltaTime;
                    if (worthHoldElapsed >= config.worthBasketHoldSeconds) TryCompletePhase(CurrentTicket);
                }
                return;
            }
            if (phase != PostOfficeS10Phase.EntryFade) return;
            float returnStart = config.entryFadeSeconds + config.basketIntroHoldSeconds;
            float halfReturn = config.basketReturnSeconds * .5f;
            float cutAt = returnStart + halfReturn;
            float entryDuration = returnStart + config.basketReturnSeconds;
            if (!entryDeskCut)
            {
                entryElapsed = Mathf.Min(cutAt, entryElapsed + Time.deltaTime);
                if (entryElapsed >= config.entryFadeSeconds) timeCaption.gameObject.SetActive(false);
                fade.alpha = entryElapsed < returnStart
                    ? 1f - Mathf.SmoothStep(0f, 1f, entryElapsed / config.entryFadeSeconds)
                    : Mathf.SmoothStep(0f, 1f, (entryElapsed - returnStart) / halfReturn);
                if (entryElapsed < cutAt) return;

                // Render the opaque cut frame even when a long frame strides across the midpoint.
                fade.alpha = 1f;
                opening.SetDeskViewPose(originalViewPosition, opening.OpeningDeskRotation);
                entryDeskCut = true;
                return;
            }
            entryElapsed = Mathf.Min(entryDuration, entryElapsed + Time.deltaTime);
            fade.alpha = 1f - Mathf.SmoothStep(0f, 1f, (entryElapsed - cutAt) / halfReturn);
            if (entryElapsed < entryDuration) return;
            entryCanvas.SetActive(false);
            Enter(PostOfficeS10Phase.ReadyForAutomaticWork);
            if (!IsActive || phase != PostOfficeS10Phase.ReadyForAutomaticWork) return;
            Enter(PostOfficeS10Phase.AutomaticOrdinarySorting);
            BeginStoryWork();
        }

        private PostOfficeAutomaticWork BuildPublicWork(int index) => new PostOfficeAutomaticWork
        {
            segment = "S10.1/public", seconds = publicLetterSeconds,
            mode = PostOfficeAutomaticMode.SortIntoBaskets, authoredIndices = new[] { authoredOrder[index] }
        };

        private void BeginStoryWork()
        {
            int index = CompletedLetterCount;
            bool fifth = phase == PostOfficeS10Phase.AutomaticFifthBasketTransfer;
            if (!IsActive || index >= authoredOrder.Length ||
                (!fifth && phase != PostOfficeS10Phase.AutomaticOrdinarySorting)) return;

            PostOfficeAutomaticWork work;
            if (fifth)
            {
                var landing = scenePresentation != null ? scenePresentation.GetFifthBasketLanding(fifthBasketArrivals) : null;
                if (landing == null || !scenePresentation.IsPresenting || scenePresentation.fifthBasket == null ||
                    !scenePresentation.fifthBasket.activeInHierarchy || scenePresentation.fifthBasketEntry == null)
                {
                    Debug.LogError("S10 needs its fifth basket and the selected envelope's entry and landing anchors.", this);
                    Cancel();
                    return;
                }
                work = new PostOfficeAutomaticWork { segment = "S10.1/fifth", seconds = .74f,
                    mode = PostOfficeAutomaticMode.S10UnstampedTransfer, authoredIndices = new[] { authoredOrder[index] },
                    transferEntry = scenePresentation.fifthBasketEntry, transferLanding = landing };
            }
            else work = BuildPublicWork(index);

            var ticket = CurrentTicket;
            PostOfficeMailDeck expectedDesk = null;
            if (!opening.BeginAutomaticDesk(work, () => StoryWorkFinished(ticket, index, expectedDesk)))
            {
                Debug.LogError($"S10 could not start envelope {index + 1}.", this);
                Cancel();
                return;
            }
            expectedDesk = ownedDesk = opening.ExternalDeskState;
            if (IsCurrent(ticket)) opening.SetAutomaticWorkFrame(true, true);
        }

        private void StoryWorkFinished(PhaseTicket ticket, int index, PostOfficeMailDeck expectedDesk)
        {
            if (!IsCurrent(ticket) || index != CompletedLetterCount || expectedDesk == null ||
                !ReferenceEquals(opening.ExternalDeskState, expectedDesk) || !ReferenceEquals(ownedDesk, expectedDesk)) return;
            bool fifth = ticket.Phase == PostOfficeS10Phase.AutomaticFifthBasketTransfer;
            if (ownedDesk.IsUnstampedTransfer != fifth || !ownedDesk.IsFinished ||
                ownedDesk.CompletedCount != 1 || opening.AutomaticLetterCompletedCount != 1)
            {
                Debug.LogError($"S10 cannot commit envelope {index + 1} before it lands.", this);
                Cancel();
                return;
            }
            if (fifth)
            {
                fifthBasketArrivals++;
                fifthBasketTransferCompleted = fifthBasketArrivals == 2;
                if (fifthBasketArrivals == 1) session.State.TrySetBool("FLAG_S10_FIFTH_BASKET", true);
                if (!IsCurrent(ticket)) return;
                FifthBasketLetterArrived?.Invoke(fifthBasketArrivals);
                if (!IsCurrent(ticket)) return;
                if (fifthBasketArrivals == 1 && endingVariant == PostOfficeS10EndingVariant.Later &&
                    (coworkerPresentation == null || !coworkerPresentation.TryBeginApproach()))
                {
                    Debug.LogError("S10 could not start the Later coworker after the first fifth-basket envelope landed.", this);
                    Cancel();
                    return;
                }
            }
            else ordinaryCompletedCount++;

            if (!TryCompletePhase(ticket)) return;
            if (phase != PostOfficeS10Phase.FifthLetterPickup) BeginStoryWork();
            else if (endingVariant == PostOfficeS10EndingVariant.Later) TryCompletePhase(CurrentTicket);
        }

        private void BeginWorthBackgroundWork(PhaseTicket ticket, int index)
        {
            // One lower envelope stays on the desk throughout the final shot.
            if (!IsCurrent(ticket) || index >= reserveOrder.Length - 1) return;
            var work = new PostOfficeAutomaticWork
            {
                segment = "S10.2/background",
                seconds = Mathf.Max(.1f, endingPresentation.pullbackSeconds * .5f),
                mode = PostOfficeAutomaticMode.SortIntoBaskets,
                authoredIndices = new[] { reserveOrder[index] }
            };
            PostOfficeMailDeck expectedDesk = null;
            if (!opening.BeginAutomaticDesk(work, () =>
            {
                if (expectedDesk == null || !expectedDesk.IsFinished || expectedDesk.CompletedCount != 1 ||
                    !ReferenceEquals(ownedDesk, expectedDesk) || !ReferenceEquals(opening.ExternalDeskState, expectedDesk)) return;
                BeginWorthBackgroundWork(ticket, index + 1);
            }))
            {
                Debug.LogError("S10 could not start background sorting with its reserved envelope.", this);
                return;
            }
            expectedDesk = ownedDesk = opening.ExternalDeskState;
            if (IsCurrent(ticket)) opening.SetAutomaticWorkFrame(true, true);
        }

        public bool IsCurrent(PhaseTicket ticket) => IsActive && ticket.Owner == this &&
            ticket.Serial == serial && ticket.Generation == generation && ticket.Phase == phase;

        /// <summary>Only the current phase's consumer may commit its completed action.</summary>
        public bool TryCompletePhase(PhaseTicket ticket)
        {
            if (!IsCurrent(ticket)) return false;
            PostOfficeS10Phase next;
            switch (phase)
            {
                case PostOfficeS10Phase.AutomaticOrdinarySorting:
                    if (ordinaryCompletedCount != fifthBasketArrivals + 1) return false;
                    next = PostOfficeS10Phase.AutomaticFifthBasketTransfer;
                    break;
                case PostOfficeS10Phase.AutomaticFifthBasketTransfer:
                    if (ordinaryCompletedCount == 0 || fifthBasketArrivals != ordinaryCompletedCount) return false;
                    next = fifthBasketTransferCompleted ? PostOfficeS10Phase.FifthLetterPickup : PostOfficeS10Phase.AutomaticOrdinarySorting;
                    break;
                case PostOfficeS10Phase.FifthLetterPickup:
                    if (!fifthBasketTransferCompleted || CompletedLetterCount != authoredOrder.Length) return false;
                    if (endingVariant == PostOfficeS10EndingVariant.WorthDeliver)
                    {
                        if (worthHoldElapsed < config.worthBasketHoldSeconds) return false;
                        next = PostOfficeS10Phase.Pullback;
                    }
                    else
                    {
                        if (coworkerPresentation == null || !coworkerPresentation.HasArrived) return false;
                        next = PostOfficeS10Phase.CoworkerIntro;
                    }
                    break;
                case PostOfficeS10Phase.CoworkerIntro:
                    if (responsePresentation == null || !responsePresentation.CanComplete(ticket)) return false;
                    next = PostOfficeS10Phase.Pullback;
                    break;
                case PostOfficeS10Phase.Pullback:
                case PostOfficeS10Phase.FadeOut:
                    if (endingPresentation == null || !endingPresentation.CanComplete(ticket)) return false;
                    next = phase == PostOfficeS10Phase.Pullback ? PostOfficeS10Phase.FadeOut : PostOfficeS10Phase.Completed;
                    break;
                default:
                    return false;
            }
            Enter(next);
            return true;
        }

        private void Enter(PostOfficeS10Phase next)
        {
            phase = next;
            ++serial;
            var ticket = CurrentTicket;
            session.EnterSegment("S10", next.ToString());
            if (!IsCurrent(ticket)) return;
            PhaseEntered?.Invoke(ticket);
            if (!IsCurrent(ticket)) return;
            if (next == PostOfficeS10Phase.Pullback && endingVariant == PostOfficeS10EndingVariant.WorthDeliver)
                BeginWorthBackgroundWork(ticket, 0);
            if (next != PostOfficeS10Phase.Completed) return;
            ReleaseOwnedDesk();
            if (!IsCurrent(ticket)) return;
            active = false;
            // Black is the ending, not a return to interactive gameplay. Restart releases this lease.
            ReleasePresentation(true);
            Completed?.Invoke(generation);
        }

        public void Cancel()
        {
            if (!StartupPrepared && !active && entryCanvas == null) return;
            bool notify = active;
            active = StartupPrepared = false;
            ++serial;
            phase = PostOfficeS10Phase.Cancelled;
            ReleaseOwnedDesk();
            authoredOrder = Array.Empty<int>();
            reserveOrder = Array.Empty<int>();
            ordinaryCompletedCount = 0;
            worthHoldElapsed = 0f;
            fifthBasketTransferCompleted = false;
            fifthBasketArrivals = 0;
            letterOrder = Array.Empty<string>();
            ReleasePresentation();
            if (opening != null)
            {
                opening.SetAutomaticWorkFrame(false, true);
                opening.SetDeskLookOwnership(true, false);
                opening.audioFeedback?.StopAll();
                if (viewCaptured && opening.deskCamera != null)
                    opening.SetDeskViewPose(originalViewPosition, originalViewRotation);
            }
            viewCaptured = false;
            if (notify) Cancelled?.Invoke(generation);
            endingVariant = PostOfficeS10EndingVariant.Later;
        }

        private void ReleaseOwnedDesk()
        {
            var desk = ownedDesk;
            ownedDesk = null;
            if (desk != null && opening != null && ReferenceEquals(opening.ExternalDeskState, desk))
                opening.CancelDeskSession();
        }

        private void ReleasePresentation(bool keepInput = false)
        {
            if (!keepInput) { inputLease?.Dispose(); inputLease = null; }
            if (entryCanvas == null) return;
            entryCanvas.SetActive(false);
            Destroy(entryCanvas);
            entryCanvas = null; fade = null; timeCaption = null;
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= Cancel;
            Cancel();
        }
    }
}
