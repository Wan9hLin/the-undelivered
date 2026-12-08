#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.H4;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace ImPossible.PostOffice.Editor
{
    public static class H4V06BridgeSetup
    {
        [MenuItem("ImPossible/PostOffice/H4/Configure S05 V06 to S06")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before configuring H4.");
            var chapter = scene.GetRootGameObjects().SelectMany(sceneRoot =>
                sceneRoot.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var finale = chapter.GetComponent<PostOfficeFinaleController>();
            var oldExit = scene.GetRootGameObjects().SelectMany(sceneRoot =>
                sceneRoot.GetComponentsInChildren<PostOfficePlaytestExit>(true)).Single();
            var skip = scene.GetRootGameObjects().SelectMany(sceneRoot =>
                sceneRoot.GetComponentsInChildren<PostOfficeDevelopmentVideoSkip>(true)).Single();
            var clip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/PostOffice/Video/V06_final.mp4");
            if (clip == null || clip.frameCount == 0 || finale == null || chapter.controlGate == null || chapter.opening == null)
                throw new InvalidOperationException("The imported V06 and existing H3 services are required.");

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure H4 S05 V06 to S06");
            var root = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "H4 V06 Temporary Bridge");
            if (root == null)
            {
                root = new GameObject("H4 V06 Temporary Bridge");
                Undo.RegisterCreatedObjectUndo(root, "Create H4 V06 bridge");
            }
            var bridge = root.GetComponent<PostOfficeS05V06Bridge>();
            if (bridge == null) bridge = Undo.AddComponent<PostOfficeS05V06Bridge>(root);
            var presenter = root.GetComponent<SharedSequencePresenter>();
            if (presenter == null) presenter = Undo.AddComponent<SharedSequencePresenter>(root);
            var playback = root.GetComponent<S1VideoPlayback>();
            if (playback == null) playback = Undo.AddComponent<S1VideoPlayback>(root);
            var canvasTransform = root.transform.Find("V06 Canvas");
            if (canvasTransform == null)
            {
                var canvasObject = new GameObject("V06 Canvas", typeof(RectTransform), typeof(Canvas),
                    typeof(UnityEngine.UI.CanvasScaler));
                Undo.RegisterCreatedObjectUndo(canvasObject, "Create V06 surface");
                canvasObject.transform.SetParent(root.transform, false);
                canvasTransform = canvasObject.transform;
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 4500;
                var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280f, 720f); scaler.matchWidthOrHeight = .5f;
            }
            var panel = canvasTransform.Find("Video Panel");
            if (panel == null)
            {
                var panelObject = new GameObject("Video Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                Undo.RegisterCreatedObjectUndo(panelObject, "Create V06 panel");
                panelObject.transform.SetParent(canvasTransform, false);
                panel = panelObject.transform;
                var rect = (RectTransform)panel;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var image = panelObject.GetComponent<UnityEngine.UI.Image>();
                image.color = Color.black; image.raycastTarget = false;
            }
            foreach (var item in new UnityEngine.Object[] { bridge, presenter, playback, oldExit, skip })
                Undo.RecordObject(item, "Bind H4 S05 videos");
            var legacyStill = panel.Find("V07 Empty House");
            if (legacyStill != null) Undo.DestroyObjectImmediate(legacyStill.gameObject);
            bridge.enableChapterTwoEntry = true;
            bridge.chapter = chapter; bridge.finale = finale; bridge.opening = chapter.opening;
            bridge.controlGate = chapter.controlGate; bridge.presenter = presenter; bridge.playback = playback;
            bridge.video06Clip = clip;
            presenter.controlGate = chapter.controlGate;
            presenter.panel = panel.gameObject;
            presenter.background = panel.GetComponent<UnityEngine.UI.Image>();
            presenter.stillImage = null;
            presenter.title = presenter.subtitle = null;
            presenter.progress = null;
            presenter.viewCamera = chapter.sequencePresenter.viewCamera;
            panel.gameObject.SetActive(false);
            oldExit.enableTemporaryExit = false;
            skip.chapterTwo = bridge;
            foreach (var item in new UnityEngine.Object[] { bridge, presenter, playback, oldExit, skip })
            {
                EditorUtility.SetDirty(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            Undo.CollapseUndoOperations(undoGroup); Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save H4 references.");
            Debug.Log("H4 S05 configured: final stamp -> V06 -> covered S06 handoff. No empty-house placeholder or street loading.", bridge);
        }
    }
}
#endif
