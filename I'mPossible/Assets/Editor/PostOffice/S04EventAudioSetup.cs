#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class S04EventAudioSetup
    {
        public const string RootName = "S04 Tuesday Event Audio";

        [MenuItem("ImPossible/PostOffice/H3/Configure S04 Tuesday event sounds")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play before configuring Tuesday sounds.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice before saving event sounds.");
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true)).ToArray();
            var week = all.OfType<PostOfficeWeekController>().Single();
            var coworkers = all.OfType<PostOfficeWeekCoworkers>().Single();
            var router = all.OfType<SharedAudioRouter>().Single();
            if (!router.IsConfigured || coworkers.actors.Length != 2 || coworkers.door == null)
                throw new InvalidOperationException("Keep the existing routed mixer, two actors and door.");
            var a = Clip("S04_NPC_Footstep_A.wav");
            var b = Clip("S04_NPC_Footstep_B.wav");
            var open = Clip("SFX_DOOR_OPEN.wav");
            var close = Clip("CloseDoor.wav");

            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure S04 Tuesday event sounds");
            var root = week.transform.Find(RootName);
            if (root == null)
            {
                var obj = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(obj, "Create Tuesday audio root");
                obj.transform.SetParent(week.transform, false); root = obj.transform;
            }
            var audio = root.GetComponent<PostOfficeS04EventAudio>();
            bool created = audio == null;
            if (created) audio = Undo.AddComponent<PostOfficeS04EventAudio>(root.gameObject);
            Undo.RecordObject(audio, "Bind Tuesday sound sources");
            audio.week = week; audio.coworkers = coworkers; audio.router = router;
            if (audio.stepA == null) audio.stepA = a;
            if (audio.stepB == null) audio.stepB = b;
            if (audio.doorOpen == null) audio.doorOpen = open;
            if (audio.doorClose == null) audio.doorClose = close;
            if (created) audio.conversation = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PostOffice/Sound/S04_CoworkerMurmur.wav");
            audio.conversationSource = Source(root, "AMBIENT Tuesday Conversation", router.ambient, audio.conversation, true, audio.conversationVolume);
            audio.actorASource = Source(root, "SFX Tuesday Clerk A Feet", router.sfx, audio.stepA, false, audio.stepVolume);
            audio.actorBSource = Source(root, "SFX Tuesday Clerk B Feet", router.sfx, audio.stepB, false, audio.stepVolume);
            audio.doorSource = Source(root, "SFX Tuesday Door", router.sfx, audio.doorOpen, false, audio.doorVolume);
            audio.actorASource.transform.position = coworkers.actors[0].root.position + Vector3.up * .12f;
            audio.actorBSource.transform.position = coworkers.actors[1].root.position + Vector3.up * .12f;
            audio.conversationSource.transform.position = (coworkers.actors[0].root.position + coworkers.actors[1].root.position) * .5f + Vector3.up * 1.35f;
            audio.doorSource.transform.position = coworkers.door.knob.position;
            EditorUtility.SetDirty(audio);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save S04 event audio references.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured Tuesday's optional conversation, two independent NPC feet and door on the existing mixer buses.", audio);
        }

        private static AudioClip Clip(string name) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PostOffice/Sound/" + name) ??
            throw new FileNotFoundException("Import the selected S04 sound: " + name);

        private static AudioSource Source(Transform root, string name, AudioMixerGroup bus, AudioClip clip, bool loop, float volume)
        {
            if (root.Cast<Transform>().Count(t => t.name == name) > 1) throw new InvalidOperationException("Duplicate S04 source " + name);
            var child = root.Find(name);
            if (child == null)
            {
                var obj = new GameObject(name); Undo.RegisterCreatedObjectUndo(obj, "Create S04 dedicated source");
                obj.transform.SetParent(root, false); child = obj.transform;
            }
            var source = child.GetComponent<AudioSource>();
            if (source == null)
            {
                source = Undo.AddComponent<AudioSource>(child.gameObject);
                source.volume = volume; source.minDistance = 6f; source.maxDistance = 30f;
                source.rolloffMode = AudioRolloffMode.Linear;
            }
            Undo.RecordObject(source, "Route S04 event source");
            source.clip = clip; source.loop = loop; source.playOnAwake = false;
            source.spatialBlend = 1f; source.dopplerLevel = 0f; source.outputAudioMixerGroup = bus;
            EditorUtility.SetDirty(source); return source;
        }
    }
}
#endif
