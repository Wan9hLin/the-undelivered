#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace ImPossible.EditorTools
{
    /// <summary>Only assigns audio to the existing Street scene. Does not create gameplay models.</summary>
    public static class StreetAudioSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/CompactDistrict_dev.unity";
        private const string MixerPath = "Assets/Shared/H1/H1SharedAudio.mixer";
        private static readonly string[] ClipPaths = {
            "Assets/Resources/Sounds/SFX_PLAYER-WALK.wav",
            "Assets/Resources/Sounds/SFX_DOOR_KNOCK.wav",
            "Assets/Resources/Sounds/SFX_DOOR_OPEN.wav"
        };

        [MenuItem("Tools/ImPossible/CompactDistrict/Configure Street Sounds")]
        public static void Configure()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name == "Ch2_Dev") { SharedAudioSetup.ConfigureAll(); return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open CompactDistrict_dev outside Play Mode first.");
            if (scene.isDirty)
                throw new InvalidOperationException("Save/review the existing Street scene changes before audio configuration.");
            RequireCheckout();
            var player = Find<CompactDistrictTestPlayer>(scene).Single();
            var q1 = Find<Q1DeliveryController>(scene).Single();
            if (Find<AudioListener>(scene).Length != 1)
                throw new InvalidOperationException("Street needs its existing single AudioListener; none will be generated.");
            var clips = ClipPaths.Select(path => AssetDatabase.LoadAssetAtPath<AudioClip>(path)).ToArray();
            if (clips.Any(clip => clip == null))
                throw new InvalidOperationException("Import the three Street wav files before configuration.");
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer == null) throw new InvalidOperationException("The existing H1 audio Mixer is missing.");
            var groups = mixer.FindMatchingGroups("").ToDictionary(group => group.name);
            foreach (string bus in new[] { "MUSIC", "AMBIENT", "SFX", "VO", "PA" })
                if (!groups.ContainsKey(bus)) throw new InvalidOperationException("H1 Mixer is missing " + bus);
            var existingAudio = Find<StreetAudioFeedback>(scene);
            var existingRouters = Find<SharedAudioRouter>(scene);
            if (existingAudio.Length > 1 || existingRouters.Length > 1)
                throw new InvalidOperationException("Review the duplicate Street feedback/Router before configuration.");

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure Street delivered sounds");
            var audioObject = existingAudio.Length == 1 ? existingAudio[0].gameObject : Child("Street Audio", null);
            var audio = Component<StreetAudioFeedback>(audioObject);
            var router = existingRouters.Length == 1 ? existingRouters[0] : Component<SharedAudioRouter>(audioObject);
            Undo.RecordObject(router, "Assign existing H1 audio groups");
            router.mixer = mixer;
            router.music = groups["MUSIC"]; router.ambient = groups["AMBIENT"];
            router.sfx = groups["SFX"]; router.vo = groups["VO"]; router.pa = groups["PA"];
            Undo.RecordObject(audio, "Bind three delivered sounds");
            audio.router = router;
            audio.playerWalk = clips[0]; audio.doorKnock = clips[1];
            audio.doorOpen = clips[2];
            audio.walkingSource = Source(audio.transform, "SFX Player Walk", groups["SFX"], clips[0], audio.walkVolume, audio.walkPitch);
            Undo.RecordObject(player, "Bind Street movement audio"); player.audioFeedback = audio;
            Undo.RecordObject(q1, "Bind Street door and dialogue audio"); q1.audioFeedback = audio;
            foreach (var changed in new UnityEngine.Object[] { audio, router, player, q1 }) EditorUtility.SetDirty(changed);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(undoGroup);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Street scene did not save.");
            UnityEngine.Debug.Log("Street sounds configured: three SFX clips; one feedback, one Router, one saved walk loop source. Door sources belong to runtime feedback. Existing audio tuning preserved.", audio);
        }

        private static T[] Find<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static GameObject Child(string name, Transform parent)
        {
            var child = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(child, "Add Street audio object");
            if (parent != null) child.transform.SetParent(parent, false);
            return child;
        }

        private static T Component<T>(GameObject owner) where T : Component =>
            owner.GetComponent<T>() != null ? owner.GetComponent<T>() : Undo.AddComponent<T>(owner);

        private static AudioSource Source(Transform parent, string name, AudioMixerGroup group,
            AudioClip clip, float volume, float pitch)
        {
            var child = parent.Find(name);
            var source = Component<AudioSource>(child != null ? child.gameObject : Child(name, parent));
            Undo.RecordObject(source, "Configure dedicated Street audio source");
            source.clip = clip; source.outputAudioMixerGroup = group;
            source.loop = true; source.playOnAwake = false; source.ignoreListenerPause = false;
            source.spatialBlend = 0f; source.dopplerLevel = 0f;
            source.volume = volume; source.pitch = pitch;
            EditorUtility.SetDirty(source);
            return source;
        }

        private static void RequireCheckout()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string path = Path.GetFullPath(Path.Combine(projectRoot, ScenePath));
            var start = new ProcessStartInfo("p4", "fstat -T action \"" + path + "\"") {
                WorkingDirectory = projectRoot, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            if (string.IsNullOrEmpty(start.EnvironmentVariables["P4CONFIG"]))
                start.EnvironmentVariables["P4CONFIG"] = "p4config.txt";
            using (var process = Process.Start(start))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd(); process.WaitForExit();
                if (process.ExitCode != 0 || !output.Split('\n').Any(line => line.Trim() == "... action edit"))
                    throw new InvalidOperationException("Street scene must already be checked out with p4 edit. " + error);
            }
        }
    }
}
#endif
