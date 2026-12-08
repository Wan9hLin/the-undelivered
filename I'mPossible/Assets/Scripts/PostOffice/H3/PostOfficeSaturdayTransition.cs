using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Friday's finite work ends before this non-interactive Saturday evening handoff.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeSaturdayTransition : MonoBehaviour
    {
        public PostOfficeWeekController week;
        public PostOfficeS02Controller evening;
        public GameObject panel;
        public UnityEngine.UI.Image cover;
        public TMP_Text dayLabel;
        public string saturdayLabel = "Saturday evening";
        [Min(.01f)] public float fadeToBlackSeconds = .6f, blackHoldSeconds = .6f, revealSeconds = .8f;
        [Min(.01f)] public float turnSeconds = 1.2f, frameSeconds = .6f;
        [Min(0f)] public float settleSeconds = .6f;

        private PostOfficeChapterOneController.PhaseTicket ticket;
        private PlayerControlGate.Lease lease;
        private Vector3 turnPosition;
        private Quaternion turnRotation;
        private float elapsed;
        private bool active, prepared, turning, ownsEvening;
        public bool IsActive => active;
        public bool IsPrepared => prepared;
        public bool OwnsEvening => ownsEvening;
        public float Elapsed => elapsed;
        public float Duration => fadeToBlackSeconds + blackHoldSeconds + revealSeconds + turnSeconds + frameSeconds + settleSeconds;

        private void OnEnable()
        {
            if (week == null || week.chapter == null) return;
            week.chapter.ChapterCancelled += Cancel;
            week.chapter.PhaseEntered += Enter;
        }

        private void OnDisable()
        {
            bool cancel = active && week != null && week.chapter != null && week.chapter.IsCurrent(ticket);
            if (week != null && week.chapter != null)
            {
                week.chapter.ChapterCancelled -= Cancel;
                week.chapter.PhaseEntered -= Enter;
            }
            Clear();
            if (cancel) week.chapter.CancelChapter();
        }

        private void Cancel(int generation) => Clear();

        private void Enter(PostOfficeChapterOneController.PhaseTicket next)
        {
            if (next.Phase == PostOfficeChapterPhase.V05 || next.Phase == PostOfficeChapterPhase.FinalStamp ||
                next.Phase == PostOfficeChapterPhase.Blackout || next.Phase == PostOfficeChapterPhase.Completed) return;
            Clear();
        }

        public bool Begin(PostOfficeChapterOneController.PhaseTicket next)
        {
            Clear();
            if (!isActiveAndEnabled || week == null || evening == null || panel == null || cover == null ||
                dayLabel == null || week.opening == null || week.chapter == null ||
                week.chapter.doorViewPose == null || !week.chapter.IsCurrent(next)) return false;
            ticket = next;
            active = true;
            lease = week.controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Preserve);
            week.controlGate.ConsumeInput();
            panel.SetActive(true);
            SetCover(0f, false);
            return true;
        }

        /// <returns>True only after the evening view, turn, frame and settle have completed.</returns>
        public bool Advance(float seconds)
        {
            if (!active || !week.chapter.IsCurrent(ticket)) return false;
            elapsed += Mathf.Max(0f, seconds);
            float blackAt = fadeToBlackSeconds;
            float revealAt = blackAt + blackHoldSeconds;
            float turnAt = revealAt + revealSeconds;
            float frameAt = turnAt + turnSeconds;
            if (!prepared && elapsed >= blackAt)
            {
                week.PrepareSaturdayDesk();
                evening.ApplyEveningLighting();
                ownsEvening = prepared = true;
            }
            if (elapsed < blackAt)
                SetCover(Mathf.SmoothStep(0f, 1f, elapsed / Mathf.Max(.01f, fadeToBlackSeconds)), false);
            else if (elapsed < revealAt)
                SetCover(1f, true);
            else if (elapsed < turnAt)
                SetCover(1f - Mathf.SmoothStep(0f, 1f, (elapsed - revealAt) / Mathf.Max(.01f, revealSeconds)), true);
            else
            {
                SetCover(0f, false);
                if (!turning)
                {
                    turning = true;
                    turnPosition = week.viewCamera.transform.position;
                    turnRotation = week.viewCamera.transform.rotation;
                    week.opening.BeginDeskViewReframe();
                }
                var pose = week.chapter.doorViewPose;
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - turnAt) / Mathf.Max(.01f, turnSeconds)));
                week.opening.ReframeDeskViewPose(Vector3.Lerp(turnPosition, pose.position, blend),
                    Quaternion.Slerp(turnRotation, pose.rotation, blend));
                if (elapsed >= frameAt) week.opening.SetAutomaticWorkFrame(true);
            }
            return elapsed >= Duration;
        }

        private void SetCover(float alpha, bool label)
        {
            cover.color = new Color(0f, 0f, 0f, alpha);
            dayLabel.text = label ? saturdayLabel : "";
            dayLabel.alpha = alpha;
            // The existing optional reader fades with this same exit coverage.
            if (week.exitCover != null) week.exitCover.color = new Color(0f, 0f, 0f, alpha);
        }

        public void CompleteVideoHandoff()
        {
            bool ownedFrame = active || lease != null;
            active = false;
            if (panel != null) panel.SetActive(false);
            if (dayLabel != null) dayLabel.text = "";
            if (ownedFrame && week != null && week.opening != null) week.opening.SetAutomaticWorkFrame(false, true);
            lease?.Dispose(); lease = null;
        }

        public void Clear()
        {
            bool owned = active || ownsEvening;
            CompleteVideoHandoff();
            if (owned && evening != null) evening.RestoreDaytimeLighting();
            ownsEvening = prepared = turning = false;
            elapsed = 0f;
        }
    }
}
