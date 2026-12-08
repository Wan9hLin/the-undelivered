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

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Installs only the authored V02 storyboard into the current checked-out office.</summary>
    public static class V02StoryboardSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string TimelinePath = "Assets/PostOffice/H3/V02Storyboard.asset";
        private const string CaptionPath = "Assets/PostOffice/H3/V02Captions.asset";

        [MenuItem("ImPossible/PostOffice/Configure V02 storyboard")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode before configuring V02.");
            Editable(ScenePath); Editable(CaptionPath); Editable(TimelinePath);
            var s02 = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeS02Controller>(true)).Single();
            if (s02.presenter == null || s02.presenter.panel == null || s02.videoCaption == null ||
                s02.video02 == null || s02.video02Captions == null || s02.opening == null || s02.opening.videoFont == null)
                throw new InvalidOperationException("Keep the existing S02 presentation bindings before installing its storyboard.");
            if (Mathf.Abs(s02.video02.duration - 25f) > .001f || s02.video02.fadeOutSeconds != 0f)
                throw new InvalidOperationException("This storyboard expects the existing 25-second, zero-fade V02 definition.");

            var times = new[] { 0f, 5.5f, 15.5f, 16.8f, 20f, 23.5f, 25f };
            var frames = new PostOfficeStoryboardTimeline.Frame[6];
            for (int i = 0; i < frames.Length; i++)
            {
                string path = $"Assets/PostalOfficeART/Storyboard/V02/{i + 1:00}.png";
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
            Undo.RecordObject(timeline, "Configure V02 authored frames");
            timeline.sequenceId = "V02"; timeline.frames = frames;
            if (!timeline.IsValidFor("V02", 25f, out string reason)) throw new InvalidOperationException(reason);
            EditorUtility.SetDirty(timeline);

            var track = s02.video02Captions;
            Undo.RecordObject(track, "Align V02 captions to storyboard");
            track.captions = new[]
            {
                Cue(.6f, 1.8f, "DLG_S02_01"), Cue(1.9f, 2.7f, "DLG_S02_02"), Cue(2.8f, 5.3f, "DLG_S02_03"),
                Cue(5.7f, 10f, "DLG_S02_04"), Cue(10.1f, 12.1f, "DLG_S02_05"),
                Cue(12.2f, 13.3f, "DLG_S02_06"), Cue(13.4f, 15.5f, "DLG_S02_07"),
                Cue(16.8f, 18.5f, "DLG_S02_08"), Cue(18.8f, 19.7f, "DLG_S02_09"), Cue(20.6f, 22.7f, "DLG_S02_10")
            };
            track.props = new[] { Cue(5.5f, 15.5f, "OST_S02_ENVELOPE") };
            EditorUtility.SetDirty(track);

            var panel = s02.presenter.panel.transform;
            var viewport = panel.Find("V02 Storyboard Viewport");
            if (viewport == null) viewport = New("V02 Storyboard Viewport", panel).transform;
            Anchors((RectTransform)viewport, new Vector2(0f, .22f), Vector2.one);
            viewport.SetAsFirstSibling();
            var picture = viewport.Find("Frame");
            if (picture == null) picture = New("Frame", viewport).transform;
            var imageRect = (RectTransform)picture;
            Anchors(imageRect, Vector2.zero, Vector2.one);
            var raw = picture.GetComponent<UnityEngine.UI.RawImage>() ?? Undo.AddComponent<UnityEngine.UI.RawImage>(picture.gameObject);
            raw.raycastTarget = false; raw.color = Color.white; raw.texture = null;
            var fitter = picture.GetComponent<UnityEngine.UI.AspectRatioFitter>() ?? Undo.AddComponent<UnityEngine.UI.AspectRatioFitter>(picture.gameObject);
            fitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = frames[0].aspectRatio;
            var prop = picture.Find("Envelope Label");
            if (prop == null) prop = New("Envelope Label", picture).transform;
            Anchors((RectTransform)prop, new Vector2(.34f, .37f), new Vector2(.69f, .50f));
            var label = prop.GetComponent<TextMeshProUGUI>() ?? Undo.AddComponent<TextMeshProUGUI>(prop.gameObject);
            label.font = s02.opening.videoFont; label.fontSize = 32f; label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(.12f, .12f, .12f); label.raycastTarget = false; label.text = "";
            label.enableAutoSizing = false;
            prop.gameObject.SetActive(false); viewport.gameObject.SetActive(false);

            Undo.RecordObject(s02.videoCaption, "Fit V02 dialogue below the storyboard");
            Undo.RecordObject(s02.videoCaption.rectTransform, "Place V02 dialogue below the storyboard");
            Anchors(s02.videoCaption.rectTransform, new Vector2(.08f, .025f), new Vector2(.92f, .19f));
            s02.videoCaption.fontSize = 34f; s02.videoCaption.enableAutoSizing = false;
            s02.videoCaption.textWrappingMode = TextWrappingModes.Normal;
            s02.videoCaption.overflowMode = TextOverflowModes.Overflow;
            s02.videoCaption.alignment = TextAlignmentOptions.Center;
            Undo.RecordObject(s02, "Bind V02 storyboard");
            s02.video02Storyboard = timeline; s02.storyboardImage = raw; s02.storyboardEnvelopeLabel = label;
            foreach (var target in new UnityEngine.Object[] { s02, raw, fitter, label, s02.videoCaption }) EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssetIfDirty(timeline); AssetDatabase.SaveAssetIfDirty(track);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("V02 storyboard scene remains unsaved.");
            Debug.Log("V02 configured: six authored frames, 25 seconds, existing door/choice and silent office video boundary.", s02);
        }

        private static PostOfficeCaptionTimeline.Cue Cue(float start, float end, string key) => new PostOfficeCaptionTimeline.Cue(start, end, key);
        private static void Editable(string path)
        {
            if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit before configuring: " + path);
        }
        private static GameObject New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create V02 storyboard display");
            go.transform.SetParent(parent, false); return go;
        }
        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }
}
#endif
