using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H5;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class H5S10EntrySetup
    {
        [MenuItem("ImPossible/PostOffice/H5/Configure S10 Entry")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != PostOfficeS10Entry.ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before configuring S10.");
            var chapter = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            if (chapter.opening == null || chapter.controlGate == null || chapter.playerModes == null)
                throw new InvalidOperationException("Keep the existing chapter opening, control gate and player-mode references.");
            var owner = chapter.GetComponent<PostOfficeS10Controller>();
            if (owner == null) owner = Undo.AddComponent<PostOfficeS10Controller>(chapter.gameObject);
            Undo.RecordObject(owner, "Configure S10 entry");
            owner.chapter = chapter;
            owner.opening = chapter.opening;
            owner.playerModes = chapter.playerModes;
            owner.controlGate = chapter.controlGate;
            owner.environment = chapter.GetComponent<PostOfficeS02Controller>();
            owner.scenePresentation = chapter.GetComponent<PostOfficeS10Scene>();
            if (owner.scenePresentation == null || owner.scenePresentation.fifthBasketEntry == null ||
                owner.scenePresentation.fifthBasketLanding == null)
                throw new InvalidOperationException("Configure the existing S10 scene props and fifth-basket anchors first.");
            if (owner.config == null) owner.config = new PostOfficeS10Config();
            owner.config.CreateAuthoredOrder(chapter.opening.letters, new System.Random(0));
            EditorUtility.SetDirty(owner);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save PostOffice S10 entry.");
            Debug.Log("S10 entry configured. Select S10 in the chapter's Editor Play Start to preview; the original selection and art placement were preserved.", owner);
        }
    }
}
