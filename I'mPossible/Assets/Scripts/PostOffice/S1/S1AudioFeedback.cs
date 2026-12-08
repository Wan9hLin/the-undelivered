using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.S1
{
    public enum S1AudioCue
    {
        LetterPickup, LetterFlip, LetterDrop, StampImpact, StampWrong, BasketDrop,
        ChairRise, ChairSit, PhoneSetDown
    }

    /// <summary>Owns only the three office audio sources; gameplay calls at actual motion boundaries.</summary>
    [DisallowMultipleComponent]
    public sealed class S1AudioFeedback : MonoBehaviour
    {
        [Header("Dedicated sources and existing H1 buses")]
        public SharedAudioRouter router;
        public AudioSource roomSource;
        public AudioSource footstepSource;
        public AudioSource interactionSource;

        [Header("Sound Designer clips")]
        public AudioClip officeRoom;
        public AudioClip distantFootsteps;
        public AudioClip letterPickup;
        public AudioClip letterFlip;
        public AudioClip letterDrop;
        public AudioClip stampImpact;
        public AudioClip stampWrong;
        public AudioClip basketDrop;

        [Header("Per-clip levels")]
        [Range(0f, 1f)] public float roomVolume = 0.5f;
        [Range(0f, 1f)] public float footstepVolume = 0.65f;
        [Range(0f, 1f)] public float pickupVolume = 0.8f;
        [Range(0f, 1f)] public float flipVolume = 1f;
        [Range(0f, 1f)] public float dropVolume = 1f;
        [Range(0f, 1f)] public float impactVolume = 0.8f;
        [Range(0f, 1f)] public float wrongVolume = 0.9f;
        [Range(0f, 1f)] public float basketVolume = 0.6f;
        [Range(0f, 1f)] public float chairRiseVolume = 0.32f;
        [Range(0f, 1f)] public float chairSitVolume = 0.29f;
        [Range(0f, 1f)] public float phoneSetDownVolume = 0.36f;

        [Header("S01 ambient timing")]
        [Min(1f)] public float footstepMinInterval = 14f;
        [Min(1f)] public float footstepMaxInterval = 26f;
        [Min(0.05f)] public float roomFadeSeconds = 0.4f;

        private AudioClip chairRise, chairSit, phoneSetDown;
        private bool officeActive;
        private bool footstepsAllowed;
        private bool videoPaused;
        private float roomVolumeMultiplier = 1f;
        private float footstepCountdown;
        private bool configurationWarningShown;
        private readonly System.Random intervalRandom = new System.Random();

        private void Awake()
        {
            if (!ConfigureSources()) return;
            chairRise = Resources.Load<AudioClip>("Sounds/PostOffice_Chair_Rise");
            chairSit = Resources.Load<AudioClip>("Sounds/PostOffice_Chair_Sit");
            phoneSetDown = Resources.Load<AudioClip>("Sounds/PostOffice_Phone_SetDown");
            // The supplied importers do not preload. Warm short cues before V00 ends
            // so their first use does not request a load at the animation's contact.
            foreach (var clip in new[] { officeRoom, distantFootsteps, letterPickup, letterFlip,
                letterDrop, stampImpact, stampWrong, basketDrop, chairRise, chairSit, phoneSetDown })
                if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        private bool ConfigureSources()
        {
            if (router == null || !router.IsConfigured || roomSource == null ||
                footstepSource == null || interactionSource == null)
            {
                if (!configurationWarningShown)
                    Debug.LogWarning("S01 audio needs its three dedicated sources and H1 Mixer buses. Run the PostOffice S01 audio setup.", this);
                configurationWarningShown = true;
                return false;
            }
            Configure(roomSource, SharedAudioBus.AMBIENT, true);
            Configure(footstepSource, SharedAudioBus.AMBIENT, false);
            Configure(interactionSource, SharedAudioBus.SFX, false);
            interactionSource.volume = 1f;
            footstepSource.volume = 1f;
            return true;
        }

        private void Configure(AudioSource source, SharedAudioBus bus, bool loop)
        {
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = router.Group(bus);
        }

        /// <returns>The clip duration, or zero when no cue starts.</returns>
        public float Play(S1AudioCue cue)
        {
            if (videoPaused || !isActiveAndEnabled || !ConfigureSources()) return 0f;
            AudioClip clip;
            float level;
            switch (cue)
            {
                case S1AudioCue.LetterPickup: clip = letterPickup; level = pickupVolume; break;
                case S1AudioCue.LetterFlip: clip = letterFlip; level = flipVolume; break;
                case S1AudioCue.LetterDrop: clip = letterDrop; level = dropVolume; break;
                case S1AudioCue.StampImpact: clip = stampImpact; level = impactVolume; break;
                case S1AudioCue.StampWrong: clip = stampWrong; level = wrongVolume; break;
                case S1AudioCue.ChairRise: clip = chairRise; level = chairRiseVolume; break;
                case S1AudioCue.ChairSit: clip = chairSit; level = chairSitVolume; break;
                case S1AudioCue.PhoneSetDown: clip = phoneSetDown; level = phoneSetDownVolume; break;
                default: clip = basketDrop; level = basketVolume; break;
            }
            if (clip == null) return 0f;
            interactionSource.PlayOneShot(clip, Mathf.Clamp01(level));
            return clip.length;
        }

        public void SetOfficeActive(bool active)
        {
            if (!isActiveAndEnabled || !ConfigureSources() || officeActive == active) return;
            officeActive = active;
            SetFootstepsEnabled(active);
            if (active && !videoPaused) StartRoomIfNeeded();
        }

        /// <summary>Adjusts the current office phase without changing the Inspector's base level.</summary>
        public void SetRoomVolumeMultiplier(float multiplier)
        {
            roomVolumeMultiplier = Mathf.Clamp01(multiplier);
        }

        private void StartRoomIfNeeded()
        {
            if (roomSource != null && officeRoom != null && !roomSource.isPlaying)
            {
                roomSource.clip = officeRoom;
                roomSource.volume = 0f;
                roomSource.Play();
            }
        }

        public void SetFootstepsEnabled(bool allowed)
        {
            footstepsAllowed = allowed;
            footstepCountdown = NextFootstepInterval();
            if (!allowed && footstepSource != null) footstepSource.Stop();
        }

        public void SetVideoPaused(bool paused)
        {
            if (videoPaused == paused) return;
            videoPaused = paused;
            if (paused)
            {
                if (roomSource != null) roomSource.Pause();
                // Short cues must not continue after the video has ended.
                if (footstepSource != null) footstepSource.Stop();
                if (interactionSource != null) interactionSource.Stop();
            }
            else
            {
                if (officeActive)
                {
                    if (roomSource != null) roomSource.UnPause();
                    StartRoomIfNeeded();
                }
                else if (roomSource != null) roomSource.Stop();
                footstepCountdown = NextFootstepInterval();
            }
        }

        private void Update()
        {
            if (videoPaused) return;
            if (roomSource != null)
            {
                float target = officeActive ? Mathf.Clamp01(roomVolume) * roomVolumeMultiplier : 0f;
                roomSource.volume = Mathf.MoveTowards(roomSource.volume, target,
                    Time.unscaledDeltaTime / Mathf.Max(0.05f, roomFadeSeconds));
                if (!officeActive && roomSource.volume <= 0f && roomSource.isPlaying)
                    roomSource.Stop();
            }
            if (!officeActive || !footstepsAllowed || footstepSource == null || distantFootsteps == null) return;
            // Wait for each recording to end, then count the quiet interval.
            if (footstepSource.isPlaying) return;
            footstepCountdown -= Time.deltaTime;
            if (footstepCountdown > 0f) return;
            footstepSource.PlayOneShot(distantFootsteps, Mathf.Clamp01(footstepVolume));
            footstepCountdown = NextFootstepInterval();
        }

        private float NextFootstepInterval()
        {
            float from = Mathf.Max(1f, footstepMinInterval);
            // Ambient scheduling must not consume the gameplay's Unity Random state.
            return Mathf.Lerp(from, Mathf.Max(from, footstepMaxInterval), (float)intervalRandom.NextDouble());
        }

        public void StopAll()
        {
            officeActive = footstepsAllowed = videoPaused = false;
            roomVolumeMultiplier = 1f;
            footstepCountdown = 0f;
            if (roomSource != null) { roomSource.Stop(); roomSource.volume = 0f; }
            if (footstepSource != null) footstepSource.Stop();
            if (interactionSource != null) interactionSource.Stop();
        }

        private void OnDisable() => StopAll();
    }
}
