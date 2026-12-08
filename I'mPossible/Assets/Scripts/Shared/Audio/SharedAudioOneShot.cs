using UnityEngine;

namespace ImPossible.Shared
{
    /// <summary>A scene-owned voice, so simultaneous cues retain independent gain controls.</summary>
    public sealed class SharedAudioOneShot : MonoBehaviour
    {
        private AudioSource source;
        private Component owner;
        public static AudioSource Create(Component owner, string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(owner.transform, false);
            var audio = go.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.ignoreListenerPause = false; audio.dopplerLevel = 0f;
            return audio;
        }
        public static AudioSource Play(Component owner, string cue)
        {
            if (owner == null || !owner.gameObject.activeInHierarchy || AudioListener.pause || Time.timeScale <= 0f) return null;
            var audio = Create(owner, "Audio " + cue);
            if (!SharedAudioManager.Prepare(audio, cue))
            { SharedAudioManager.Forget(audio); Destroy(audio.gameObject); return null; }
            var lifetime = audio.gameObject.AddComponent<SharedAudioOneShot>();
            lifetime.source = audio; lifetime.owner = owner;
            audio.Play(); return audio;
        }
        public static void StopOwned(Component owner)
        {
            if (owner == null) return;
            foreach (var voice in owner.GetComponentsInChildren<SharedAudioOneShot>(true))
                if (voice.owner == owner) { if (voice.source != null) voice.source.Stop(); Destroy(voice.gameObject); }
        }
        private void Update()
        {
            if (owner == null || owner is Behaviour behaviour && !behaviour.isActiveAndEnabled)
            { if (source != null) source.Stop(); Destroy(gameObject); return; }
            if (AudioListener.pause || Time.timeScale <= 0f) return;
            if (source == null || !source.isPlaying) Destroy(gameObject);
        }
        private void OnDestroy() => SharedAudioManager.Forget(source);
    }
}
