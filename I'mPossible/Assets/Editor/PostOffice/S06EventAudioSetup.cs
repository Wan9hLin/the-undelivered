#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H4;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class S06EventAudioSetup
    {
        public const string RootName = "S06 Event Audio";

        [MenuItem("ImPossible/PostOffice/H4/Configure S06 event sounds")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play before configuring S06 sounds.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice before saving S06 sounds.");
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).ToArray();
            var owner = all.OfType<PostOfficeS06Controller>().Single();
            var router = all.OfType<SharedAudioRouter>().Single();
            if (!router.IsConfigured || owner.supervisor == null || owner.bagFlap == null)
                throw new InvalidOperationException("Keep the current S06 supervisor, bag and audio mixer references.");
            var stepA = Clip("S06_Supervisor_Footstep_A.wav");
            var stepB = Clip("S06_Supervisor_Footstep_B.wav");
            var bag = Clip("S06_Bag_Open.wav");
            var door = Clip("SFX_DOOR_OPEN.wav");
            var voiceOne = Clip("Supervisor_1.wav");
            var voiceTwo = Clip("Supervisor_2.wav");
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure S06 event sounds");
            var root = Child(owner.transform, RootName);
            var audio = root.GetComponent<PostOfficeS06EventAudio>();
            bool created = audio == null;
            if (created) audio = Undo.AddComponent<PostOfficeS06EventAudio>(root.gameObject);
            Undo.RecordObject(audio, "Bind S06 sounds");
            audio.owner = owner; audio.router = router;
            if (created) { audio.stepA = stepA; audio.stepB = stepB; audio.bagOpen = bag; }
            if (audio.doorOpen == null) audio.doorOpen = door;
            audio.supervisorSource = Source(root, "SFX S06 Supervisor Feet", router, audio.stepA, audio.stepVolume);
            audio.bagSource = Source(root, "SFX S06 Bag Open", router, audio.bagOpen, audio.bagVolume);
            audio.doorSource = Source(root, "SFX S06 Exit Door", router, audio.doorOpen, audio.doorVolume);
            audio.supervisorLineOne = voiceOne; audio.supervisorLineTwo = voiceTwo;
            audio.voiceSource = Source(root, "VO S06 Supervisor", router, null, audio.voiceVolume, SharedAudioBus.VO);
            audio.supervisorSource.transform.position = owner.supervisor.position + Vector3.up * .12f;
            audio.bagSource.transform.position = owner.bagFlap.position;
            audio.doorSource.transform.position = owner.door.knob.position;
            EditorUtility.SetDirty(audio);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save S06 sound references.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured S06 event sounds and the supervisor voice source.", audio);
        }

        private static AudioClip Clip(string name) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PostOffice/Sound/" + name) ??
            throw new FileNotFoundException("Import selected S06 sound: " + name);
        private static Transform Child(Transform parent, string name)
        {
            if (parent.Cast<Transform>().Count(t => t.name == name) > 1)
                throw new InvalidOperationException("Duplicate S06 audio object: " + name);
            var result = parent.Find(name);
            if (result != null) return result;
            var obj = new GameObject(name); Undo.RegisterCreatedObjectUndo(obj, "Create S06 sound object");
            obj.transform.SetParent(parent, false); return obj.transform;
        }
        private static AudioSource Source(Transform parent, string name, SharedAudioRouter router, AudioClip clip,
            float volume, SharedAudioBus bus = SharedAudioBus.SFX)
        {
            var child = Child(parent, name);
            var source = child.GetComponent<AudioSource>();
            if (source == null)
            {
                source = Undo.AddComponent<AudioSource>(child.gameObject);
                source.volume = volume; source.minDistance = 3.5f; source.maxDistance = 18f;
                source.rolloffMode = AudioRolloffMode.Linear;
            }
            Undo.RecordObject(source, "Route S06 sound source");
            source.clip = clip; source.loop = source.playOnAwake = false;
            source.spatialBlend = bus == SharedAudioBus.VO ? 0f : 1f; source.dopplerLevel = 0f;
            source.outputAudioMixerGroup = router.Group(bus); EditorUtility.SetDirty(source); return source;
        }
    }
}
#endif
