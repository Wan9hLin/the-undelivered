using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace ImPossible.Shared
{
    [CreateAssetMenu(menuName = "ImPossible/Shared Audio Profile")]
    public sealed class SharedAudioProfile : ScriptableObject
    {
        [Serializable]
        public sealed class BusLevel
        {
            public string name;
            [Range(-80f, 20f)] public float decibels;
            public bool muted;
            public BusLevel Copy() => (BusLevel)MemberwiseClone();
        }

        [Serializable]
        public sealed class Cue
        {
            public string id, description, scenes;
            public AudioClip clip;
            public SharedAudioBus bus = SharedAudioBus.SFX;
            [Range(0f, 1f)] public float volume = 1f;
            public bool muted;
            [Range(.1f, 3f)] public float pitch = 1f;
            public bool loop;
            [Min(0f)] public float fadeIn, fadeOut;
            [Range(0f, 1f)] public float spatialBlend;
            [Min(.01f)] public float minDistance = 1f;
            [Min(.01f)] public float maxDistance = 500f;
            public AudioRolloffMode rolloff = AudioRolloffMode.Logarithmic;
            [Tooltip("Video: transport, pitch, loop and spatial settings remain owned by the video player.")]
            public bool externalTransport;
            [Tooltip("Shared VO selects its clip per line; gain and spatial settings are still managed.")]
            public bool retainClip;
            public Cue Copy() => (Cue)MemberwiseClone();
        }

        [Serializable]
        public sealed class SourceBinding
        {
            public string scene, path, cue;
            public int component;
        }

        public AudioMixer mixer;
        public AudioMixerGroup music, ambient, sfx, vo, pa;
        public List<BusLevel> buses = new List<BusLevel>();
        public List<Cue> cues = new List<Cue>();
        public List<SourceBinding> bindings = new List<SourceBinding>();

        public AudioMixerGroup Group(SharedAudioBus bus)
        {
            switch (bus)
            {
                case SharedAudioBus.MUSIC: return music;
                case SharedAudioBus.AMBIENT: return ambient;
                case SharedAudioBus.SFX: return sfx;
                case SharedAudioBus.VO: return vo;
                default: return pa;
            }
        }

        public IEnumerable<string> Issues()
        {
            if (mixer == null) yield return "Missing shared mixer.";
            foreach (SharedAudioBus bus in Enum.GetValues(typeof(SharedAudioBus)))
                if (Group(bus) == null) yield return "Missing output: " + bus;
            var ids = new HashSet<string>();
            foreach (var cue in cues)
            {
                if (cue == null || string.IsNullOrWhiteSpace(cue.id)) { yield return "Empty cue ID."; continue; }
                if (!ids.Add(cue.id)) yield return "Duplicate cue: " + cue.id;
                if (cue.minDistance <= 0f || cue.maxDistance < cue.minDistance)
                    yield return cue.id + ": invalid distance range.";
                // A null clip is intentional on a dormant source or externally driven VO/video.
            }
        }
    }
}
