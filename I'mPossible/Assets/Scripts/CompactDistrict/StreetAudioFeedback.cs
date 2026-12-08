using System.Collections.Generic;
using ImPossible.Shared;
using ImPossible.Shared.Session;
using UnityEngine;
using UnityEngine.Audio;

namespace ImPossible.CompactDistrict
{
    /// <summary>Scene-owned action feedback; never advances a quest or dialogue.</summary>
    [DisallowMultipleComponent]
    public sealed class StreetAudioFeedback : MonoBehaviour
    {
        public SharedAudioRouter router;
        public AudioClip playerWalk, doorKnock, doorOpen;
        public AudioClip doorClose;
        public AudioSource walkingSource;
        [Range(0f, 1f)] public float walkVolume = .45f;
        [Range(0f, 1f)] public float knockVolume = .7f;
        [Range(0f, 1f)] public float openVolume = .65f;
        [Range(.5f, 2f)] public float walkPitch = 1f;
        [Min(.001f)] public float minimumWalkSpeed = .08f;
        [Min(.01f)] public float doorMinDistance = 1f;
        [Min(.01f)] public float doorMaxDistance = 12f;

        private readonly Dictionary<Transform, AudioSource> doors = new Dictionary<Transform, AudioSource>();
        private readonly HashSet<string> diagnostics = new HashSet<string>();
        private int generation;
        private float walkRateMultiplier = 1f;

        public static StreetAudioFeedback For(Component target)
        {
            if (target == null || !(CompactDistrictDemoController.IsStreetScene(target) || CompactDistrictDemoController.IsChapterScene(target.gameObject.scene.name, "Ch3_Dev"))) return null;
            foreach (var root in target.gameObject.scene.GetRootGameObjects())
            {
                var feedback = root.GetComponentInChildren<StreetAudioFeedback>(true);
                if (feedback != null) return feedback;
            }
            return null;
        }

        private bool Current => isActiveAndEnabled && generation == GameSessionState.Generation;
        private bool CanStart => Current && !AudioListener.pause && Time.timeScale > 0f &&
            !CompactDistrictDemoController.PausedFor(this) && !StreetChapterTwoIntroController.BlocksFor(this);

        private void OnEnable()
        {
            generation = GameSessionState.Generation;
            GameSessionState.SessionReset += ResetRun;
        }

        private void LateUpdate()
        {
            if (generation != GameSessionState.Generation) ResetRun(GameSessionState.Generation);
            // A menu can claim input after the player's Update in the same frame.
            if (!CanStart) StopWalking();
            if (StreetChapterTwoIntroController.BlocksFor(this)) StopAllFeedback();
            if (walkingSource != null) SharedAudioManager.SetRate(walkingSource, walkRateMultiplier);
        }

        public void ReportWalk(Vector3 displacement, bool allowed, bool grounded, float seconds, float speedMultiplier = 1f)
        {
            displacement.y = 0f;
            bool moving = CanStart && allowed && grounded && seconds > 0f &&
                displacement.sqrMagnitude > minimumWalkSpeed * minimumWalkSpeed * seconds * seconds;
            if (!moving) { StopWalking(); return; }
            if (!Ready(playerWalk, SharedAudioBus.SFX, "player walk")) { StopWalking(); return; }
            walkingSource = LoopSource(walkingSource, "SFX Player Walk", playerWalk, router.sfx, walkVolume);
            walkRateMultiplier = speedMultiplier;
            SharedAudioManager.SetRate(walkingSource, walkRateMultiplier);
            if (!walkingSource.isPlaying && SharedAudioManager.Prepare(walkingSource, "player.walk"))
            { SharedAudioManager.SetRate(walkingSource, walkRateMultiplier); walkingSource.Play(); }
        }

        public void StopWalking()
        {
            walkRateMultiplier = 1f;
            if (walkingSource == null) return;
            walkingSource.Stop();
            SharedAudioManager.SetRate(walkingSource, 1f);
        }

        public void PlayKnock(Transform entrance) => PlayDoor(entrance, "door.knock", true);
        public void PlayOpen(Transform entrance) => PlayDoor(entrance, "door.open", false);
        public void PlayClose(Transform entrance) => PlayDoor(entrance, "door.close", false);

        private void PlayDoor(Transform entrance, string cue, bool preventOverlap)
        {
            if (!CanStart || entrance == null || entrance.gameObject.scene != gameObject.scene) return;
            if (router == null || router.sfx == null) return;
            if (!doors.TryGetValue(entrance, out var source) || source == null)
            {
                source = NewSource("SFX Door " + entrance.name);
                doors[entrance] = source;
            }
            // Each door has its own fixed-position source. Repeated knocks cannot stack.
            if (preventOverlap && source.isPlaying) return;
            source.Stop();
            source.transform.position = entrance.position;
            source.outputAudioMixerGroup = router.sfx;
            if (SharedAudioManager.Prepare(source, cue)) source.Play();
        }

        public void StopDoor(Transform entrance)
        {
            if (entrance != null && doors.TryGetValue(entrance, out var source) && source != null) source.Stop();
        }

        public void StopDoors()
        {
            foreach (var source in doors.Values) if (source != null) source.Stop();
        }

        private AudioSource LoopSource(AudioSource source, string label, AudioClip clip, AudioMixerGroup group, float volume)
        {
            if (source == null) source = NewSource(label);
            SharedAudioManager.Ensure()?.Bind(source, "player.walk");
            return source;
        }

        private AudioSource NewSource(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.ignoreListenerPause = false;
            source.dopplerLevel = 0f;
            return source;
        }

        private bool Ready(AudioClip clip, SharedAudioBus bus, string label)
        {
            if (router == null || router.Group(bus) == null)
            { WarnOnce(label + ": assign the " + bus + " Mixer group on the Street audio Router."); return false; }
            return true;
        }

        private void WarnOnce(string message)
        {
            if (diagnostics.Add(message)) Debug.LogWarning("StreetAudioFeedback: " + message, this);
        }

        public void StopAllFeedback()
        {
            StopWalking(); StopDoors();
        }

        private void ResetRun(int nextGeneration)
        {
            StopAllFeedback(); generation = nextGeneration;
        }

        private void OnDisable()
        {
            GameSessionState.SessionReset -= ResetRun;
            StopAllFeedback();
        }
    }
}
