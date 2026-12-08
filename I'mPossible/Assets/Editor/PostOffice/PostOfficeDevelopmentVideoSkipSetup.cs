using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class PostOfficeDevelopmentVideoSkipSetup
    {
        [MenuItem("Tools/PostOffice/Configure development video skip")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new System.InvalidOperationException("Open PostOffice outside Play Mode first.");
            var opening = UnityEngine.Object.FindFirstObjectByType<S1OpeningController>();
            var chapter = UnityEngine.Object.FindFirstObjectByType<PostOfficeChapterOneController>();
            if (opening == null || chapter == null || chapter.controlGate == null)
                throw new System.InvalidOperationException("The existing office opening, chapter and control gate are required.");
            var skip = opening.GetComponent<PostOfficeDevelopmentVideoSkip>();
            if (skip == null) skip = Undo.AddComponent<PostOfficeDevelopmentVideoSkip>(opening.gameObject);
            Undo.RecordObject(skip, "Configure development video skip");
            skip.opening = opening; skip.chapter = chapter; skip.controlGate = chapter.controlGate;
            skip.enableDevelopmentSkip = true;
            EditorUtility.SetDirty(skip);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("PostOffice save failed.");
        }
    }
}
