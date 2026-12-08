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
    /// <summary>Configures the delivered dinner images without changing the chapter clock or branch graph.</summary>
    public static class V04StoryboardSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string TimelinePath = "Assets/PostOffice/H3/V04Storyboard.asset";
        private const string CaptionsPath = "Assets/PostOffice/H3/V04Captions.asset";

        [MenuItem("ImPossible/PostOffice/Configure V04 storyboard")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode before configuring V04.");
            Editable(ScenePath); Editable(TimelinePath); Editable(CaptionsPath);
            var videos = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterVideoController>(true)).Single();
            var captions = AssetDatabase.LoadAssetAtPath<PostOfficeCaptionTimeline>(CaptionsPath);
            if (videos.presenter == null || videos.presenter.panel == null || videos.video04 == null ||
                videos.caption == null || videos.video04Captions != captions || captions == null)
                throw new InvalidOperationException("Keep the existing chapter video and caption bindings before installing V04.");
            if (Mathf.Abs(videos.video04.duration - 55f) > .001f || Mathf.Abs(videos.video04.fadeOutSeconds - 2f) > .001f)
                throw new InvalidOperationException("This storyboard expects the existing 55-second V04 with a 2-second fade.");

            var times = new[] { 0f, 4f, 7f, 12f, 14f, 17f, 25f, 42f, 48f, 50f, 55f };
            var frames = new PostOfficeStoryboardTimeline.Frame[10];
            for (int i = 0; i < frames.Length; i++)
            {
                string path = $"Assets/PostalOfficeART/Storyboard/V04/{i + 1:00}.png";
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
            Undo.RecordObject(timeline, "Configure V04 authored frames");
            timeline.sequenceId = "V04"; timeline.frames = frames;
            if (!timeline.IsValidFor("V04", 55f, out string reason)) throw new InvalidOperationException(reason);
            EditorUtility.SetDirty(timeline);

            Undo.RecordObject(captions, "Align V04 captions to the delivered script");
            captions.captions = new[]
            {
                Cue(4.2f, 6.5f, "DLG_S03_01"), Cue(7.1f, 8.6f, "DLG_S03_02"),
                Cue(8.8f, 10.1f, "DLG_S03_03"), Cue(10.3f, 11.8f, "DLG_S03_04"),
                Cue(19.8f, 21.4f, "DLG_S03_05"), Cue(21.6f, 24.8f, "DLG_S03_06"),
                Cue(25.2f, 26.2f, "DLG_S03_07"), Cue(26.4f, 27.2f, "DLG_S03_08"),
                Cue(27.4f, 28.6f, "DLG_S03_09"), Cue(28.8f, 34.6f, "DLG_S03_10"),
                Cue(34.8f, 36.8f, "DLG_S03_11"), Cue(37f, 39.2f, "DLG_S03_12"),
                Cue(39.6f, 42f, "DLG_S03_13"), Cue(42.4f, 45.5f, "DLG_S03_14"),
                Cue(45.8f, 47.2f, "DLG_S03_15")
            };
            captions.props = new[] { Cue(17f, 19.5f, "OST_S03_ENVELOPE"), Cue(50f, 55f, "OST_S03_NOTE") };
            EditorUtility.SetDirty(captions);

            var panel = videos.presenter.panel.transform;
            var viewport = panel.Find("V04 Storyboard Viewport");
            if (viewport == null) viewport = New("V04 Storyboard Viewport", panel).transform;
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

            Undo.RecordObject(videos.caption, "Fit V04 text below the storyboard");
            Undo.RecordObject(videos.caption.rectTransform, "Place V04 text below the storyboard");
            Anchors(videos.caption.rectTransform, new Vector2(.08f, .025f), new Vector2(.92f, .19f));
            videos.caption.fontSize = 34f; videos.caption.enableAutoSizing = false;
            videos.caption.textWrappingMode = TextWrappingModes.Normal;
            videos.caption.overflowMode = TextOverflowModes.Overflow;
            videos.caption.alignment = TextAlignmentOptions.Center;
            Undo.RecordObject(videos, "Bind V04 storyboard");
            videos.video04Storyboard = timeline;
            videos.video04StoryboardImage = raw;
            videos.video04StoryboardViewport = viewport.gameObject;
            foreach (var target in new UnityEngine.Object[] { videos, raw, fitter, videos.caption, videos.caption.rectTransform })
                EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssetIfDirty(timeline); AssetDatabase.SaveAssetIfDirty(captions);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("V04 storyboard scene remains unsaved.");
            Debug.Log("V04 configured: ten dinner frames, 55 seconds, new English captions and original S04 desk preparation.", videos);
        }

        private static PostOfficeCaptionTimeline.Cue Cue(float start, float end, string key) => new PostOfficeCaptionTimeline.Cue(start, end, key);
        private static GameObject New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create V04 storyboard display");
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
