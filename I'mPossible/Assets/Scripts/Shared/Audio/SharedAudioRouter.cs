using System;
using UnityEngine;
using UnityEngine.Audio;

namespace ImPossible.Shared
{
    public enum SharedAudioBus { MUSIC, AMBIENT, SFX, VO, PA }

    /// <summary>Empty buses until sound design supplies clips. Dedicated VO sources prevent global stops.</summary>
    public sealed class SharedAudioRouter : MonoBehaviour
    {
        public AudioMixer mixer;
        public AudioMixerGroup music, ambient, sfx, vo, pa;
        private readonly float[] levels = { 0f, 0f, 0f, 0f, 0f };
        private readonly bool[] muted = { true, false, false, false, false };
        private bool UsesSceneAudio => gameObject.scene.name == "PostOffice";
        public bool IsConfigured => mixer != null && music != null && ambient != null && sfx != null && vo != null && pa != null;

        private void Start()
        {
            if (!IsConfigured) { Debug.LogError("SharedAudioRouter requires MUSIC/AMBIENT/SFX/VO/PA Mixer groups.", this); return; }
            if (UsesSceneAudio)
                for (int i = 0; i < 5; i++) Apply((SharedAudioBus)i);
            else SharedAudioManager.Ensure();
        }
        public AudioMixerGroup Group(SharedAudioBus bus)
        {
            switch (bus) { case SharedAudioBus.MUSIC: return music; case SharedAudioBus.AMBIENT: return ambient;
                case SharedAudioBus.SFX: return sfx; case SharedAudioBus.VO: return vo; default: return pa; }
        }
        public bool SetVolume(SharedAudioBus bus, float decibels)
        {
            if (!UsesSceneAudio) return SharedAudioManager.Ensure()?.SetVolume(bus.ToString(), decibels) ?? false;
            levels[(int)bus] = Mathf.Clamp(decibels, -80f, 20f); return Apply(bus);
        }
        public bool SetMuted(SharedAudioBus bus, bool value)
        {
            if (!UsesSceneAudio) return SharedAudioManager.Ensure()?.SetMuted(bus.ToString(), value) ?? false;
            muted[(int)bus] = value; return Apply(bus);
        }
        public bool IsMuted(SharedAudioBus bus) => UsesSceneAudio ? muted[(int)bus] :
            SharedAudioManager.Ensure()?.IsMuted(bus.ToString()) ?? true;
        private bool Apply(SharedAudioBus bus) => mixer != null && mixer.SetFloat(bus + "_Volume", muted[(int)bus] ? -80f : levels[(int)bus]);
        public AudioSource CreateVoiceSource(Transform owner)
        {
            var source = owner.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.outputAudioMixerGroup = vo; source.spatialBlend = 0f;
            return source;
        }
        public IDisposable PlayVoice(AudioClip clip, Transform owner)
        {
            if (clip == null) return new VoiceLease(null);
            var source = CreateVoiceSource(owner); source.clip = clip;
            if (SharedAudioManager.Prepare(source, "voice.shared")) source.Play();
            return new VoiceLease(source);
        }
        private sealed class VoiceLease : IDisposable
        {
            private AudioSource source;
            public VoiceLease(AudioSource source) { this.source = source; }
            public void Dispose() { if (source == null) return; source.Stop(); SharedAudioManager.Forget(source); UnityEngine.Object.Destroy(source); source = null; }
        }
    }
}
