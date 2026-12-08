using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Samples the S04 clock; never advances it or records player observation choices.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class PostOfficeWeekCameraDirector : MonoBehaviour
    {
        public PostOfficeWeekController week;
        public PlayerControlGate controlGate;
        [Min(.1f)] public float turnSeconds = 1.2f;
        [Min(0f)] public float deskHoldAfterReveal = .6f;
        [Min(0f)] public float thunderDelay = 2.2f;
        [Tooltip("Return after the door has begun opening, without waiting for the actors to leave.")]
        [Min(0f)] public float exitLookHold = .2f;
        [Min(0f)] public float windowHoldSeconds = 1.5f;
        public float coworkerEyeHeight = 1.4f;
        public Vector2 searchYaw = new Vector2(-18f, 18f);
        private PlayerControlGate.Lease lookLease;
        public bool IsActive => lookLease != null;
        public float ThunderAt => week.timeline.days[2].start + thunderDelay;
        public float TuesdayReturnAt => week.timeline.Event("TUE").end + exitLookHold;
        public float WindowReturnAt => ThunderAt + turnSeconds + windowHoldSeconds;
        public float ThursdayReturnAt => week.timeline.Event("THU").start + 4.25f;
        private float TuesdayTurnAt => week.timeline.days[1].start +
            (week.dayTransition != null ? week.dayTransition.blackHoldSeconds + week.dayTransition.revealSeconds : 1.4f) +
            deskHoldAfterReveal;

        /// <summary>Called by the week before the desk's Update/coroutines advance this frame.</summary>
        public void ApplyWorkPause(float seconds)
        {
            bool away = seconds >= TuesdayTurnAt && seconds < TuesdayReturnAt ||
                seconds >= ThunderAt && seconds < WindowReturnAt ||
                seconds >= week.timeline.Event("THU").start && seconds < ThursdayReturnAt;
            week.opening.SetAutomaticWorkPausedByView(IsActive && away);
        }

        public void BeginWeek()
        {
            Clear();
            if (!isActiveAndEnabled || week == null || controlGate == null) return;
            lookLease = controlGate.Acquire(ControlChannels.Look, SharedCursorPolicy.Preserve);
            controlGate.ConsumeInput();
        }

        private void LateUpdate()
        {
            if (!IsActive) return;
            if (!week.IsCurrentWeek) { Clear(); return; }
            if (Time.timeScale <= 0f || week.Closing || week.dayTransition != null && week.dayTransition.IsActive ||
                controlGate.HasBlockingOwnerExcept(lookLease, ControlChannels.Look)) return;
            week.opening.ReframeDeskViewPose(week.chapter.seatPose.position, RotationAt(week.Elapsed));
        }

        public Quaternion RotationAt(float seconds)
        {
            Quaternion desk = week.opening.OpeningDeskRotation;
            var days = week.timeline.days;
            if (seconds >= days[1].start && seconds < days[2].start)
            {
                Vector3 target = week.staffAim.position;
                if (week.coworkers != null && week.coworkers.actors.Length == 2)
                    target = (week.coworkers.actors[0].exitRoute[0].position +
                        week.coworkers.actors[1].exitRoute[0].position) * .5f + Vector3.up * coworkerEyeHeight;
                Quaternion conversation = Toward(target);
                return seconds < TuesdayReturnAt ? Blend(desk, conversation, seconds - TuesdayTurnAt, turnSeconds) :
                    Blend(conversation, desk, seconds - TuesdayReturnAt, turnSeconds);
            }
            if (seconds >= days[2].start && seconds < days[3].start)
            {
                var window = Toward(week.windowAim.position);
                return seconds < WindowReturnAt ? Blend(desk, window, seconds - ThunderAt, turnSeconds) :
                    Blend(window, desk, seconds - WindowReturnAt, turnSeconds);
            }
            if (seconds >= days[3].start && seconds < days[4].start)
            {
                float local = seconds - week.timeline.Event("THU").start;
                var raised = Quaternion.LookRotation(Vector3.ProjectOnPlane(desk * Vector3.forward, Vector3.up), Vector3.up);
                var corridor = Toward(week.corridorAim.position);
                var left = Quaternion.AngleAxis(searchYaw.x, Vector3.up) * corridor;
                var right = Quaternion.AngleAxis(searchYaw.y, Vector3.up) * corridor;
                if (local < .8f) return Blend(desk, raised, local, .8f);
                if (local < 2.05f) return Blend(raised, left, local - .8f, 1.25f);
                if (local < 2.5f) return left;
                if (local < 3.8f) return Blend(left, right, local - 2.5f, 1.3f);
                if (local < 4.25f) return right;
                return Blend(right, desk, local - 4.25f, turnSeconds);
            }
            return desk;
        }

        private Quaternion Toward(Vector3 target)
        {
            var direction = target - week.chapter.seatPose.position;
            return direction.sqrMagnitude > .001f ? Quaternion.LookRotation(direction, Vector3.up) : week.opening.OpeningDeskRotation;
        }

        private static Quaternion Blend(Quaternion from, Quaternion to, float seconds, float duration) =>
            Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(seconds / Mathf.Max(.1f, duration))));

        private void OnDisable() => Clear();
        public void Clear()
        {
            if (week != null && week.opening != null) week.opening.SetAutomaticWorkPausedByView(false);
            if (lookLease == null) return;
            lookLease.Dispose(); lookLease = null;
            controlGate?.ConsumeInput();
        }
    }
}
