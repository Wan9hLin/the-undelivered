using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.Shared
{
    /// <summary>One settings owner; voices remain children of their scene owners.</summary>
    [DefaultExecutionOrder(-9000)]
    public sealed class SharedAudioManager : MonoBehaviour
    {
        public const string ResourcePath = "Audio/SharedAudioProfile";
        private static SharedAudioManager instance;
        private static bool shuttingDown;
        private static bool missingProfileReported;
        public SharedAudioProfile profile;
        public List<SharedAudioProfile.BusLevel> levels = new List<SharedAudioProfile.BusLevel>();
        public List<SharedAudioProfile.Cue> sounds = new List<SharedAudioProfile.Cue>();
        [SerializeField, Tooltip("Current scene-owned sources registered with this manager.")]
        private int registeredSourceCount;

        private sealed class Voice
        {
            public AudioSource source;
            public SharedAudioProfile.Cue cue;
            public float gain = 1f, rate = 1f, envelope = 1f, target = 1f;
            public bool stopping;
            public readonly Dictionary<int, UnityEngine.Object> suppressors = new Dictionary<int, UnityEngine.Object>();
        }
        private sealed class Suppression
        {
            public UnityEngine.Object owner;
            public int scene;
            public bool includeMedia;
            public AudioSource except;
        }
        private readonly Dictionary<AudioSource, Voice> voices = new Dictionary<AudioSource, Voice>();
        private readonly Dictionary<string, SharedAudioProfile.Cue> cues = new Dictionary<string, SharedAudioProfile.Cue>();
        private readonly Dictionary<int, Suppression> suppressions = new Dictionary<int, Suppression>();
        private readonly HashSet<string> warnings = new HashSet<string>();
        private readonly List<AudioSource> dead = new List<AudioSource>();
        private readonly List<int> deadOwners = new List<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; shuttingDown = missingProfileReported = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => Ensure();

        public static SharedAudioManager Ensure()
        {
            if (!Application.isPlaying || shuttingDown) return null;
            if (instance != null) return instance;
            var asset = Resources.Load<SharedAudioProfile>(ResourcePath);
            if (asset == null)
            {
                if (!missingProfileReported) Debug.LogError("Shared Audio: missing Resources/" + ResourcePath + ". Configure Shared Audio in Edit Mode.");
                missingProfileReported = true; return null;
            }
            var go = new GameObject("Shared Audio Manager (Runtime)");
            instance = go.AddComponent<SharedAudioManager>();
            instance.Initialize(asset);
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        private void Initialize(SharedAudioProfile asset)
        {
            profile = asset;
            foreach (var issue in asset.Issues()) Warn(issue);
            foreach (var bus in asset.buses) levels.Add(bus.Copy());
            foreach (var cue in asset.cues)
            {
                if (cue == null || string.IsNullOrEmpty(cue.id) || cues.ContainsKey(cue.id)) continue;
                var copy = cue.Copy(); sounds.Add(copy); cues.Add(copy.id, copy);
            }
            SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.sceneUnloaded += SceneUnloaded;
        }
        private void Start()
        {
            ApplyLevels();
            for (int i = 0; i < SceneManager.sceneCount; i++) BindScene(SceneManager.GetSceneAt(i));
        }
        private void SceneLoaded(Scene scene, LoadSceneMode mode) => BindScene(scene);
        private void SceneUnloaded(Scene scene)
        {
            dead.Clear();
            foreach (var pair in voices)
                if (pair.Key == null || pair.Key.gameObject.scene == scene) dead.Add(pair.Key);
            foreach (var source in dead) voices.Remove(source);
            deadOwners.Clear();
            foreach (var pair in suppressions) if (pair.Value.scene == scene.handle) deadOwners.Add(pair.Key);
            foreach (int key in deadOwners) suppressions.Remove(key);
        }
        public static string HierarchyPath(Transform target)
        {
            string path = target.name;
            while (target.parent != null) { target = target.parent; path = target.name + "/" + path; }
            return path;
        }
        private void BindScene(Scene scene)
        {
            if (profile == null || !scene.IsValid() || !scene.isLoaded) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var source in root.GetComponentsInChildren<AudioSource>(true)) BindAuthored(source);
        }
        public bool BindAuthored(AudioSource source)
        {
            if (source == null) return false;
            if (voices.ContainsKey(source)) return true;
            string path = HierarchyPath(source.transform);
            int index = Array.IndexOf(source.GetComponents<AudioSource>(), source);
            var binding = profile.bindings.Find(b => b.scene == source.gameObject.scene.name && b.path == path && b.component == index);
            if (binding == null) return false;
            return Bind(source, binding.cue);
        }
        public bool Bind(AudioSource source, string id)
        {
            if (source == null || source.gameObject.scene.name == "PostOffice") return false;
            if (!cues.TryGetValue(id, out var cue) || profile.Group(cue.bus) == null)
            { source.mute = true; Warn("Missing cue or output: " + id); return false; }
            if (voices.TryGetValue(source, out var existing))
            {
                if (existing.cue == cue) return true;
                existing.cue = cue; existing.envelope = existing.target = 1f; existing.stopping = false;
                existing.gain = existing.rate = 1f; Apply(existing); return true;
            }
            var voice = new Voice { source = source, cue = cue };
            voices.Add(source, voice); Apply(voice); return true;
        }
        internal static void PreloadInBackground(string id)
        {
            var manager = Ensure();
            if (manager == null || !manager.cues.TryGetValue(id, out var cue)) return;
            var clip = cue.clip;
            if (clip != null && clip.loadInBackground && clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
        }

        public static bool Prepare(AudioSource source, string id)
        {
            // PostOffice keeps its authored audio and Henry's scene-owned playback.
            if (source != null && source.gameObject.scene.name == "PostOffice") return true;
            var manager = Ensure();
            if (source == null) return false;
            if (manager == null || !manager.Bind(source, id)) { source.mute = true; return false; }
            var voice = manager.voices[source];
            if (!voice.cue.externalTransport)
            {
                if (!voice.cue.retainClip) source.clip = voice.cue.clip;
                source.loop = voice.cue.loop;
                if (source.clip == null) { manager.Warn("Assign clip for " + id); return false; }
                voice.envelope = voice.cue.fadeIn > 0f ? 0f : 1f;
                voice.target = 1f; voice.stopping = false;
            }
            manager.Apply(voice);
            return true;
        }
        public static void SetGain(AudioSource source, float gain)
        {
            var manager = Ensure();
            if (source == null || manager == null) return;
            if (!manager.voices.ContainsKey(source)) manager.BindAuthored(source);
            if (manager.voices.TryGetValue(source, out var voice)) { voice.gain = Mathf.Clamp01(gain); manager.Apply(voice); }
        }
        public static void SetRate(AudioSource source, float rate)
        {
            var manager = Ensure();
            if (source == null || manager == null) return;
            if (!manager.voices.ContainsKey(source)) manager.BindAuthored(source);
            if (manager.voices.TryGetValue(source, out var voice)) { voice.rate = Mathf.Max(.01f, rate); manager.Apply(voice); }
        }
        public static void Stop(AudioSource source, bool fade = false)
        {
            if (source == null) return;
            if (instance != null && instance.voices.TryGetValue(source, out var voice))
            {
                if (fade && voice.cue.fadeOut > 0f && source.isPlaying) { voice.target = 0f; voice.stopping = true; return; }
                voice.envelope = voice.target = 1f; voice.stopping = false;
            }
            source.Stop();
        }
        public static bool IsFadingOut(Scene scene, string cueId)
        {
            if (instance == null) return false;
            foreach (var voice in instance.voices.Values)
                if (voice.source != null && voice.source.isActiveAndEnabled && voice.source.gameObject.scene == scene &&
                    voice.cue.id == cueId && voice.stopping) return true;
            return false;
        }
        public static void SetLoopActive(AudioSource source, string id, bool active)
        {
            if (source == null) return;
            if (!active) { Stop(source, true); return; }
            var manager = Ensure();
            if (manager != null && manager.voices.TryGetValue(source, out var voice) && source.isPlaying)
            { voice.target = 1f; voice.stopping = false; return; }
            if (Prepare(source, id)) source.Play();
        }
        public static void Forget(AudioSource source)
        { if (!ReferenceEquals(source, null) && instance != null) instance.voices.Remove(source); }

        public static void SuppressScene(Component owner, bool includeMedia = false, AudioSource except = null)
        {
            var manager = Ensure();
            if (manager == null || owner == null) return;
            manager.suppressions[owner.GetInstanceID()] = new Suppression { owner = owner,
                scene = owner.gameObject.scene.handle, includeMedia = includeMedia, except = except };
            manager.ApplyAll();
        }
        public static void ReleaseSuppression(UnityEngine.Object owner)
        {
            if (instance == null || owner == null) return;
            instance.suppressions.Remove(owner.GetInstanceID());
            foreach (var voice in instance.voices.Values) voice.suppressors.Remove(owner.GetInstanceID());
            instance.ApplyAll();
        }
        public static void SuppressSource(AudioSource source, UnityEngine.Object owner, bool value)
        {
            var manager = Ensure();
            if (source == null || owner == null || manager == null) return;
            if (!manager.voices.ContainsKey(source)) manager.BindAuthored(source);
            if (!manager.voices.TryGetValue(source, out var voice)) return;
            if (value) voice.suppressors[owner.GetInstanceID()] = owner; else voice.suppressors.Remove(owner.GetInstanceID());
            manager.Apply(voice);
        }

        public bool SetVolume(string bus, float decibels)
        {
            var level = levels.Find(l => l.name == bus);
            if (level == null) return false;
            level.decibels = Mathf.Clamp(decibels, -80f, 20f); return ApplyLevel(level);
        }
        public bool SetMuted(string bus, bool muted)
        {
            var level = levels.Find(l => l.name == bus);
            if (level == null) return false;
            level.muted = muted; return ApplyLevel(level);
        }
        public bool IsMuted(string bus) => levels.Find(l => l.name == bus)?.muted ?? true;
        private bool ApplyLevel(SharedAudioProfile.BusLevel level) => profile != null && profile.mixer != null &&
            profile.mixer.SetFloat(level.name + "_Volume", level.muted ? -80f : Mathf.Clamp(level.decibels, -80f, 20f));
        private void ApplyLevels() { foreach (var level in levels) if (!ApplyLevel(level)) Warn("Missing exposed mixer level: " + level.name); }
        private void Apply(Voice voice)
        {
            var source = voice.source;
            if (source == null || profile == null) return;
            bool suppressed = voice.suppressors.Count > 0;
            foreach (var scope in suppressions.Values)
                if (scope.scene == source.gameObject.scene.handle && scope.except != source &&
                    (scope.includeMedia || !voice.cue.externalTransport)) { suppressed = true; break; }
            source.outputAudioMixerGroup = profile.Group(voice.cue.bus);
            source.mute = voice.cue.muted || suppressed || source.outputAudioMixerGroup == null;
            source.volume = Mathf.Clamp01(voice.cue.volume) * voice.gain * voice.envelope;
            if (voice.cue.externalTransport) return;
            source.pitch = Mathf.Clamp(voice.cue.pitch * voice.rate, .1f, 3f);
            source.spatialBlend = Mathf.Clamp01(voice.cue.spatialBlend);
            source.minDistance = Mathf.Max(.01f, voice.cue.minDistance);
            source.maxDistance = Mathf.Max(source.minDistance, voice.cue.maxDistance);
            source.rolloffMode = voice.cue.rolloff;
        }
        private void ApplyAll() { foreach (var voice in voices.Values) Apply(voice); }
        private void LateUpdate()
        {
            ApplyLevels();
            deadOwners.Clear();
            foreach (var pair in suppressions) if (pair.Value.owner == null) deadOwners.Add(pair.Key);
            foreach (int id in deadOwners) suppressions.Remove(id);
            dead.Clear();
            foreach (var pair in voices)
            {
                var voice = pair.Value;
                if (voice.source == null) { dead.Add(pair.Key); continue; }
                deadOwners.Clear();
                foreach (var owner in voice.suppressors) if (owner.Value == null) deadOwners.Add(owner.Key);
                foreach (int id in deadOwners) voice.suppressors.Remove(id);
                if (!AudioListener.pause && Time.timeScale > 0f && voice.envelope != voice.target)
                {
                    float seconds = voice.stopping ? voice.cue.fadeOut : voice.cue.fadeIn;
                    voice.envelope = Mathf.MoveTowards(voice.envelope, voice.target, Time.deltaTime / Mathf.Max(.001f, seconds));
                    if (voice.stopping && voice.envelope == 0f) { voice.source.Stop(); voice.stopping = false; }
                }
                Apply(voice);
            }
            foreach (var source in dead) voices.Remove(source);
            registeredSourceCount = voices.Count;
        }
        private void Warn(string message) { if (warnings.Add(message)) Debug.LogWarning("Shared Audio: " + message, this); }
        private void OnApplicationQuit() => shuttingDown = true;
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= SceneLoaded; SceneManager.sceneUnloaded -= SceneUnloaded;
            if (instance == this) instance = null;
            voices.Clear(); suppressions.Clear();
        }
    }
}
