#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Installs V03's silent authored frames into the current checked-out office.</summary>
    public static class V03StoryboardSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string TimelinePath = "Assets/PostOffice/H3/V03Storyboard.asset";

        [MenuItem("ImPossible/PostOffice/Configure V03 storyboard")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode before configuring V03.");
            Editable(ScenePath); Editable(TimelinePath);
            var videos = scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterVideoController>(true)).Single();
            if (videos.presenter == null || videos.presenter.panel == null || videos.video03 == null)
                throw new InvalidOperationException("Keep the existing chapter video bindings before installing V03.");
            if (Mathf.Abs(videos.video03.duration - 20f) > .001f || Mathf.Abs(videos.video03.fadeOutSeconds - 2f) > .001f)
                throw new InvalidOperationException("This storyboard expects the existing 20-second V03 with a 2-second fade.");

            var times = new[] { 0f, 2f, 6f, 10f, 15f, 20f };
            var frames = new PostOfficeStoryboardTimeline.Frame[5];
            for (int i = 0; i < frames.Length; i++)
            {
                string path = $"Assets/PostalOfficeART/Storyboard/V03/{i + 1:00}.png";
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
            Undo.RecordObject(timeline, "Configure V03 authored frames");
            timeline.sequenceId = "V03"; timeline.frames = frames;
            if (!timeline.IsValidFor("V03", 20f, out string reason)) throw new InvalidOperationException(reason);
            EditorUtility.SetDirty(timeline);

            var panel = videos.presenter.panel.transform;
            var picture = panel.Find("V03 Storyboard");
            if (picture == null)
            {
                var go = new GameObject("V03 Storyboard", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, "Create V03 storyboard display");
                go.transform.SetParent(panel, false); picture = go.transform;
            }
            picture.SetAsFirstSibling();
            var rect = (RectTransform)picture;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var raw = picture.GetComponent<RawImage>() ?? Undo.AddComponent<RawImage>(picture.gameObject);
            raw.raycastTarget = false; raw.color = Color.white; raw.texture = null;
            var fitter = picture.GetComponent<AspectRatioFitter>() ?? Undo.AddComponent<AspectRatioFitter>(picture.gameObject);
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = frames[0].aspectRatio;
            picture.gameObject.SetActive(false);

            Undo.RecordObject(videos, "Bind V03 storyboard");
            videos.video03Storyboard = timeline; videos.video03StoryboardImage = raw;
            foreach (var target in new UnityEngine.Object[] { videos, raw, fitter, rect }) EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssetIfDirty(timeline);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("V03 storyboard scene remains unsaved.");
            Debug.Log("V03 configured: five silent authored frames, 20 seconds, original V04 continuation and 2-second fade.", videos);
        }

        private static void Editable(string path)
        {
            if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit before configuring: " + path);
        }
    }
}
#endif
