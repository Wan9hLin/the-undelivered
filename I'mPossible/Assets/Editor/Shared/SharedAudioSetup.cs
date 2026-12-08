using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using ImPossible.Chapter3;
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace ImPossible.EditorTools
{
    /// <summary>Explicit migration of authored audio. Existing cue tuning is never overwritten.</summary>
    public static class SharedAudioSetup
    {
        public const string ProfilePath = "Assets/Resources/Audio/SharedAudioProfile.asset";
        private const string MixerPath = "Assets/Shared/H1/H1SharedAudio.mixer";
        private static readonly string[] ScenePaths = {
            "Assets/Scenes/H1SharedGameplaySample.unity",
            "Assets/Scenes/H1SharedGameplayContinuation.unity", "Assets/Scenes/Ch2_Dev.unity", "Assets/Scenes/Ch3_Dev.unity"
        };

        public static void RequireWritable(string path)
        {
            var start = new ProcessStartInfo("p4", "fstat -T action \"" + Path.GetFullPath(path) + "\"") {
                WorkingDirectory = Directory.GetParent(Application.dataPath).FullName,
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            start.EnvironmentVariables["P4CONFIG"] = "p4config.txt";
            using (var process = Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd(); process.WaitForExit();
                if (output.Contains("... action edit") || output.Contains("... action add")) return;
                if (error.Contains("no such file(s)")) return; // New, not yet tracked. Never clear read-only flags.
                throw new InvalidOperationException("Checkout required before audio setup: " + path + "\n" + output + error);
            }
        }

        [MenuItem("Tools/ImPossible/Audio/Configure Shared Audio and Chapters")]
        public static void ConfigureAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Configure audio outside Play Mode.");
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) throw new InvalidOperationException("Missing existing H1 mixer.");
            var groups = mixer.FindMatchingGroups("");
            foreach (string bus in new[] { "Master", "MUSIC", "AMBIENT", "SFX", "VO", "PA" })
                if (groups.Count(g => g.name == bus) != 1) throw new InvalidOperationException("Expected unique mixer group: " + bus);
            RequireWritable(MixerPath); RequireWritable(ProfilePath);
            RequireWritable("Assets/Scenes/Ch2_Dev.unity"); RequireWritable("Assets/Scenes/Ch3_Dev.unity");
            foreach (string path in ScenePaths)
            {
                var scene = SceneManager.GetSceneByPath(path);
                if (scene.IsValid() && scene.isLoaded && scene.isDirty)
                    throw new InvalidOperationException("Review/save existing scene changes first: " + path);
            }
            foreach (string clip in new[] { "Street.wav", "Tram.wav", "Sea.wav", "Departure.mp3", "Write.wav", "LetterFlip.wav", "OpenDoor.mp3", "CloseDoor.wav", "SFX_PLAYER-WALK.wav", "SFX_DOOR_KNOCK.wav" })
                if (AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/" + clip) == null)
                    throw new InvalidOperationException("Missing delivered clip: " + clip);

            // Resolve unique chapter owners and all required references before the first persistent mutation.
            var opened = new System.Collections.Generic.List<Scene>();
            try
            {
                foreach (string path in ScenePaths)
                {
                    var scene = SceneManager.GetSceneByPath(path);
                    if (!scene.IsValid() || !scene.isLoaded)
                        opened.Add(EditorSceneManager.OpenScene(path, OpenSceneMode.Additive));
                }
                var streetScene = SceneManager.GetSceneByPath("Assets/Scenes/Ch2_Dev.unity");
                var harborScene = SceneManager.GetSceneByPath("Assets/Scenes/Ch3_Dev.unity");
                Unique<StreetAudioFeedback>(streetScene); Unique<StreetAudioFeedback>(harborScene);
                Unique<Q1DeliveryController>(streetScene); Unique<DistrictDeliveryHub>(streetScene);
                Unique<StreetTramPatrol>(streetScene); Unique<Chapter3Foundation>(harborScene); Unique<Chapter3FerryCostNote>(harborScene);
                if (All<Chapter3FinalChoice>(harborScene).Length > 1) throw new InvalidOperationException("Duplicate Ch3 final choice owners.");
                foreach (var scene in new[] { streetScene, harborScene })
                {
                    if (All<ChapterAudioAmbience>(scene).Length > 1) throw new InvalidOperationException("Duplicate chapter audio in " + scene.name);
                    if (All<AudioListener>(scene).Length != 1) throw new InvalidOperationException("Preserve the existing single Listener: " + scene.name);
                }
                var profile = AssetDatabase.LoadAssetAtPath<SharedAudioProfile>(ProfilePath);
                if (profile == null)
                {
                    if (!AssetDatabase.IsValidFolder("Assets/Resources/Audio")) AssetDatabase.CreateFolder("Assets/Resources", "Audio");
                    profile = ScriptableObject.CreateInstance<SharedAudioProfile>();
                    AssetDatabase.CreateAsset(profile, ProfilePath);
                }
                if (profile.cues.GroupBy(c => c.id).Any(g => g.Count() > 1)) throw new InvalidOperationException("Resolve duplicate cue IDs before migration.");
                Undo.RecordObject(profile, "Migrate shared audio defaults");
                profile.mixer = mixer;
                profile.music = groups.Single(g => g.name == "MUSIC"); profile.ambient = groups.Single(g => g.name == "AMBIENT");
                profile.sfx = groups.Single(g => g.name == "SFX"); profile.vo = groups.Single(g => g.name == "VO"); profile.pa = groups.Single(g => g.name == "PA");
                foreach (string name in new[] { "MASTER", "MUSIC", "AMBIENT", "SFX", "VO", "PA" })
                    if (!profile.buses.Any(b => b.name == name)) profile.buses.Add(new SharedAudioProfile.BusLevel { name = name, muted = name == "MUSIC" });
                Add(profile, "player.walk", "Player walking and sprint rate", Sounds("SFX_PLAYER-WALK.wav"), SharedAudioBus.SFX, .45f, true);
                Add(profile, "door.knock", "Accepted knock at the actual door", Sounds("SFX_DOOR_KNOCK.wav"), SharedAudioBus.SFX, .7f, false, 1f, 1f, 12f);
                Add(profile, "door.open", "Actual opening; replaces the old SFX clip", Sounds("OpenDoor.mp3"), SharedAudioBus.SFX, .65f, false, 1f, 1f, 12f);
                Add(profile, "door.close", "Actual closing, never silent pose reset", Sounds("CloseDoor.wav"), SharedAudioBus.SFX, .65f, false, 1f, 1f, 12f);
                Add(profile, "letter.flip", "Accepted front/back flip in Ch2 and Ch3", Sounds("LetterFlip.wav"), SharedAudioBus.SFX, .7f);
                Add(profile, "ch2.street", "Ch2 exploring street ambience", Sounds("Street.wav"), SharedAudioBus.AMBIENT, .35f, true, fade: .2f);
                Add(profile, "ch2.tram", "Actual moving tram, positional", Sounds("Tram.wav"), SharedAudioBus.AMBIENT, .5f, true, 1f, 2f, 35f);
                Add(profile, "ch3.sea", "Ch3 sea: fade in from letter instruction; fade out after final submission", Sounds("Sea.wav"), SharedAudioBus.AMBIENT, .25f, true, fade: 2f, fadeOut: 1.5f);
                Add(profile, "ch3.departure", "Once per Ch3 run, no gameplay state writes", Sounds("Departure.mp3"), SharedAudioBus.PA, .65f);
                Add(profile, "ch3.write", "Only while new note text is appearing", Sounds("Write.wav"), SharedAudioBus.SFX, .45f, true);
                Add(profile, "voice.shared", "Existing shared/dialogue VO, clip supplied by line", null, SharedAudioBus.VO, 1f, retain: true);
                ConfigureChapter(streetScene); ConfigureChapter(harborScene);
                foreach (string path in ScenePaths) MigrateSceneDefaults(profile, SceneManager.GetSceneByPath(path));
                foreach (string guid in AssetDatabase.FindAssets("t:VideoClip", new[] { "Assets/Resources/Video" }))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(AssetDatabase.GUIDToAssetPath(guid));
                    for (int track = 0; track < clip.audioTrackCount; track++)
                        Add(profile, "video." + clip.name + "." + track, "Video " + clip.name + " track " + track + "; original VO output", null, SharedAudioBus.VO, 1f, media: true);
                }
                foreach (var cue in profile.cues)
                    if (string.IsNullOrEmpty(cue.scenes)) cue.scenes = cue.id.StartsWith("ch2.") ? "Ch2_Dev" :
                        cue.id.StartsWith("ch3.") ? "Ch3_Dev" : cue.id.StartsWith("door.") || cue.id == "letter.flip" ?
                        "Ch2_Dev,Ch3_Dev" : "Shared / video playback";
                ExposeMaster(mixer, groups.Single(g => g.name == "Master"));
                EditorUtility.SetDirty(profile); AssetDatabase.SaveAssetIfDirty(profile); AssetDatabase.SaveAssetIfDirty(mixer);
                foreach (var scene in new[] { streetScene, harborScene })
                    if (scene.isDirty && !EditorSceneManager.SaveScene(scene)) throw new IOException("Scene did not save: " + scene.path);
                UnityEngine.Debug.Log("Shared audio configured: " + profile.cues.Count + " cues, " + profile.bindings.Count + " authored source bindings; tuning preserved.", profile);
            }
            finally { foreach (var scene in opened) if (scene.IsValid() && scene.isLoaded && !scene.isDirty) EditorSceneManager.CloseScene(scene, true); }
        }

        private static AudioClip Sounds(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/" + file);
        private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
        private static T Unique<T>(Scene scene) where T : Component => All<T>(scene).Single();
        private static void Add(SharedAudioProfile p, string id, string description, AudioClip clip, SharedAudioBus bus,
            float volume = 1f, bool loop = false, float spatial = 0f, float near = 1f, float far = 500f, float fade = 0f, bool retain = false, bool media = false, float fadeOut = -1f)
        {
            if (p.cues.Any(c => c.id == id)) return;
            p.cues.Add(new SharedAudioProfile.Cue { id = id, description = description, clip = clip, bus = bus, volume = volume,
                loop = loop, spatialBlend = spatial, minDistance = near, maxDistance = far, fadeIn = fade, fadeOut = fadeOut < 0f ? fade : fadeOut,
                retainClip = retain, externalTransport = media });
        }
        private static void MigrateSceneDefaults(SharedAudioProfile p, Scene scene)
        {
            foreach (var source in All<AudioSource>(scene))
            {
                string path = SharedAudioManager.HierarchyPath(source.transform);
                int index = Array.IndexOf(source.GetComponents<AudioSource>(), source);
                string id = "source." + scene.name + "." + path + "." + index;
                foreach (var feedback in All<StreetAudioFeedback>(scene)) if (source == feedback.walkingSource) id = "player.walk";
                foreach (var ambience in All<ChapterAudioAmbience>(scene))
                {
                    if (source == ambience.environment) id = scene.name == "Ch2_Dev" ? "ch2.street" : "ch3.sea";
                    if (source == ambience.vehicle) id = "ch2.tram";
                    if (source == ambience.departure) id = "ch3.departure";
                }
                SharedAudioBus bus = SharedAudioBus.SFX;
                if (source.outputAudioMixerGroup != null) Enum.TryParse(source.outputAudioMixerGroup.name, out bus);
                Add(p, id, "Authored " + scene.name + "/" + path, source.clip, bus, source.volume, source.loop,
                    source.spatialBlend, source.minDistance, source.maxDistance, retain: source.clip == null);
                var cue = p.cues.First(c => c.id == id);
                if (string.IsNullOrEmpty(cue.scenes)) { cue.scenes = scene.name; cue.pitch = source.pitch; cue.rolloff = source.rolloffMode; cue.muted = source.mute; }
                else if (!cue.scenes.Split(',').Contains(scene.name)) cue.scenes += "," + scene.name;
                if (!p.bindings.Any(b => b.scene == scene.name && b.path == path && b.component == index))
                    p.bindings.Add(new SharedAudioProfile.SourceBinding { scene = scene.name, path = path, component = index, cue = id });
            }
        }
        private static AudioSource Source(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child == null) { var go = new GameObject(name); go.transform.SetParent(parent, false); child = go.transform; }
            var source = child.GetComponent<AudioSource>();
            if (source == null) source = child.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.ignoreListenerPause = false; source.dopplerLevel = 0f;
            return source;
        }
        public static void ConfigureChapter(Scene scene)
        {
            RequireWritable(scene.path);
            var feedback = Unique<StreetAudioFeedback>(scene);
            var ambience = All<ChapterAudioAmbience>(scene).SingleOrDefault();
            bool created = ambience == null;
            if (created) ambience = feedback.gameObject.AddComponent<ChapterAudioAmbience>();
            feedback.doorOpen = Sounds("OpenDoor.mp3"); feedback.doorClose = Sounds("CloseDoor.wav");
            ambience.environment = ambience.environment != null ? ambience.environment : Source(feedback.transform, "AMBIENT Chapter");
            if (scene.name == "Ch2_Dev")
            {
                ambience.street = Unique<Q1DeliveryController>(scene); ambience.hub = Unique<DistrictDeliveryHub>(scene);
                ambience.tram = Unique<StreetTramPatrol>(scene);
                ambience.vehicle = ambience.vehicle != null ? ambience.vehicle : Source(ambience.tram.transform, "AMBIENT Tram");
            }
            else
            {
                ambience.chapter = Unique<Chapter3Foundation>(scene);
                var notes = Unique<Chapter3FerryCostNote>(scene);
                // The existing note controller also creates this same component at runtime if absent.
                // Persist it once so the audio subscriber has a stable reference from OnEnable.
                var finalChoice = All<Chapter3FinalChoice>(scene).SingleOrDefault();
                if (finalChoice == null) finalChoice = notes.gameObject.AddComponent<Chapter3FinalChoice>();
                finalChoice.notes = notes; EditorUtility.SetDirty(finalChoice);
                ambience.choice = finalChoice;
                ambience.departure = ambience.departure != null ? ambience.departure : Source(feedback.transform, "PA Departure");
            }
            // Sources are bound by stable cue before playback; do not add any Listener or alter world objects.
            EditorUtility.SetDirty(feedback); EditorUtility.SetDirty(ambience);
            if (created || scene.isDirty) EditorSceneManager.MarkSceneDirty(scene);
        }
        private static void ExposeMaster(AudioMixer mixer, AudioMixerGroup master)
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var property = mixer.GetType().GetProperty("exposedParameters", flags);
            var entries = (Array)property.GetValue(mixer);
            var entryType = entries.GetType().GetElementType();
            var name = entryType.GetField("name", flags); var guid = entryType.GetField("guid", flags);
            foreach (var entry in entries) if ((string)name.GetValue(entry) == "MASTER_Volume") return;
            var id = master.GetType().GetMethod("GetGUIDForVolume", flags).Invoke(master, null);
            var item = Activator.CreateInstance(entryType); name.SetValue(item, "MASTER_Volume"); guid.SetValue(item, id);
            var next = Array.CreateInstance(entryType, entries.Length + 1); Array.Copy(entries, next, entries.Length); next.SetValue(item, entries.Length);
            property.SetValue(mixer, next); EditorUtility.SetDirty(mixer);
        }
    }
}
