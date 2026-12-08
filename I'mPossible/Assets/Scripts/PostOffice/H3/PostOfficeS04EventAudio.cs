using System.Collections.Generic;
using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Tuesday's real sampled actors and door drive only these four dedicated sources.</summary>
    [DefaultExecutionOrder(250)]
    [DisallowMultipleComponent]
    public sealed class PostOfficeS04EventAudio : MonoBehaviour
    {
        public PostOfficeWeekController week;
        public PostOfficeWeekCoworkers coworkers;
        public SharedAudioRouter router;
        public AudioSource conversationSource, actorASource, actorBSource, doorSource;
        public AudioClip conversation, stepA, stepB, doorOpen, doorClose;
        [Range(0f, 1f)] public float conversationVolume = .6f, stepVolume = 1f, doorVolume = .95f;
        [Min(.01f)] public float conversationFadeSeconds = .18f;
        [Tooltip("Time from CloseDoor's start to its main contact, not an added door delay.")]
        [Min(0f)] public float closeContactLeadSeconds = .35f;

        private readonly HashSet<AudioSource> paused = new HashSet<AudioSource>();
        private readonly int[] lastStep = { -1, -1 };
        private readonly int[] stepCount = { 0, 0 };
        private readonly bool[] wasWalking = { false, false };
        private bool sampled, opened, closed, configured;
        private int serial = -1, conversationStarts, openCount, closeCount;
        private float previousTime, previousDoor;
        private WeekGame reviewWeek;
        private float reviewSpeechGain = 1f;

        public void SetReviewWeek(WeekGame owner)
        {
            if (reviewWeek == owner) return;
            StopAll();
            sampled = false;
            reviewSpeechGain = 1f;
            reviewWeek = owner;
        }

        public void ClearReviewWeek(WeekGame owner)
        {
            if (reviewWeek == owner) SetReviewWeek(null);
        }

        public int ConversationStarts => conversationStarts;
        public int ActorASteps => stepCount[0];
        public int ActorBSteps => stepCount[1];
        public int DoorOpens => openCount;
        public int DoorCloses => closeCount;
        public bool HasConversationRecording => conversation != null;

        private void Awake()
        {
            configured = week != null && coworkers != null && router != null && router.IsConfigured &&
                conversationSource != null && actorASource != null && actorBSource != null && doorSource != null &&
                stepA != null && stepB != null && doorOpen != null && doorClose != null && coworkers.actors.Length == 2;
            if (!configured)
            {
                Debug.LogError("S04 event sounds need the original coworkers and four dedicated routed sources. Run Configure S04 Tuesday event sounds.", this);
                enabled = false;
                return;
            }
            Configure(conversationSource, SharedAudioBus.AMBIENT, true);
            Configure(actorASource, SharedAudioBus.SFX, false);
            Configure(actorBSource, SharedAudioBus.SFX, false);
            Configure(doorSource, SharedAudioBus.SFX, false);
            foreach (var clip in new[] { conversation, stepA, stepB, doorOpen, doorClose })
                if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        private void Configure(AudioSource source, SharedAudioBus bus, bool loop)
        {
            source.playOnAwake = false; source.loop = loop;
            source.spatialBlend = 1f; source.dopplerLevel = 0f;
            source.outputAudioMixerGroup = router.Group(bus);
        }

        private void LateUpdate()
        {
            if (!configured) return;
            bool weekActive = reviewWeek != null ? reviewWeek.OriginalPresentationActive : week.IsCurrentWeek && !week.Closing;
            if (!weekActive || !coworkers.isActiveAndEnabled || !coworkers.IsActive)
            {
                StopAll(); sampled = false;
                return;
            }
            if (Time.timeScale <= 0f)
            {
                foreach (var source in Sources())
                    if (source.isPlaying) { source.Pause(); paused.Add(source); }
                return;
            }
            foreach (var source in Sources())
                if (paused.Remove(source)) source.UnPause();

            float time = coworkers.SampledWeekTime;
            bool newWeek = serial != coworkers.PresentationSerial;
            if (!sampled || newWeek || time < previousTime || time - previousTime > .5f)
            {
                StopAll();
                serial = coworkers.PresentationSerial;
                if (newWeek) { conversationStarts = openCount = closeCount = 0; stepCount[0] = stepCount[1] = 0; }
                CaptureCurrentSample(time);
                SyncConversation(time);
                return; // Establish a baseline, never replay past feet or door transitions.
            }

            if (!coworkers.IsTuesday) StopAll();
            else
            {
                SyncConversation(time);
                SyncSteps(0, actorASource);
                SyncSteps(1, actorBSource);
                doorSource.transform.position = coworkers.door.knob.position;
                float amount = coworkers.DoorOpenAmount;
                if (!opened && previousDoor <= .001f && amount > .001f)
                { opened = true; openCount++; Play(doorSource, doorOpen, doorVolume); }
                float delay = Mathf.Max(0f, coworkers.doorSeconds - closeContactLeadSeconds);
                float fraction = 1f - Mathf.SmoothStep(0f, 1f, delay / Mathf.Max(.1f, coworkers.doorSeconds));
                if (opened && !closed && previousDoor > amount && amount <= fraction)
                { closed = true; closeCount++; Play(doorSource, doorClose, doorVolume); }
            }
            previousTime = time; previousDoor = coworkers.DoorOpenAmount;
        }

        private void CaptureCurrentSample(float time)
        {
            sampled = true; previousTime = time; previousDoor = coworkers.DoorOpenAmount;
            float depart = week.timeline.Event("TUE").end;
            opened = time >= depart;
            float delay = Mathf.Max(0f, coworkers.doorSeconds - closeContactLeadSeconds);
            closed = time >= coworkers.TuesdayExitAt + delay;
            for (int i = 0; i < 2; i++)
            {
                var actor = coworkers.actors[i];
                wasWalking[i] = coworkers.IsTuesday && actor.IsWalking;
                lastStep[i] = wasWalking[i] ? StepIndex(actor) : -1;
            }
        }

        private void SyncConversation(float time)
        {
            if (!coworkers.IsTuesday || !coworkers.IsConversationActive || conversation == null)
            { Stop(conversationSource); return; }
            var first = coworkers.actors[0].root;
            var second = coworkers.actors[1].root;
            conversationSource.transform.position = (first.position + second.position) * .5f + Vector3.up * 1.35f;
            var window = week.timeline.Event("TUE");
            float start = coworkers.TuesdayConversationStartAt;
            float fade = Mathf.Min(Mathf.Clamp01((time - start) / conversationFadeSeconds),
                Mathf.Clamp01((window.end - time) / conversationFadeSeconds));
            float voiceGain = reviewWeek != null && reviewWeek.AuthoredVoicePlaying ? .18f : 1f;
            reviewSpeechGain = Mathf.MoveTowards(reviewSpeechGain, voiceGain, Time.deltaTime / .18f);
            conversationSource.volume = Mathf.Clamp01(conversationVolume) * Mathf.SmoothStep(0f, 1f, fade) * reviewSpeechGain;
            if (!conversationSource.isPlaying)
            {
                conversationSource.clip = conversation;
                conversationSource.time = Mathf.Repeat(Mathf.Max(0f, time - start), conversation.length);
                conversationSource.Play(); conversationStarts++;
            }
        }

        private static int StepIndex(PostOfficeWeekCoworkers.Actor actor) =>
            Mathf.FloorToInt(actor.WalkDistance / Mathf.Max(.05f, actor.strideMetres * .5f));

        private void SyncSteps(int index, AudioSource source)
        {
            var actor = coworkers.actors[index];
            if (!actor.IsWalking || !actor.root.gameObject.activeInHierarchy)
            {
                Stop(source); lastStep[index] = -1; wasWalking[index] = false;
                return;
            }
            source.transform.position = actor.root.position + Vector3.up * .12f;
            int step = StepIndex(actor);
            if (step != lastStep[index])
            {
                // A newly enabled observer in the middle of a route does not invent a landing.
                if (wasWalking[index] || actor.WalkDistance < actor.strideMetres * .375f)
                {
                    Play(source, ((step + index) & 1) == 0 ? stepA : stepB, stepVolume);
                    stepCount[index]++;
                }
                lastStep[index] = step;
            }
            wasWalking[index] = true;
        }

        private void Play(AudioSource source, AudioClip clip, float volume)
        {
            paused.Remove(source); source.Stop();
            source.clip = clip; source.volume = Mathf.Clamp01(volume); source.Play();
        }

        private IEnumerable<AudioSource> Sources()
        {
            yield return conversationSource; yield return actorASource;
            yield return actorBSource; yield return doorSource;
        }

        private void Stop(AudioSource source)
        {
            if (source == null) return;
            // The pause menu can have paused this source before our own update.
            // isPlaying is then false, but Stop must still discard that suspended voice.
            source.Stop();
            paused.Remove(source);
        }

        private void StopAll() { foreach (var source in Sources()) Stop(source); }
        private void OnDisable() { StopAll(); sampled = false; }
    }
}
