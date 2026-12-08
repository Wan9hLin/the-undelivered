using ImPossible.PostOffice.H3;
using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.S1
{
    /// <summary>Shows the desk's narrative time without owning gameplay, input, or the evening light.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-250)]
    public sealed class S1TimePassage : MonoBehaviour
    {
        public S1OpeningController opening;
        public PostOfficeChapterOneController chapter;
        public Transform hourHand, minuteHand;
        public Light daylight;

        [Header("Clock calibration: twelve o'clock in the hand parent's space")]
        public Vector3 handAxis = Vector3.right;
        public Vector3 hourZeroEuler, minuteZeroEuler;
        public bool negativeIsClockwise = true;

        [Header("Parallel with the existing 1.7 second pre-stamp wait")]
        [Range(.1f, 1.6f)] public float transitionSeconds = 1.2f;
        [Tooltip("Relative solar azimuth at 9:16, 10:48 and 12:03.")]
        public Vector3 daylightYawOffsets = new Vector3(3f, 7f, 11f);
        [Tooltip("Relative solar elevation at 9:16, 10:48 and 12:03.")]
        public Vector3 daylightElevationOffsets = new Vector3(3f, 6.5f, 10f);

        public float DisplayedMinutes { get; private set; } = S1OpeningController.OpeningTimeMinutes;
        public int TargetMinutes { get; private set; } = S1OpeningController.OpeningTimeMinutes;
        public bool IsTransitioning => transitioning;
        public bool OwnsDaylight => ownsDaylight;

        private const int EveningMinutes = 17 * 60 + 47;
        private Quaternion authoredHour, authoredMinute, authoredSun;
        private Quaternion sunFrom, sunTo;
        private float minutesFrom, elapsed;
        private int transitionGeneration;
        private bool captured, transitioning, ownsDaylight;
        private SharedGameSession session;

        private void Awake()
        {
            if (opening == null || hourHand == null || minuteHand == null || daylight == null)
            {
                Debug.LogError("S01 time passage needs the opening, two clock hands and the existing daylight.", this);
                enabled = false;
                return;
            }
            authoredHour = hourHand.localRotation;
            authoredMinute = minuteHand.localRotation;
            authoredSun = daylight.transform.rotation;
            session = SharedGameSession.Ensure();
            captured = true;
        }

        private void OnEnable()
        {
            if (!captured) return;
            opening.RunStarted += ResetOpening;
            opening.DeskTimeChanged += TimeChanged;
            if (chapter != null)
            {
                chapter.PhaseEntered += PhaseEntered;
                chapter.ChapterCancelled += ChapterCancelled;
            }
            session.RunResetting += RunResetting;
            if (chapter != null && chapter.IsActive && chapter.Phase != PostOfficeChapterPhase.S01Opening &&
                chapter.Phase != PostOfficeChapterPhase.S01StandaloneComplete)
                SetEveningClock();
            else
            {
                ResetOpening();
                SetDaytimeInstant(opening.CurrentTimeMinutes);
            }
        }

        private void OnDisable()
        {
            if (!captured) return;
            if (opening != null)
            {
                opening.RunStarted -= ResetOpening;
                opening.DeskTimeChanged -= TimeChanged;
            }
            if (chapter != null)
            {
                chapter.PhaseEntered -= PhaseEntered;
                chapter.ChapterCancelled -= ChapterCancelled;
            }
            if (session != null) session.RunResetting -= RunResetting;
            StopTransition();
            RestoreOwnedDaylight();
            if (hourHand != null) hourHand.localRotation = authoredHour;
            if (minuteHand != null) minuteHand.localRotation = authoredMinute;
        }

        private void Update()
        {
            if (!transitioning) return;
            if (opening == null || !opening.isActiveAndEnabled || session == null ||
                transitionGeneration != session.RunGeneration)
            {
                StopTransition();
                RestoreOwnedDaylight();
                return;
            }
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / Mathf.Clamp(transitionSeconds, .1f, 1.6f));
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            // Unwrapped minutes preserve whole forward turns across hours and noon.
            DisplayedMinutes = Mathf.Lerp(minutesFrom, TargetMinutes, eased);
            ApplyHands();
            if (ownsDaylight && daylight != null)
                daylight.transform.rotation = Quaternion.Slerp(sunFrom, sunTo, eased);
            if (progress >= 1f) transitioning = false;
        }

        private void ResetOpening()
        {
            StopTransition();
            ownsDaylight = true;
            SetDaytimeInstant(S1OpeningController.OpeningTimeMinutes);
        }

        private void TimeChanged(int minutes)
        {
            if (!isActiveAndEnabled || !captured) return;
            if (minutes == S1OpeningController.OpeningTimeMinutes)
            {
                ResetOpening();
                return;
            }
            int cue = CueIndex(minutes);
            if (cue < 0 || !ownsDaylight || (chapter != null && chapter.IsActive &&
                chapter.Phase != PostOfficeChapterPhase.S01Opening)) return;
            minutesFrom = DisplayedMinutes;
            TargetMinutes = minutes;
            sunFrom = daylight.transform.rotation;
            sunTo = SunRotation(cue);
            elapsed = 0f;
            transitionGeneration = session.RunGeneration;
            transitioning = true;
        }

        private void PhaseEntered(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (chapter == null || !chapter.IsCurrent(ticket)) return;
            if (ticket.Phase == PostOfficeChapterPhase.S01Opening)
                ResetOpening();
            else if (ticket.Phase == PostOfficeChapterPhase.S02Evening)
                SetEveningClock();
            else if (ticket.Phase != PostOfficeChapterPhase.S01StandaloneComplete)
            {
                StopTransition();
                ownsDaylight = false;
            }
        }

        private void SetEveningClock()
        {
            StopTransition();
            // Never restore the morning rotation here: S02 may already have set its light.
            ownsDaylight = false;
            DisplayedMinutes = TargetMinutes = EveningMinutes;
            ApplyHands();
        }

        private void SetDaytimeInstant(int minutes)
        {
            DisplayedMinutes = TargetMinutes = minutes;
            ApplyHands();
            if (ownsDaylight && daylight != null) daylight.transform.rotation = SunRotation(CueIndex(minutes));
        }

        private void ApplyHands()
        {
            var axis = handAxis.sqrMagnitude > .0001f ? handAxis.normalized : Vector3.right;
            float sign = negativeIsClockwise ? -1f : 1f;
            if (hourHand != null)
                hourHand.localRotation = Quaternion.AngleAxis(sign * DisplayedMinutes * .5f, axis) * Quaternion.Euler(hourZeroEuler);
            if (minuteHand != null)
                minuteHand.localRotation = Quaternion.AngleAxis(sign * DisplayedMinutes * 6f, axis) * Quaternion.Euler(minuteZeroEuler);
        }

        private static int CueIndex(int minutes)
        {
            for (int i = 0; i < S1RunState.AutomaticCount; i++)
                if (S1OpeningController.GetAutomaticTimeMinutes(i) == minutes) return i;
            return -1;
        }

        private Quaternion SunRotation(int cue)
        {
            if (cue < 0) return authoredSun;
            var turn = Quaternion.AngleAxis(daylightYawOffsets[cue], Vector3.up) * authoredSun;
            var axis = Vector3.Cross(Vector3.up, turn * Vector3.forward);
            if (axis.sqrMagnitude < .0001f) axis = turn * Vector3.right;
            return Quaternion.AngleAxis(daylightElevationOffsets[cue], axis.normalized) * turn;
        }

        private void StopTransition() { transitioning = false; elapsed = 0f; }
        private void RestoreOwnedDaylight()
        {
            if (ownsDaylight && daylight != null) daylight.transform.rotation = authoredSun;
            ownsDaylight = false;
        }
        private void RunResetting() { StopTransition(); RestoreOwnedDaylight(); }
        private void ChapterCancelled(int generation) { StopTransition(); RestoreOwnedDaylight(); }
    }
}
