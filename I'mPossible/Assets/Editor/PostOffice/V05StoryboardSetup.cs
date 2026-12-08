#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Installs the Saturday-night stills on the original thirty-second V05 clock.</summary>
    public static class V05StoryboardSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string TimelinePath = "Assets/PostOffice/H3/V05Storyboard.asset";
        private const string CaptionsPath = "Assets/PostOffice/H3/V05Captions.asset";

        [MenuItem("ImPossible/PostOffice/Configure V05 storyboard")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode before configuring V05.");
            Editable(ScenePath); Editable(TimelinePath); Editable(CaptionsPath);
            var finale = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<PostOfficeFinaleController>(true)).Single();
            var captions = AssetDatabase.LoadAssetAtPath<PostOfficeCaptionTimeline>(CaptionsPath);
            if (finale.presenter == null || finale.presenter.panel == null || finale.video05 == null ||
                finale.videoCaption == null || finale.video05Captions != captions || captions == null)
                throw new InvalidOperationException("Keep the existing finale and caption bindings before installing V05.");
            if (Mathf.Abs(finale.video05.duration - 30f) > .001f || Mathf.Abs(finale.video05.fadeOutSeconds) > .001f)
                throw new InvalidOperationException("This storyboard expects the existing 30-second V05 with a direct cut.");

            var files = new[] { 1, 2, 3, 4, 6, 5, 7, 8, 9 };
            var times = new[] { 0f, 6f, 9f, 12f, 13f, 14f, 17.5f, 22.5f, 26.5f, 30f };
            var frames = new PostOfficeStoryboardTimeline.Frame[files.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                string path = $"Assets/PostalOfficeART/Storyboard/V05/{files[i]:00}.png";
                var image = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (image == null || importer == null) throw new FileNotFoundException("Missing authored storyboard", path);
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                if (width <= 0 || height <= 0) throw new InvalidOperationException("Storyboard source dimensions are unavailable: " + path);
                frames[i] = new PostOfficeStoryboardTimeline.Frame
                { start = times[i], end = times[i + 1], image = image, aspectRatio = (float)width / height };
            }

            var timeline = AssetDatabase.LoadAssetAtPath<PostOfficeStoryboardTimeline>(TimelinePath);
            if (timeline == null)
            {
                if (File.Exists(TimelinePath)) throw new InvalidOperationException("The target timeline path already contains a different asset.");
                timeline = ScriptableObject.CreateInstance<PostOfficeStoryboardTimeline>();
                AssetDatabase.CreateAsset(timeline, TimelinePath);
            }
            Undo.RecordObject(timeline, "Configure V05 authored frames");
            timeline.sequenceId = "V05"; timeline.frames = frames;
            if (!timeline.IsValidFor("V05", 30f, out string reason)) throw new InvalidOperationException(reason);
            EditorUtility.SetDirty(timeline);

            Undo.RecordObject(captions, "Align V05 captions to the delivered script");
            captions.captions = new[]
            {
                Cue(3f, 4.3f, "DLG_S04_01"), Cue(4.5f, 5.8f, "DLG_S04_02"),
                Cue(6.1f, 7.3f, "DLG_S04_03"), Cue(7.5f, 8.8f, "DLG_S04_04"),
                Cue(9.8f, 11.4f, "DLG_S04_05"), Cue(15.1f, 17.3f, "DLG_S04_06"),
                Cue(17.7f, 18.5f, "DLG_S04_07"), Cue(18.7f, 20.1f, "DLG_S04_08"),
                Cue(20.3f, 22.3f, "DLG_S04_09"), Cue(22.7f, 24.5f, "DLG_S04_10"),
                Cue(25.1f, 26.1f, "DLG_S04_11")
            };
            // Keep the original shot beats; these production keys are not dialogue.
            captions.props = new[] { Cue(12f, 13f, "SHOT_CLOCK"), Cue(13f, 14f, "SHOT_DESK"), Cue(14f, 15f, "SHOT_EMILIA") };
            EditorUtility.SetDirty(captions);

            var panel = finale.presenter.panel.transform;
            var viewport = panel.Find("V05 Storyboard Viewport");
            if (viewport == null) viewport = New("V05 Storyboard Viewport", panel).transform;
            Anchors((RectTransform)viewport, new Vector2(0f, .22f), Vector2.one);
            viewport.SetAsFirstSibling();
            var picture = viewport.Find("Frame");
            if (picture == null) picture = New("Frame", viewport).transform;
            Anchors((RectTransform)picture, Vector2.zero, Vector2.one);
            var raw = picture.GetComponent<RawImage>() ?? Undo.AddComponent<RawImage>(picture.gameObject);
            raw.raycastTarget = false; raw.color = Color.white; raw.texture = null;
            var fitter = picture.GetComponent<AspectRatioFitter>() ?? Undo.AddComponent<AspectRatioFitter>(picture.gameObject);
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = frames[0].aspectRatio;
            picture.gameObject.SetActive(false); viewport.gameObject.SetActive(false);

            Undo.RecordObject(finale.videoCaption, "Fit V05 text below the storyboard");
            Undo.RecordObject(finale.videoCaption.rectTransform, "Place V05 text below the storyboard");
            Anchors(finale.videoCaption.rectTransform, new Vector2(.08f, .025f), new Vector2(.92f, .19f));
            finale.videoCaption.fontSize = 34f; finale.videoCaption.enableAutoSizing = false;
            finale.videoCaption.textWrappingMode = TextWrappingModes.Normal;
            finale.videoCaption.overflowMode = TextOverflowModes.Overflow;
            finale.videoCaption.alignment = TextAlignmentOptions.Center;
            Undo.RecordObject(finale, "Bind V05 storyboard");
            finale.video05Storyboard = timeline;
            finale.video05StoryboardImage = raw;
            finale.video05StoryboardViewport = viewport.gameObject;
            foreach (var target in new UnityEngine.Object[] { finale, raw, fitter, finale.videoCaption, finale.videoCaption.rectTransform })
                EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssetIfDirty(timeline); AssetDatabase.SaveAssetIfDirty(captions);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("V05 storyboard scene remains unsaved.");
            Debug.Log("V05 configured: nine Saturday-night frames, eleven English cues, clock/desk/Emilia and the original ending boundary.", finale);
        }

        private static PostOfficeCaptionTimeline.Cue Cue(float start, float end, string key) => new PostOfficeCaptionTimeline.Cue(start, end, key);
        private static GameObject New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create V05 storyboard display");
            go.transform.SetParent(parent, false); return go;
        }
        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static void Editable(string path)
        {
            if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit before configuring: " + path);
        }
    }
}
#endif
