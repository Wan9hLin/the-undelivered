using System;
using ImPossible.PostOffice.S1;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Samples editable bone loops and routes against the existing S04 clock.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeWeekCoworkers : MonoBehaviour
    {
        [Serializable]
        public sealed class Actor
        {
            public Transform root;
            public Animation animation;
            public AnimationClip conversation, walk;
            public Transform[] exitRoute = Array.Empty<Transform>();
            [Min(.1f)] public float strideMetres = .99f;
            [NonSerialized] public Vector3 homePosition;
            [NonSerialized] public Quaternion homeRotation;
            [NonSerialized] public float routeLength;
            internal bool walking;
            internal float walkDistance;
            public bool IsWalking => walking;
            public float WalkDistance => walkDistance;
        }

        public PostOfficeWeekController week;
        public PostOfficeAmbientWorkers seatedWorkers;
        public PostOfficeDoorPresentation door;
        public Actor[] actors = Array.Empty<Actor>();
        [Min(.1f)] public float doorSeconds = .45f;
        [Min(.1f)] public float tuesdayWalkSeconds = 2.1f;
        [Min(0f)] public float tuesdayDepartureGap = .85f;
        public float TuesdayConversationStartAt => week.timeline.days[1].start;
        public float TuesdayExitAt => week.timeline.Event("TUE").end + tuesdayWalkSeconds + tuesdayDepartureGap;
        private Vector3 leafPosition, knobPosition;
        private Quaternion leafRotation, knobRotation;
        private bool collisionEnabled, captured, ownsDoor, active;
        public bool IsActive => active;
        public int PresentationSerial { get; private set; }
        public float SampledWeekTime { get; private set; }
        public float DoorOpenAmount { get; private set; }
        public bool IsTuesday { get; private set; }
        public bool IsConversationActive { get; private set; }
        public bool IsSeatedWorkday(float seconds) => seconds < week.timeline.days[1].start ||
            seconds >= week.timeline.days[2].start && seconds < week.timeline.days[4].start;

        private void Awake() => Capture();
        private void OnDisable() => ResetPresentation();

        private bool Capture()
        {
            if (captured) return true;
            if (week == null || seatedWorkers == null || door == null || door.leaf == null ||
                door.knob == null || door.hinge == null || door.closedDoorCollision == null || actors.Length != 2) return false;
            foreach (var actor in actors)
            {
                if (actor.root == null || actor.animation == null || actor.conversation == null ||
                    actor.walk == null || actor.exitRoute == null || actor.exitRoute.Length < 2) return false;
                foreach (var point in actor.exitRoute) if (point == null) return false;
                actor.homePosition = actor.root.position; actor.homeRotation = actor.root.rotation;
                actor.routeLength = 0f;
                for (int i = 1; i < actor.exitRoute.Length; i++)
                    actor.routeLength += Vector3.Distance(actor.exitRoute[i - 1].position, actor.exitRoute[i].position);
                actor.animation.playAutomatically = false;
                actor.animation.cullingType = AnimationCullingType.AlwaysAnimate;
                actor.animation.AddClip(actor.conversation, "Conversation");
                actor.animation.AddClip(actor.walk, "Walk");
                actor.animation.Stop();
            }
            captured = true;
            return true;
        }

        public void BeginWeek()
        {
            if (!isActiveAndEnabled) return;
            if (!Capture())
            { Debug.LogError("S04 coworkers need both rigs, clips, exit routes, seated workers and door.", this); return; }
            door.Restore();
            leafPosition = door.leaf.position; leafRotation = door.leaf.rotation;
            knobPosition = door.knob.position; knobRotation = door.knob.rotation;
            collisionEnabled = door.closedDoorCollision.enabled;
            ownsDoor = active = true;
            PresentationSerial++;
            ApplyTime(0f);
        }

        public void ApplyTime(float seconds)
        {
            if (!active) return;
            seatedWorkers.SetWeekWorking(IsSeatedWorkday(seconds));
            var conversation = week.timeline.Event("TUE");
            var friday = week.timeline.Event("FRI");
            bool tuesday = seconds >= TuesdayConversationStartAt && seconds < week.timeline.days[2].start;
            SampledWeekTime = seconds;
            IsTuesday = tuesday;
            IsConversationActive = tuesday && seconds < conversation.end;
            bool leavingFriday = friday.Contains(seconds);
            for (int i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                actor.walking = false; actor.walkDistance = 0f;
                if (!tuesday && !leavingFriday) { Hide(actor); continue; }
                float depart = tuesday ? conversation.end + i * tuesdayDepartureGap : friday.start + i * 1.3f;
                float duration = tuesday ? tuesdayWalkSeconds : (i == 0 ? 3.3f : 3.5f);
                if (seconds >= depart + duration) { Hide(actor); continue; }
                actor.root.gameObject.SetActive(true);
                if (seconds < depart)
                {
                    actor.root.position = actor.exitRoute[0].position;
                    Vector3 towardPartner = actors[1 - i].exitRoute[0].position - actor.root.position;
                    towardPartner.y = 0f;
                    actor.root.rotation = Quaternion.LookRotation(towardPartner, Vector3.up);
                    // Start talking under the Tuesday cover, before the camera leaves the desk.
                    float start = tuesday ? TuesdayConversationStartAt : conversation.start;
                    Sample(actor, "Conversation", seconds - start + i * .73f);
                }
                else
                {
                    float distance = actor.routeLength * Mathf.Clamp01((seconds - depart) / duration);
                    actor.walking = true; actor.walkDistance = distance;
                    RoutePose(actor, distance, out var position, out var direction);
                    actor.root.SetPositionAndRotation(position, Quaternion.LookRotation(direction, Vector3.up));
                    Sample(actor, "Walk", distance / Mathf.Max(.1f, actor.strideMetres) * actor.walk.length);
                }
            }
            float opening = 0f;
            if (tuesday && seconds >= conversation.end)
                opening = seconds < TuesdayExitAt ?
                    Mathf.SmoothStep(0f, 1f, (seconds - conversation.end) / Mathf.Max(.1f, doorSeconds)) :
                    1f - Mathf.SmoothStep(0f, 1f, (seconds - TuesdayExitAt) / Mathf.Max(.1f, doorSeconds));
            else if (seconds >= friday.start && seconds < friday.end)
                opening = Mathf.SmoothStep(0f, 1f, (seconds - friday.start) / Mathf.Max(.1f, doorSeconds));
            else if (seconds >= friday.end && seconds < friday.end + doorSeconds)
                opening = 1f - Mathf.SmoothStep(0f, 1f, (seconds - friday.end) / Mathf.Max(.1f, doorSeconds));
            ApplyDoor(opening);
        }

        private static void Sample(Actor actor, string clip, float seconds)
        {
            var other = actor.animation[clip == "Walk" ? "Conversation" : "Walk"];
            other.enabled = false;
            var state = actor.animation[clip];
            state.wrapMode = WrapMode.Loop; state.speed = 0f;
            state.time = Mathf.Repeat(Mathf.Max(0f, seconds), state.length);
            state.weight = 1f; state.enabled = true;
            actor.animation.Sample();
        }

        private static void Hide(Actor actor)
        { actor.walking = false; actor.walkDistance = 0f; actor.animation.Stop(); actor.root.gameObject.SetActive(false); }

        public static void RoutePose(Actor actor, float distance, out Vector3 position, out Vector3 direction)
        {
            distance = Mathf.Clamp(distance, 0f, actor.routeLength);
            var points = actor.exitRoute;
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 segment = points[i].position - points[i - 1].position;
                float length = segment.magnitude;
                if (distance > length && i < points.Length - 1) { distance -= length; continue; }
                direction = segment; direction.y = 0f;
                if (direction.sqrMagnitude < .00001f) direction = Vector3.forward;
                else direction.Normalize();
                position = Vector3.Lerp(points[i - 1].position, points[i].position,
                    length <= .00001f ? 0f : distance / length);
                return;
            }
            position = points[points.Length - 1].position; direction = Vector3.forward;
        }

        private void ApplyDoor(float fraction)
        {
            if (!ownsDoor) return;
            DoorOpenAmount = Mathf.Clamp01(fraction);
            var turn = Quaternion.AngleAxis(door.openDegrees * Mathf.Clamp01(fraction), Vector3.up);
            door.leaf.SetPositionAndRotation(door.hinge.position + turn * (leafPosition - door.hinge.position), turn * leafRotation);
            door.knob.SetPositionAndRotation(door.hinge.position + turn * (knobPosition - door.hinge.position), turn * knobRotation);
            door.closedDoorCollision.enabled = collisionEnabled && fraction <= .001f;
        }

        public void ResetPresentation()
        {
            active = false;
            IsTuesday = IsConversationActive = false;
            DoorOpenAmount = SampledWeekTime = 0f;
            if (seatedWorkers != null) seatedWorkers.SetWeekWorking(false);
            if (captured)
                foreach (var actor in actors)
                {
                    if (actor.root == null) continue;
                    actor.walking = false; actor.walkDistance = 0f;
                    actor.animation.Stop(); actor.root.gameObject.SetActive(false);
                    actor.root.SetPositionAndRotation(actor.homePosition, actor.homeRotation);
                }
            if (ownsDoor) door.Restore();
            ownsDoor = false;
        }
    }
}
