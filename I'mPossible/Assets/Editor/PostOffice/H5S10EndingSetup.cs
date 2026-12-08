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
    public static class H5S10EndingSetup
    {
        [MenuItem("ImPossible/PostOffice/H5/Configure S10 Ending")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != PostOfficeS10Entry.ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var owner = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PostOfficeS10Controller>(true)).Single();
            var route = owner.scenePresentation.pullbackRoute;
            if (route == null || route.Length != 3 || route.Any(t => t == null) || owner.coworkerPresentation == null)
                throw new InvalidOperationException("Keep the three existing S10 camera anchors and coworker.");
            var ending = owner.GetComponent<PostOfficeS10Ending>();
            if (ending == null) ending = Undo.AddComponent<PostOfficeS10Ending>(owner.gameObject);
            Undo.RecordObject(owner, "Bind S10 ending"); Undo.RecordObject(ending, "Configure S10 ending");
            ending.owner = owner; owner.endingPresentation = ending;
            // Configure S10 Later Cinematic authors the initial anchors. Keep the saved composition here.
            if (!ending.PreparePath()) throw new InvalidOperationException("S10 ending path is invalid.");
            EditorUtility.SetDirty(owner); EditorUtility.SetDirty(ending);
            Undo.FlushUndoRecordObjects(); EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save PostOffice.");
            Debug.Log("Bound the S10 ending presenter and validated its existing pullback anchors.", owner);
        }
    }
}
