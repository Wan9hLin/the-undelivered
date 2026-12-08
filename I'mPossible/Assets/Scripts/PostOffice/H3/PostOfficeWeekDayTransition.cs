using ImPossible.Localization;
using ImPossible.Shared;
using TMPro;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>A short visual time jump, driven by the week clock without extending it.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeWeekDayTransition : MonoBehaviour
    {
        public PostOfficeWeekController week;
        public PlayerControlGate controlGate;
        public GameObject panel;
        public UnityEngine.UI.Image cover;
        public TMP_Text dayLabel;
        [Min(.01f)] public float fadeToBlackSeconds = .6f, blackHoldSeconds = .6f, revealSeconds = .8f;
        private PlayerControlGate.Lease lease;
        private int dayIndex = -1;
        private int sampledDay = -1;
        private int returnViewDay = -1, completedViewDay = -1;
        private Vector3 returnViewPosition;
        private Quaternion returnViewRotation;
        public bool IsActive => lease != null;

        private void OnEnable() => LocalizationManager.LanguageChanged += RefreshLanguage;
        private void OnDisable() { LocalizationManager.LanguageChanged -= RefreshLanguage; Clear(); }

        public void BeginWeek()
        {
            Clear();
            ApplyTime(0f);
        }

        public void ApplyTime(float seconds)
        {
            if (!isActiveAndEnabled) { Clear(); return; }
            int currentDay = 0;
            for (int i = 1; i < week.timeline.days.Length; i++)
                if (seconds >= week.timeline.days[i].start) currentDay = i;
            bool crossedDay = sampledDay >= 0 && sampledDay != currentDay;
            sampledDay = currentDay;
            int next = -1; float alpha = 0f;
            // V04 already provides black coverage; Monday only holds it and reveals the desk.
            float entryElapsed = seconds - week.timeline.days[0].start;
            if (entryElapsed >= 0f && entryElapsed < blackHoldSeconds + revealSeconds)
            {
                next = 0;
                alpha = entryElapsed < blackHoldSeconds ? 1f :
                    1f - Mathf.SmoothStep(0f, 1f, (entryElapsed - blackHoldSeconds) / revealSeconds);
            }
            for (int i = 1; next < 0 && i < week.timeline.days.Length; i++)
            {
                float difference = seconds - week.timeline.days[i].start;
                if (difference < -fadeToBlackSeconds || difference >= blackHoldSeconds + revealSeconds) continue;
                next = i;
                alpha = difference < 0f ? Mathf.SmoothStep(0f, 1f, (difference + fadeToBlackSeconds) / fadeToBlackSeconds) :
                    difference < blackHoldSeconds ? 1f :
                    1f - Mathf.SmoothStep(0f, 1f, (difference - blackHoldSeconds) / revealSeconds);
                break;
            }
            if (next < 0)
            {
                // A preview / long frame may skip all coverage, or just the rest
                // of a return that already began. Finish either before revealing.
                if (completedViewDay != currentDay) ReturnView(currentDay, blackHoldSeconds);
                Hide();
                return;
            }
            // A long frame may step over the short black hold; mask the actual swap frame.
            if (crossedDay && seconds >= week.timeline.days[next].start) alpha = 1f;
            if (lease == null)
            {
                lease = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Preserve);
                controlGate.ConsumeInput();
            }
            dayIndex = next;
            panel.SetActive(true);
            cover.color = new Color(0f, 0f, 0f, alpha);
            dayLabel.color = new Color(1f, .88f, .65f, alpha);
            dayLabel.text = LocalizationManager.Get(week.timeline.days[dayIndex].key);
            float blackElapsed = seconds - week.timeline.days[next].start;
            if (blackElapsed >= 0f) ReturnView(next, blackElapsed);
        }

        private void ReturnView(int day, float blackElapsed)
        {
            if (!week.ResetDeskForDay(day)) return;
            if (completedViewDay == day) return;
            var pose = week.chapter.seatPose;
            var view = week.viewCamera;
            if (pose == null || view == null || week.opening == null) return;
            if (returnViewDay != day)
            {
                returnViewDay = day;
                returnViewPosition = view.transform.position;
                returnViewRotation = view.transform.rotation;
                week.opening.BeginDeskViewReframe();
                controlGate.ConsumeInput();
            }
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blackElapsed / Mathf.Max(.01f, blackHoldSeconds)));
            week.opening.ReframeDeskViewPose(Vector3.Lerp(returnViewPosition, pose.position, t),
                Quaternion.Slerp(returnViewRotation, week.opening.OpeningDeskRotation, t));
            if (blackElapsed >= blackHoldSeconds) completedViewDay = day;
        }

        private void RefreshLanguage(string language)
        {
            if (IsActive && dayIndex >= 0)
                dayLabel.text = LocalizationManager.Get(week.timeline.days[dayIndex].key);
        }

        public void Clear()
        {
            Hide();
            sampledDay = -1;
            returnViewDay = completedViewDay = -1;
        }

        private void Hide()
        {
            if (panel != null) panel.SetActive(false);
            if (dayLabel != null) dayLabel.text = "";
            dayIndex = -1;
            if (lease == null) return;
            lease.Dispose(); lease = null;
            controlGate.ConsumeInput();
        }
    }
}
