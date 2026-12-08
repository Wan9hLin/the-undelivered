using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.Common;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H4;
using ImPossible.PostOffice.H5;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class PostOfficeStartMenuSetup
    {
        [MenuItem("ImPossible/PostOffice/Configure Start Menu")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != PostOfficeS10Entry.ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before configuring its start menu.");
            var chapter = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var ending = chapter.GetComponent<PostOfficeS10Controller>();
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PostalOfficeART/Storyboard/V03/01.png");
            if (chapter.opening == null || chapter.controlGate == null || ending == null ||
                ending.endingPresentation == null || background == null)
                throw new InvalidOperationException("Keep the configured opening, control gate, S10 ending and office storyboard first.");
            var menu = chapter.GetComponent<PostOfficeStartMenu>();
            if (menu == null) menu = Undo.AddComponent<PostOfficeStartMenu>(chapter.gameObject);
            Undo.RecordObject(menu, "Configure PostOffice start menu");
            menu.chapter = chapter;
            menu.epilogue = ending;
            menu.background = background;
            EditorUtility.SetDirty(menu);
            var pause = chapter.GetComponent<PostOfficePauseMenu>();
            if (pause == null) pause = Undo.AddComponent<PostOfficePauseMenu>(chapter.gameObject);
            Undo.RecordObject(pause, "Configure PostOffice pause menu");
            pause.chapter = chapter;
            pause.startMenu = menu;
            pause.chapterTwo = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PostOfficeS06Controller>(true)).SingleOrDefault();
            EditorUtility.SetDirty(pause);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save PostOffice start menu.");
            Debug.Log("PostOffice menus configured. FromBeginning shows Play / Quit; Esc pauses gameplay with Resume / Quit. S04, S10 and formal S10 arrivals stay direct. Existing art and preview selections were preserved.", menu);
        }
    }
}
