#if UNITY_EDITOR
using ImPossible.PostOffice.Common;
using ImPossible.PostOffice.S1;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Temporary, opt-in Play Mode fixture for this batch. No scene writes or gameplay HUD.</summary>
    [AddComponentMenu("ImPossible/Development/Post Office Foundation Preview")]
    public sealed class PostOfficeFoundationPreview : MonoBehaviour
    {
        public S1OpeningController opening;
        public PostOfficeChapterOneController chapter;
        [SerializeField] private string currentLetter;
        [SerializeField] private int completed;
        [SerializeField] private int total;
        [SerializeField] private bool backRead;
        [SerializeField] private bool archiveRead;
        [SerializeField] private bool stamped;
        [SerializeField] private int chapterCompletions;
        [SerializeField] private int chapterCancellations;
        private PostOfficeMailDeck deck;
        private S1OpeningController subscribed;
        private PostOfficeChapterOneController subscribedChapter;
        private bool ownsDesk;

        private bool Ready()
        {
            if (!Application.isPlaying || opening == null)
            { Debug.LogWarning("H3 foundation preview requires Play Mode and the S1 Opening reference.", this); return false; }
            if (subscribed != opening)
            {
                Disconnect();
                subscribed = opening;
                subscribed.DeskWorkCancelled += Cancelled;
            }
            return true;
        }

        [ContextMenu("Desk/Preview S04 eight-letter deck")]
        private void Week()
        {
            if (!Ready()) return;
            var next = PostOfficeMailDeck.CreateWeek(opening.letters, opening.ReadMemory);
            ownsDesk = opening.BeginManualDesk(next);
            deck = ownsDesk ? next : null;
            if (!ownsDesk) Debug.LogWarning("Finish the original S01 first. Preview cannot interrupt S01.", this);
        }
        [ContextMenu("Desk/Preview S02 evening (10 seconds)")]
        private void Evening() => Automatic(chapter != null ? chapter.config.CreateEveningWork() : PostOfficeAutomaticWork.Evening());
        [ContextMenu("Desk/Preview S02 stay (15 seconds)")]
        private void StayWork() => Automatic(chapter != null ? chapter.config.CreateStayWork() : PostOfficeAutomaticWork.Stay());
        [ContextMenu("Desk/Preview final stamp (3 seconds, no basket)")]
        private void FinalStamp() => Automatic(chapter != null ? chapter.config.CreateFinalStampWork() : PostOfficeAutomaticWork.FinalStamp());
        private void Automatic(PostOfficeAutomaticWork work)
        {
            if (!Ready()) return;
            deck = null;
            ownsDesk = opening.BeginAutomaticDesk(work, () => Debug.Log(work.segment + " desk preview completed once.", this));
            if (!ownsDesk) Debug.LogWarning("Finish the original S01 first. Preview cannot interrupt S01.", this);
        }
        [ContextMenu("Desk/Cancel preview and restore original S01 endpoint")]
        private void Cancel()
        {
            if (ownsDesk && subscribed != null) subscribed.CancelDeskSession();
            ownsDesk = false;
            deck = null;
        }

        [ContextMenu("Phase/Begin existing run (no reset)")]
        private void BeginPhase()
        {
            if (!PhaseReady()) return;
            Debug.Log("H3 phase owner BeginCurrentRun: " + chapter.BeginCurrentRun(), this);
        }
        [ContextMenu("Phase/Complete current phase and reject duplicate")]
        private void AdvancePhase()
        {
            if (!PhaseReady()) return;
            var ticket = chapter.CurrentTicket;
            bool first = chapter.TryCompletePhase(ticket);
            bool duplicate = chapter.TryCompletePhase(ticket);
            Debug.Log("H3 phase completion accepted=" + first + ", duplicate accepted=" + duplicate, this);
        }
        [ContextMenu("Phase/Commit follow and reject stay with same ticket")]
        private void Follow()
        {
            if (!PhaseReady()) return;
            var ticket = chapter.CurrentTicket;
            bool first = chapter.TryCommitBranch(PostOfficeBranch.Follow, ticket);
            bool competing = chapter.TryCommitBranch(PostOfficeBranch.Stay, ticket);
            Debug.Log("H3 Follow accepted=" + first + ", competing Stay accepted=" + competing, this);
        }
        [ContextMenu("Phase/Commit stay and reject follow with same ticket")]
        private void Stay()
        {
            if (!PhaseReady()) return;
            var ticket = chapter.CurrentTicket;
            bool first = chapter.TryCommitBranch(PostOfficeBranch.Stay, ticket);
            bool competing = chapter.TryCommitBranch(PostOfficeBranch.Follow, ticket);
            Debug.Log("H3 Stay accepted=" + first + ", competing Follow accepted=" + competing, this);
        }
        [ContextMenu("Phase/Cancel twice (one cancellation)")]
        private void CancelPhase()
        {
            if (!PhaseReady()) return;
            chapter.CancelChapter();
            chapter.CancelChapter();
        }

        [ContextMenu("Control/Preview Choice after real S01 (skip S02 clocks)")]
        private void PreviewChoice()
        {
            if (!PhaseReady() || opening == null || !opening.OpeningFinished ||
                chapter.config.entryMode != PostOfficeEntryMode.ContinuousChapterOne) return;
            if (chapter.Phase == PostOfficeChapterPhase.S02Evening)
                chapter.TryCompletePhase(chapter.CurrentTicket);
            if (chapter.Phase == PostOfficeChapterPhase.V02)
            {
                if (chapter.sequencePresenter != null && chapter.sequencePresenter.IsPlaying)
                    chapter.sequencePresenter.AdvanceClock(chapter.config.video02Seconds);
                else chapter.TryCompletePhase(chapter.CurrentTicket);
            }
            if (chapter.Phase != PostOfficeChapterPhase.Choice)
                Debug.LogWarning("Choice control preview requires the same run's S02 entry. Restart S01 for another preview.", this);
        }
        [ContextMenu("Control/Return to seat within Choice preview")]
        private void ReturnToSeat()
        {
            if (!PhaseReady() || chapter.Phase != PostOfficeChapterPhase.Choice ||
                chapter.Branch != PostOfficeBranch.Unselected || chapter.playerModes == null) return;
            chapter.playerModes.Sit(chapter.seatPose, true);
        }
        [ContextMenu("Control/Restart actual S01 (new run)")]
        private void RestartOpening()
        {
            if (PhaseReady()) chapter.RestartFromS01();
        }

        private bool PhaseReady()
        {
            if (!Application.isPlaying || chapter == null) return false;
            if (subscribedChapter != chapter)
            {
                DisconnectChapter();
                subscribedChapter = chapter;
                subscribedChapter.ChapterCompleted += CompletedChapter;
                subscribedChapter.ChapterCancelled += CancelledChapter;
            }
            return true;
        }
        private void CompletedChapter(int generation) => ++chapterCompletions;
        private void CancelledChapter(int generation) => ++chapterCancellations;
        private void DisconnectChapter()
        {
            if (subscribedChapter != null)
            {
                subscribedChapter.ChapterCompleted -= CompletedChapter;
                subscribedChapter.ChapterCancelled -= CancelledChapter;
            }
            subscribedChapter = null;
        }

        private void Update()
        {
            currentLetter = deck?.CurrentLetter?.id ?? string.Empty;
            completed = deck?.CompletedCount ?? 0;
            total = deck?.TotalCount ?? 0;
            backRead = deck != null && deck.ViewedBack;
            archiveRead = deck != null && deck.ViewedArchive;
            stamped = deck != null && deck.IsStamped;
        }
        private void Cancelled() { ownsDesk = false; deck = null; }
        private void Disconnect()
        {
            if (subscribed != null) subscribed.DeskWorkCancelled -= Cancelled;
            subscribed = null;
        }
        private void OnDisable() { Cancel(); Disconnect(); DisconnectChapter(); }
    }
}
#endif
