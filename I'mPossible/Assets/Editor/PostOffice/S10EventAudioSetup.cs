#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H5;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class S10EventAudioSetup
    {
        public const string RootName = "S10 Event Audio";
        [MenuItem("ImPossible/PostOffice/H5/Configure S10 event sounds")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != PostOfficeS10Entry.ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play before configuring S10 sounds.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice before saving S10 sounds.");
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            var coworker = all.OfType<PostOfficeS10Coworker>().Single();
            var router = coworker.owner.opening.audioFeedback.router;
            if (!router.IsConfigured || coworker.tickSource == null || coworker.scene.coworker == null)
                throw new InvalidOperationException("Keep the existing S10 coworker, clock and routed audio references.");
            var tick = Clip("S10_Clock_Loop.wav");
            var a = Clip("S06_Supervisor_Footstep_A.wav"); var b = Clip("S06_Supervisor_Footstep_B.wav");
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure S10 event sounds");
            var root = Child(coworker.owner.transform, RootName);
            var audio = root.GetComponent<PostOfficeS10EventAudio>();
            bool created = audio == null;
            if (created) audio = Undo.AddComponent<PostOfficeS10EventAudio>(root.gameObject);
            Undo.RecordObject(audio, "Bind S10 feet"); audio.coworker = coworker;
            if (created) { audio.stepA = a; audio.stepB = b; }
            var child = Child(root, "SFX S10 Coworker Feet");
            var source = child.GetComponent<AudioSource>();
            if (source == null)
            {
                source = Undo.AddComponent<AudioSource>(child.gameObject); source.volume = audio.volume;
                source.minDistance = 3.5f; source.maxDistance = 18f; source.rolloffMode = AudioRolloffMode.Linear;
            }
            Undo.RecordObject(source, "Route S10 feet");
            source.clip = audio.stepA; source.loop = source.playOnAwake = false;
            source.spatialBlend = 1f; source.dopplerLevel = 0f; source.outputAudioMixerGroup = router.sfx;
            source.transform.position = coworker.scene.coworker.transform.position + Vector3.up * .12f;
            audio.source = source;
            Undo.RecordObject(coworker, "Bind supplied clock recording");
            Undo.RecordObject(coworker.tickSource, "Route supplied clock recording");
            if (coworker.tickClip == null) coworker.tickClip = tick;
            coworker.tickSource.clip = coworker.tickClip;
            coworker.tickSource.loop = true; coworker.tickSource.playOnAwake = false;
            coworker.tickSource.spatialBlend = 0f; coworker.tickSource.dopplerLevel = 0f;
            coworker.tickSource.outputAudioMixerGroup = router.sfx;
            EditorUtility.SetDirty(source); EditorUtility.SetDirty(audio);
            EditorUtility.SetDirty(coworker); EditorUtility.SetDirty(coworker.tickSource);
            Undo.FlushUndoRecordObjects(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save S10 sound references.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured S10 approach footsteps and the supplied clock loop without changing models or routes.", audio);
        }
        private static AudioClip Clip(string name) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/PostOffice/Sound/" + name) ??
            throw new FileNotFoundException("Import selected S10 sound: " + name);
        private static Transform Child(Transform parent, string name)
        {
            if (parent.Cast<Transform>().Count(t => t.name == name) > 1)
                throw new InvalidOperationException("Duplicate S10 audio object: " + name);
            var found = parent.Find(name); if (found != null) return found;
            var obj = new GameObject(name); Undo.RegisterCreatedObjectUndo(obj, "Create S10 sound object");
            obj.transform.SetParent(parent, false); return obj.transform;
        }
    }
}
#endif
