#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using ImPossible.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>One-time, guarded authoring of V05 and the Chapter One exit.</summary>
    public static class H3FinaleSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string ResourceDir = "Assets/PostOffice/H3/";
        private const string VideoPath = ResourceDir + "V05.asset";
        private const string TrackPath = ResourceDir + "V05Captions.asset";

        [MenuItem("ImPossible/PostOffice/H3/Configure V05 and final chapter stamp")]
        public static void Configure()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(ScenePath) & FileAttributes.ReadOnly) != 0 ||
                !AssetDatabase.IsOpenForEdit(ScenePath, StatusQueryOptions.ForceUpdate))
                throw new InvalidOperationException("Check out PostOffice.unity in Perforce before V05 setup.");
            var chapter = scene.GetRootGameObjects().SelectMany(g =>
                g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var root = chapter.gameObject;
            if (root.GetComponent<PostOfficeFinaleController>() != null ||
                AssetDatabase.LoadMainAssetAtPath(VideoPath) != null ||
                AssetDatabase.LoadMainAssetAtPath(TrackPath) != null)
                throw new InvalidOperationException("V05 already has a controller or asset. Inspect the existing setup.");
            var week = root.GetComponent<PostOfficeWeekController>();
            var evening = root.GetComponent<PostOfficeS02Controller>();
            var presentation = root.transform.Find("Presentation");
            var presenter = chapter.sequencePresenter;
            var font = chapter.opening != null ? chapter.opening.videoFont : null;
            if (week == null || evening == null || presentation == null || presenter == null ||
                presenter.panel == null || font == null || chapter.playerModes == null ||
                chapter.controlGate == null || chapter.doorViewPose == null || chapter.finalStampViewPose == null ||
                !AssetDatabase.IsValidFolder(ResourceDir.TrimEnd('/')))
                throw new InvalidOperationException("Configure the V04 return, S04 week and office poses before V05.");

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure H3 V05 and Chapter One exit");

            var video = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
            video.sequenceId = "V05";
            video.titleText = "V05 / VIDEO PLACEHOLDER";
            video.duration = chapter.config.video05Seconds;
            video.fadeOutSeconds = 0f; // The last movie frame cuts directly to the prepared desk.
            AssetDatabase.CreateAsset(video, VideoPath);

            var captions = ScriptableObject.CreateInstance<PostOfficeCaptionTimeline>();
            captions.sequenceId = "V05";
            captions.captions = new[]
            {
                Cue(3f, 4.5f, "DLG_S04_01"), Cue(4.5f, 6f, "DLG_S04_02"),
                Cue(6f, 7.5f, "DLG_S04_03"), Cue(7.5f, 9f, "DLG_S04_04"),
                Cue(9f, 12f, "DLG_S04_05"),
                Cue(15f, 17f, "DLG_S04_06"), Cue(17f, 18.5f, "DLG_S04_07"),
                Cue(18.5f, 20f, "DLG_S04_08"), Cue(20f, 22f, "DLG_S04_09"),
                Cue(22f, 24f, "DLG_S04_10"), Cue(24f, 26f, "DLG_S04_11")
            };
            // Production markers only. They are not text keys and never steer the Unity camera.
            captions.props = new[]
            {
                Cue(12f, 13f, "SHOT_CLOCK"), Cue(13f, 14f, "SHOT_DESK"),
                Cue(14f, 15f, "SHOT_EMILIA")
            };
            AssetDatabase.CreateAsset(captions, TrackPath);

            var caption = Label("S04 V05 Absolute Subtitle", presenter.panel.transform, font, 30f,
                new Vector2(.12f, .06f), new Vector2(.88f, .20f));
            var coverObject = new GameObject("S04 Final Blackout", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(coverObject, "Add S04 final blackout");
            coverObject.transform.SetParent(presentation, false);
            coverObject.transform.SetAsLastSibling();
            Rect((RectTransform)coverObject.transform, Vector2.zero, Vector2.one);
            var cover = Undo.AddComponent<Image>(coverObject);
            cover.color = Color.black; cover.raycastTarget = false;
            coverObject.SetActive(false);

            var runtime = Undo.AddComponent<PostOfficeFinaleController>(root);
            runtime.chapter = chapter; runtime.week = week; runtime.evening = evening;
            runtime.modes = chapter.playerModes; runtime.opening = chapter.opening;
            runtime.controlGate = chapter.controlGate; runtime.presenter = presenter;
            runtime.video05 = video; runtime.video05Captions = captions;
            runtime.videoCaption = caption; runtime.exitCover = cover;
            EditorUtility.SetDirty(runtime);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("PostOffice scene did not save after V05 setup.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured V05 30-second placeholder, one automatic final stamp and one-second Chapter One exit.");
        }

        private static PostOfficeCaptionTimeline.Cue Cue(float start, float end, string key) =>
            new PostOfficeCaptionTimeline.Cue(start, end, key);

        private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size,
            Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Add " + name);
            go.transform.SetParent(parent, false);
            Rect((RectTransform)go.transform, min, max);
            var label = Undo.AddComponent<TextMeshProUGUI>(go);
            label.font = font; label.fontSize = size; label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white; label.raycastTarget = false; label.text = "";
            return label;
        }

        private static void Rect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
#endif
