#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class ChapterOneAdditionalAudioSetup
    {
        public const string RootName = "Chapter One Additional Audio";

        [MenuItem("ImPossible/PostOffice/H3/Configure delivered clock phone and rain sounds")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode before configuring sounds.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice before saving audio references.");

            var chapter = FindOne<PostOfficeChapterOneController>(scene);
            var clock = FindOne<S1TimePassage>(scene);
            var stayPhone = FindOne<PostOfficeS02PhoneMessage>(scene);
            var fridayPhone = FindOne<PostOfficeS04PhoneMessage>(scene);
            var week = FindOne<PostOfficeWeekController>(scene);
            var router = FindOne<SharedAudioRouter>(scene);
            if (!router.IsConfigured) throw new InvalidOperationException("Keep the existing H1 audio mixer and its five groups.");
            var clockClip = Clip("01_Clock_Hands_Rotating.wav");
            var vibrationClip = Clip("02_Old_Mobile_Phone_Vibrating.wav");
            var pickupClip = Clip("03_Picking_Up_the_Phone.wav");
            var rainClip = Clip("05_Rain_and_Thunder_Outside_the_Window_Seamless.wav");

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure delivered chapter-one audio");
            var root = chapter.transform.Find(RootName);
            if (root == null)
            {
                var obj = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(obj, "Create dedicated chapter audio");
                obj.transform.SetParent(chapter.transform, false);
                root = obj.transform;
            }
            var audio = root.GetComponent<PostOfficeChapterOneAudio>();
            if (audio == null) audio = Undo.AddComponent<PostOfficeChapterOneAudio>(root.gameObject);
            Undo.RecordObject(audio, "Bind delivered sounds to existing state");
            audio.chapter = chapter; audio.timePassage = clock;
            audio.stayPhone = stayPhone; audio.fridayPhone = fridayPhone;
            audio.week = week; audio.router = router;
            audio.clockHands = clockClip; audio.phoneVibration = vibrationClip;
            audio.phonePickup = pickupClip; audio.rainThunder = rainClip;
            audio.clockSource = Source(root, "SFX Clock Hands", router.sfx, clockClip, true, audio.clockVolume);
            audio.stayVibrationSource = Source(root, "SFX S02 Phone Vibration", router.sfx, vibrationClip, true, audio.vibrationVolume);
            audio.fridayVibrationSource = Source(root, "SFX S04 Phone Vibration", router.sfx, vibrationClip, true, audio.vibrationVolume);
            audio.pickupSource = Source(root, "SFX Phone Pickup", router.sfx, pickupClip, false, audio.pickupVolume);
            audio.rainSource = Source(root, "AMBIENT Wednesday Rain Thunder", router.ambient, rainClip, true, audio.rainVolume);
            EditorUtility.SetDirty(audio);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save chapter-one audio references.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured clock rotation, both phone interactions and Wednesday rain/thunder on the existing H1 buses.", audio);
        }

        private static T FindOne<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).Single();

        private static AudioClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PostOffice/Sound/" + name);
            if (clip == null) throw new FileNotFoundException("Import the delivered recording before configuring: " + name);
            return clip;
        }

        private static AudioSource Source(Transform parent, string name, AudioMixerGroup bus, AudioClip clip, bool loop, float level)
        {
            if (parent.Cast<Transform>().Count(t => t.name == name) > 1)
                throw new InvalidOperationException("Keep only one dedicated source named " + name);
            var child = parent.Find(name);
            if (child == null)
            {
                var obj = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(obj, "Create dedicated source");
                obj.transform.SetParent(parent, false);
                child = obj.transform;
            }
            var source = child.GetComponent<AudioSource>();
            if (source == null)
            {
                source = Undo.AddComponent<AudioSource>(child.gameObject);
                source.volume = Mathf.Clamp01(level);
            }
            Undo.RecordObject(source, "Bind clip and existing mixer group");
            source.playOnAwake = false; source.loop = loop; source.spatialBlend = 0f;
            source.clip = clip; source.outputAudioMixerGroup = bus;
            EditorUtility.SetDirty(source);
            return source;
        }
    }
}
#endif
