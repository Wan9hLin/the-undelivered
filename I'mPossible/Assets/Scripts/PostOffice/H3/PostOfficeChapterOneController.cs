using System;
using ImPossible.PostOffice.Common;
using ImPossible.PostOffice.H5;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>
    /// Phase owner connected to real S01 boundaries. Story sequence consumers use
    /// generation-bound tickets; entering a phase alone does not play its sequence.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-200)]
    public sealed class PostOfficeChapterOneController : MonoBehaviour
    {
        public readonly struct PhaseTicket
        {
            internal readonly PostOfficeChapterOneController Owner;
            internal readonly int Serial;
            public readonly int Generation;
            public readonly PostOfficeChapterPhase Phase;
            internal PhaseTicket(PostOfficeChapterOneController owner, int serial, int generation, PostOfficeChapterPhase phase)
            { Owner = owner; Serial = serial; Generation = generation; Phase = phase; }
        }

        public PostOfficeChapterOneConfig config = new PostOfficeChapterOneConfig();
#if UNITY_EDITOR
        public enum EditorPlayStartPoint { FromBeginning, S04, S10 }
        [Header("Editor Play start")]
        [Tooltip("Applied when entering Play Mode only. Explicit Restart still starts at V00. Ignored in Player builds.")]
        public EditorPlayStartPoint editorPlayStart = EditorPlayStartPoint.FromBeginning;
#endif
        [Header("Scene references")]
        public S1OpeningController opening;
        public PlayerControlGate controlGate;
        public SharedSequencePresenter sequencePresenter;
        public PostOfficePlayerModeAdapter playerModes;
        public Transform seatPose;
        public Transform doorViewPose;
        public Transform finalStampViewPose;
        public Transform doorApproach;
        public Transform chairTarget;
        [SerializeField] private PostOfficeChapterPhase phase;
        [SerializeField] private PostOfficeBranch branch;
        [SerializeField] private int generation = -1;
        private SharedGameSession session;
        private int serial;
        private int lastStartedGeneration = -1;
        private bool active;
        private bool started;
        private S1OpeningController subscribedOpening;
        public PostOfficeChapterPhase Phase => phase;
        public PostOfficeBranch Branch => branch;
        public int Generation => generation;
        public bool IsActive => active && session != null && generation == session.RunGeneration;
        public PhaseTicket CurrentTicket => new PhaseTicket(this, serial, generation, phase);
        public bool IsCurrent(PhaseTicket ticket) => Matches(ticket);
        public event Action<PhaseTicket> PhaseEntered;
        public event Action<int> ChapterCompleted;
        public event Action<int> ChapterCancelled;
        /// <summary>Optional demo exit; true retains this completed V05 ticket before the final stamp starts.</summary>
        public event Func<PhaseTicket, bool> PlaytestExitRequested;

        private void Awake()
        {
            var epilogue = GetComponent<PostOfficeS10Controller>();
            bool previewS10 = false;
#if UNITY_EDITOR
            previewS10 = editorPlayStart == EditorPlayStartPoint.S10;
#endif
            if (epilogue != null && epilogue.TryPrepareStartup(previewS10)) return;
            if (PostOfficeS10Entry.HasPendingEntry)
            {
                // An invalid arrival setup must not fall through to V00 and erase Kx's run.
                opening?.RequestExternalDeskStart();
                Debug.LogError("S10 arrival needs its enabled H5 controller and scene references. Run the H5 entry setup.", this);
                return;
            }
            bool developmentShortcut = false;
#if UNITY_EDITOR
            developmentShortcut = editorPlayStart != EditorPlayStartPoint.FromBeginning;
#endif
            var startMenu = GetComponent<PostOfficeStartMenu>();
            if (!developmentShortcut && startMenu != null && startMenu.enabled && startMenu.gameObject.activeInHierarchy &&
                startMenu.TryPrepareStartup(this)) return;
#if UNITY_EDITOR
            if (previewS10)
                Debug.LogWarning("S10 Play start needs its configured H5 entry controller. Starting from V00.", this);
            if (editorPlayStart != EditorPlayStartPoint.S04) return;
            if (config == null || config.entryMode != PostOfficeEntryMode.ContinuousChapterOne ||
                opening == null || !opening.enabled || !opening.gameObject.activeInHierarchy ||
                GetComponent<PostOfficeChapterVideoController>() == null ||
                GetComponent<PostOfficeWeekController>() == null)
            {
                Debug.LogWarning("S04 Play start needs continuous chapter mode and the active opening / week consumers. Starting from V00.", this);
                return;
            }
            // This controller's -200 order runs before the original opening Awake.
            // Suppress its intro before a VideoPlayer or sequence can start.
            opening.RequestDevelopmentWeekStart();
#endif
        }

        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += CancelChapter;
            session.RunReset += ResetAfterNewRun;
            session.SegmentEntered += OnSegmentEntered;
            ConfigureOpeningExit();
            if (started) ConnectOpening();
        }
        private void Start()
        {
            started = true;
            // Subscribe after S01 Awake connects its bridge. Its COMPLETE publication
            // must happen before H3 publishes S02; otherwise shared state ends in S01.
            ConnectOpening();
            if (opening != null && opening.ExternalDeskStartPrepared) return;
#if UNITY_EDITOR
            if (opening != null && opening.DevelopmentWeekStartPrepared)
            {
                var videos = GetComponent<PostOfficeChapterVideoController>();
                var week = GetComponent<PostOfficeWeekController>();
                // All scene Awakes and event subscriptions are now ready. Use the
                // same S04 entry consumers as V04, without simulating earlier phases.
                if (videos != null && videos.isActiveAndEnabled && week != null && week.isActiveAndEnabled)
                {
                    if (!IsActive) BeginCurrentRun();
                    if (IsActive && phase == PostOfficeChapterPhase.S01Opening)
                    {
                        Enter(PostOfficeChapterPhase.S04Week);
                        return;
                    }
                }
                Debug.LogWarning("S04 Play start could not initialize its consumers. Starting from V00.", this);
                opening.NewGame();
            }
#endif
            if (opening != null && !IsActive && phase == PostOfficeChapterPhase.Idle)
            {
                BeginCurrentRun();
                if (opening.OpeningFinished) OnOpeningCompleted();
            }
        }
        private void OnDisable()
        {
            DisconnectOpening();
            CancelChapter();
            if (opening != null) opening.SetContinuousChapterExit(false);
            if (session == null) return;
            session.RunResetting -= CancelChapter;
            session.RunReset -= ResetAfterNewRun;
            session.SegmentEntered -= OnSegmentEntered;
        }

        private void ConfigureOpeningExit()
        {
            if (opening != null && config != null)
                opening.SetContinuousChapterExit(config.entryMode == PostOfficeEntryMode.ContinuousChapterOne);
        }
        private void ConnectOpening()
        {
            DisconnectOpening();
            if (opening == null) return;
            subscribedOpening = opening;
            subscribedOpening.OpeningCompleted += OnOpeningCompleted;
        }
        private void DisconnectOpening()
        {
            if (subscribedOpening != null) subscribedOpening.OpeningCompleted -= OnOpeningCompleted;
            subscribedOpening = null;
        }
        private void OnSegmentEntered(string scene, string segment)
        {
            // The existing bridge has already opened the new generation here.
            // Do not subscribe to RunStarted before the bridge and capture the old run.
            if (scene != "S01" || segment != "INTRO") return;
            ConfigureOpeningExit();
            BeginCurrentRun();
        }
        private void OnOpeningCompleted()
        {
            if (opening == null || !opening.OpeningFinished || phase != PostOfficeChapterPhase.S01Opening) return;
            TryCompletePhase(CurrentTicket);
        }

        /// <summary>Starts ownership of the existing run; never clears shared story flags.</summary>
        public bool BeginCurrentRun()
        {
            if (!isActiveAndEnabled || IsActive || config == null || lastStartedGeneration == session.RunGeneration) return false;
            generation = session.RunGeneration;
            lastStartedGeneration = generation;
            branch = PostOfficeBranch.Unselected;
            active = true;
            Enter(PostOfficeChapterPhase.S01Opening);
            return true;
        }

        public bool TryCompletePhase(PhaseTicket ticket)
        {
            if (!Matches(ticket) || phase == PostOfficeChapterPhase.Choice) return false;
            var next = Next(phase);
            if (next == PostOfficeChapterPhase.Idle) return false;
            if (phase == PostOfficeChapterPhase.V05 && next == PostOfficeChapterPhase.FinalStamp && PlaytestExitRequested != null)
            {
                foreach (Func<PhaseTicket, bool> handler in PlaytestExitRequested.GetInvocationList())
                {
                    if (handler(ticket) || !Matches(ticket)) return true;
                }
            }
            Enter(next);
            return true;
        }

        public bool TryCommitBranch(PostOfficeBranch choice, PhaseTicket ticket)
        {
            if (!Matches(ticket) || phase != PostOfficeChapterPhase.Choice ||
                branch != PostOfficeBranch.Unselected || choice == PostOfficeBranch.Unselected ||
                !Enum.IsDefined(typeof(PostOfficeBranch), choice)) return false;
            // Lock locally before publishing flags or notifying any consumers.
            branch = choice;
            session.State.TrySetBool("FLAG_S02_FOLLOWED", choice == PostOfficeBranch.Follow);
            if (!Matches(ticket)) return true;
            Enter(choice == PostOfficeBranch.Follow ? PostOfficeChapterPhase.V03Follow : PostOfficeChapterPhase.S02Stay);
            return true;
        }

        public void CancelChapter()
        {
            if (!active) return;
            active = false;
            ++serial;
            phase = PostOfficeChapterPhase.Cancelled;
            sequencePresenter?.Cancel();
            opening?.CancelDeskSession();
            playerModes?.Sit(seatPose, false);
            ChapterCancelled?.Invoke(generation);
        }

        /// <summary>Only explicit restart uses S01's existing new-run bridge.</summary>
        public bool RestartFromS01()
        {
            if (opening == null || !opening.isActiveAndEnabled) return false;
            CancelChapter();
            opening.NewGame();
            return IsActive || BeginCurrentRun();
        }

        private bool Matches(PhaseTicket ticket) => IsActive && ticket.Owner == this &&
            ticket.Serial == serial && ticket.Generation == generation && ticket.Phase == phase;

        private void ResetAfterNewRun()
        {
            active = false;
            ++serial;
            generation = session.RunGeneration;
            branch = PostOfficeBranch.Unselected;
            phase = PostOfficeChapterPhase.Idle;
        }

        private void Enter(PostOfficeChapterPhase next)
        {
            phase = next;
            ++serial;
            Segment(next, out string scene, out string segment);
            session.EnterSegment(scene, segment);
            bool completed = next == PostOfficeChapterPhase.Completed;
            if (completed || next == PostOfficeChapterPhase.S01StandaloneComplete) active = false;
            var ticket = CurrentTicket;
            ApplyPlayerMode(next);
            PhaseEntered?.Invoke(ticket);
            // Reentrant restart/cancellation must not deliver the old completion.
            if (completed && ticket.Serial == serial && generation == session.RunGeneration)
                ChapterCompleted?.Invoke(generation);
        }

        private void ApplyPlayerMode(PostOfficeChapterPhase next)
        {
            if (playerModes == null) return;
            switch (next)
            {
                case PostOfficeChapterPhase.S01Opening:
                    playerModes.Sit(seatPose, false);
                    opening?.SetDeskLookOwnership(true, false);
                    break;
                case PostOfficeChapterPhase.S01StandaloneComplete:
                    playerModes.SetChoiceMovement(false);
                    opening?.SetDeskLookOwnership(true, false);
                    break;
                case PostOfficeChapterPhase.S02Evening: playerModes.Sit(null, false); break;
                case PostOfficeChapterPhase.Choice: playerModes.Sit(doorViewPose, true); break;
                case PostOfficeChapterPhase.S02Stay:
                case PostOfficeChapterPhase.S04Week: playerModes.Sit(seatPose, false); break;
                case PostOfficeChapterPhase.FinalStamp: playerModes.Sit(finalStampViewPose, false); break;
                default: playerModes.SetChoiceMovement(false); break;
            }
        }

        private PostOfficeChapterPhase Next(PostOfficeChapterPhase current)
        {
            switch (current)
            {
                case PostOfficeChapterPhase.S01Opening: return config.entryMode == PostOfficeEntryMode.StandaloneS01
                    ? PostOfficeChapterPhase.S01StandaloneComplete : PostOfficeChapterPhase.S02Evening;
                case PostOfficeChapterPhase.S02Evening: return PostOfficeChapterPhase.V02;
                case PostOfficeChapterPhase.V02: return PostOfficeChapterPhase.Choice;
                case PostOfficeChapterPhase.V03Follow:
                case PostOfficeChapterPhase.S02Stay: return PostOfficeChapterPhase.V04Dinner;
                case PostOfficeChapterPhase.V04Dinner: return PostOfficeChapterPhase.S04Week;
                case PostOfficeChapterPhase.S04Week: return PostOfficeChapterPhase.V05;
                case PostOfficeChapterPhase.V05: return PostOfficeChapterPhase.FinalStamp;
                case PostOfficeChapterPhase.FinalStamp: return PostOfficeChapterPhase.Blackout;
                case PostOfficeChapterPhase.Blackout: return PostOfficeChapterPhase.Completed;
                default: return PostOfficeChapterPhase.Idle;
            }
        }

        private static void Segment(PostOfficeChapterPhase value, out string scene, out string segment)
        {
            if (value == PostOfficeChapterPhase.S01Opening || value == PostOfficeChapterPhase.S01StandaloneComplete) scene = "S01";
            else if (value == PostOfficeChapterPhase.V04Dinner) scene = "S03";
            else if ((int)value >= (int)PostOfficeChapterPhase.S04Week) scene = "S04";
            else scene = "S02";
            segment = value.ToString();
        }
    }
}
