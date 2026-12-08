using System.Collections.Generic;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Owns the clock, phone, weather and doorway cues driven by chapter state.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class PostOfficeChapterOneAudio : MonoBehaviour
    {
        public PostOfficeChapterOneController chapter;
        public S1TimePassage timePassage;
        public PostOfficeS02PhoneMessage stayPhone;
        public PostOfficeS04PhoneMessage fridayPhone;
        public PostOfficeWeekController week;
        public SharedAudioRouter router;

        [Header("Dedicated sources on the existing H1 buses")]
        public AudioSource clockSource, stayVibrationSource, fridayVibrationSource, pickupSource, rainSource;
        public AudioClip clockHands, phoneVibration, phonePickup, rainThunder;

        [Header("Playback levels (source recordings and mixer assets stay unchanged)")]
        [Range(0f, 1f)] public float clockVolume = .65f;
        [Range(0f, 1f)] public float vibrationVolume = .7f;
        [Range(0f, 1f)] public float pickupVolume = .9f;
        [Range(0f, 1f)] public float rainVolume = 1f;
        [Range(0f, 1f)] public float doorwayStreetVolume = .15f;
        [Tooltip("Skip the quiet rain lead so the thunder aligns with the existing Wednesday camera cue.")]
        [Min(0f)] public float rainStartOffsetSeconds = .8f;

        private readonly HashSet<AudioSource> pausedSources = new HashSet<AudioSource>();
        private SharedGameSession session;
        private AudioSource[] sources;
        private AudioSource doorwayStreetSource;
        private bool rainPlayed;
        private int generation;

        private void Awake()
        {
            sources = new[] { clockSource, stayVibrationSource, fridayVibrationSource, pickupSource, rainSource };
            if (chapter == null || timePassage == null || stayPhone == null || fridayPhone == null ||
                week == null || router == null || !router.IsConfigured || clockHands == null ||
                phoneVibration == null || phonePickup == null || rainThunder == null ||
                System.Array.Exists(sources, source => source == null))
            {
                Debug.LogError("Chapter-one sounds need the existing clock, phones, week, mixer and five dedicated sources. Run Configure delivered clock phone and rain sounds.", this);
                enabled = false;
                return;
            }
            Configure(clockSource, SharedAudioBus.SFX, true);
            Configure(stayVibrationSource, SharedAudioBus.SFX, true);
            Configure(fridayVibrationSource, SharedAudioBus.SFX, true);
            Configure(pickupSource, SharedAudioBus.SFX, false);
            Configure(rainSource, SharedAudioBus.AMBIENT, true);
            ConfigureDoorwayStreet();
            foreach (var clip in new[] { clockHands, phoneVibration, phonePickup, rainThunder })
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            session = SharedGameSession.Ensure();
            generation = session.RunGeneration;
        }

        private void Configure(AudioSource source, SharedAudioBus bus, bool loop)
        {
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = router.Group(bus);
        }

        private void ConfigureDoorwayStreet()
        {
            var door = chapter.doorApproach;
            if (door == null) return;
            var clip = Resources.Load<AudioClip>("Sounds/PostOffice_S02_HallStreet");
            if (clip == null) return;

            var emitter = new GameObject("S02 Doorway Street Ambience");
            emitter.transform.SetParent(transform, false);
            Vector3 toDoor = chapter.seatPose != null ? door.position - chapter.seatPose.position : -door.forward;
            toDoor.y = 0f;
            emitter.transform.position = door.position + toDoor.normalized * .75f + Vector3.up * 1.3f;

            doorwayStreetSource = emitter.AddComponent<AudioSource>();
            Configure(doorwayStreetSource, SharedAudioBus.AMBIENT, true);
            doorwayStreetSource.clip = clip;
            doorwayStreetSource.spatialBlend = 1f;
            doorwayStreetSource.dopplerLevel = 0f;
            doorwayStreetSource.minDistance = 1.25f;
            doorwayStreetSource.maxDistance = 14f;
            doorwayStreetSource.volume = 0f;
        }

        private void OnEnable()
        {
            if (session == null) return;
            chapter.PhaseEntered += PhaseEntered;
            chapter.ChapterCancelled += ChapterCancelled;
            session.RunResetting += StopAll;
            stayPhone.PickedUp += StayPickedUp;
            fridayPhone.PickedUp += FridayPickedUp;
        }

        private void OnDisable()
        {
            if (chapter != null)
            {
                chapter.PhaseEntered -= PhaseEntered;
                chapter.ChapterCancelled -= ChapterCancelled;
            }
            if (session != null) session.RunResetting -= StopAll;
            if (stayPhone != null) stayPhone.PickedUp -= StayPickedUp;
            if (fridayPhone != null) fridayPhone.PickedUp -= FridayPickedUp;
            StopAll();
        }

        private void OnDestroy()
        {
            if (doorwayStreetSource != null) Destroy(doorwayStreetSource.gameObject);
        }

        private void PhaseEntered(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            StopAll();
            generation = session.RunGeneration;
        }

        private void ChapterCancelled(int unusedGeneration) => StopAll();

        private bool CurrentPhase(PostOfficeChapterPhase phase) =>
            chapter != null && chapter.IsActive && chapter.Phase == phase;

        private void StayPickedUp()
        {
            StopSource(stayVibrationSource);
            if (CurrentPhase(PostOfficeChapterPhase.S02Stay)) PlayPickup();
        }

        private void FridayPickedUp()
        {
            StopSource(fridayVibrationSource);
            if (week.IsCurrentWeek && !week.Closing) PlayPickup();
        }

        private void PlayPickup()
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0f) return;
            StopSource(pickupSource);
            pickupSource.clip = phonePickup;
            pickupSource.volume = Mathf.Clamp01(pickupVolume);
            pickupSource.Play();
        }

        private void LateUpdate()
        {
            if (session == null) return;
            if (generation != session.RunGeneration)
            {
                StopAll();
                generation = session.RunGeneration;
            }
            bool opening = CurrentPhase(PostOfficeChapterPhase.S01Opening);
            bool choice = CurrentPhase(PostOfficeChapterPhase.Choice);
            bool stay = CurrentPhase(PostOfficeChapterPhase.S02Stay);
            bool workingWeek = week.IsCurrentWeek && !week.Closing;
            if (!opening && !choice && !stay && !workingWeek)
            {
                StopAll();
                return;
            }

            if (doorwayStreetSource != null)
            {
                float gain = Mathf.MoveTowards(doorwayStreetSource.volume, doorwayStreetVolume,
                    Time.deltaTime * doorwayStreetVolume / .3f);
                SyncLoop(doorwayStreetSource, doorwayStreetSource.clip, choice, gain);
            }

            SyncLoop(clockSource, clockHands, opening && timePassage.isActiveAndEnabled &&
                timePassage.IsTransitioning, clockVolume);
            SyncLoop(stayVibrationSource, phoneVibration, stay && stayPhone.IsVibrating, vibrationVolume);
            SyncLoop(fridayVibrationSource, phoneVibration, workingWeek && fridayPhone.IsVibrating, vibrationVolume);

            bool wednesday = workingWeek && week.timeline.days[2].Contains(week.Elapsed);
            if (!wednesday)
            {
                StopSource(rainSource);
                rainPlayed = false;
            }
            else if (!rainPlayed && Time.timeScale > 0f)
            {
                rainPlayed = true;
                float position = Mathf.Repeat(Mathf.Max(0f, rainStartOffsetSeconds) +
                    Mathf.Max(0f, week.Elapsed - week.timeline.days[2].start), rainThunder.length);
                rainSource.clip = rainThunder;
                rainSource.volume = Mathf.Clamp01(rainVolume);
                rainSource.time = position;
                rainSource.Play();
            }
            SyncPause(pickupSource);
            SyncPause(rainSource);
        }

        private void SyncLoop(AudioSource source, AudioClip clip, bool wanted, float volume)
        {
            if (!wanted)
            {
                StopSource(source);
                return;
            }
            if (source.clip != clip)
            {
                StopSource(source);
                source.clip = clip;
            }
            source.volume = Mathf.Clamp01(volume);
            if (Time.timeScale <= 0f) SyncPause(source);
            else if (pausedSources.Remove(source)) source.UnPause();
            else if (!source.isPlaying) source.Play();
        }

        private void SyncPause(AudioSource source)
        {
            if (source == null) return;
            if (Time.timeScale <= 0f)
            {
                if (source.isPlaying) { source.Pause(); pausedSources.Add(source); }
            }
            else if (pausedSources.Remove(source)) source.UnPause();
        }

        private void StopSource(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            pausedSources.Remove(source);
        }

        public void StopAll()
        {
            if (sources != null) foreach (var source in sources) StopSource(source);
            if (doorwayStreetSource != null)
            {
                StopSource(doorwayStreetSource);
                doorwayStreetSource.volume = 0f;
            }
            pausedSources.Clear();
            rainPlayed = false;
        }
    }
}
