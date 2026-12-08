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
    public static class H3ChapterVideoSetup
    {
        private const string ScenePath = "Assets/Scenes/PostOffice.unity";
        private const string ResourcePath = "Assets/PostOffice/H3/";
        [MenuItem("ImPossible/PostOffice/H3/Configure V03 V04 and prepared week return")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath)
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(ScenePath) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity before scene setup.");
            var chapter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var root = chapter.gameObject;
            if (root.GetComponent<PostOfficeChapterVideoController>() != null)
                throw new InvalidOperationException("Chapter videos already exist. Inspect existing bindings instead of creating duplicates.");
            var evening = root.GetComponent<PostOfficeS02Controller>();
            var presenter = chapter.sequencePresenter;
            if (evening == null || presenter == null || presenter.panel == null || chapter.opening.videoFont == null ||
                chapter.playerModes == null || !AssetDatabase.IsValidFolder("Assets/PostOffice/H3"))
                throw new InvalidOperationException("Configure S02, shared presentation and office controls first.");
            foreach (string asset in new[] { "V03.asset", "V04.asset", "V04Captions.asset" })
                if (AssetDatabase.LoadMainAssetAtPath(ResourcePath + asset) != null)
                    throw new InvalidOperationException("Video asset already exists: " + asset + ". Bind it manually rather than overwrite local work.");

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Configure H3 V03 V04 and S04 return");
            var video03 = CreateVideo("V03", chapter.config.followVideoSeconds, 2f);
            var video04 = CreateVideo("V04", chapter.config.dinnerVideoSeconds, 2f);
            var track = ScriptableObject.CreateInstance<PostOfficeCaptionTimeline>();
            track.sequenceId = "V04";
            track.captions = new[]
            {
                Cue(4f, 6f, "DLG_S03_01"), Cue(6f, 8f, "DLG_S03_02"), Cue(8f, 10f, "DLG_S03_03"), Cue(10f, 12f, "DLG_S03_04"),
                Cue(19f, 21f, "DLG_S03_05"), Cue(21f, 24f, "DLG_S03_06"), Cue(24f, 25f, "DLG_S03_07"),
                Cue(25f, 26f, "DLG_S03_08"), Cue(26f, 27.5f, "DLG_S03_09"), Cue(27.5f, 32f, "DLG_S03_10"),
                Cue(32f, 34.5f, "DLG_S03_11"), Cue(34.5f, 38f, "DLG_S03_12"), Cue(38f, 42f, "DLG_S03_13"),
                Cue(42f, 46f, "DLG_S03_14"), Cue(46f, 48f, "DLG_S03_15")
            };
            track.props = new[] { Cue(16f, 19f, "OST_S03_ENVELOPE"), Cue(48f, 53f, "OST_S03_NOTE") };
            AssetDatabase.CreateAsset(track, ResourcePath + "V04Captions.asset");

            var runtime = Undo.AddComponent<PostOfficeChapterVideoController>(root);
            runtime.chapter = chapter; runtime.opening = chapter.opening; runtime.modes = chapter.playerModes;
            runtime.evening = evening; runtime.controlGate = chapter.controlGate; runtime.presenter = presenter;
            runtime.video03 = video03; runtime.video04 = video04; runtime.video04Captions = track;
            var canvas = root.transform.Find("Presentation");
            var backdrop = New("Chapter Video Backdrop", canvas);
            backdrop.transform.SetSiblingIndex(0);
            Anchors((RectTransform)backdrop.transform, Vector2.zero, Vector2.one);
            runtime.backdrop = Undo.AddComponent<Image>(backdrop);
            runtime.backdrop.color = Color.black; runtime.backdrop.raycastTarget = false;
            backdrop.SetActive(false);
            var font = chapter.opening.videoFont;
            runtime.caption = Label("S03 Absolute Subtitle", presenter.panel.transform, font, 30f,
                new Vector2(.12f, .06f), new Vector2(.88f, .20f));
            var prop = New("S03 Prop Overlay", presenter.panel.transform);
            Anchors((RectTransform)prop.transform, new Vector2(.26f, .32f), new Vector2(.74f, .66f));
            var paper = Undo.AddComponent<Image>(prop);
            paper.color = new Color(.84f, .77f, .59f); paper.raycastTarget = false;
            runtime.propText = Label("Address Or Note", prop.transform, font, 34f, new Vector2(.08f, .1f), new Vector2(.92f, .9f));
            runtime.propText.color = new Color(.16f, .12f, .09f);
            runtime.propPanel = prop; prop.SetActive(false);
            EditorUtility.SetDirty(runtime);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Video scene setup remains unsaved; check checkout.");
            Selection.activeGameObject = root;
            Debug.Log("H3 5.1–5.3 configured: V03 20s -> V04 55s -> prepared S04 desk. Week clock/events belong to batch 6.", root);
        }
        private static SharedSequenceDefinition CreateVideo(string id, float seconds, float fade)
        {
            var video = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
            video.sequenceId = id; video.titleText = id + " / VIDEO PLACEHOLDER";
            video.duration = seconds; video.fadeOutSeconds = fade;
            AssetDatabase.CreateAsset(video, ResourcePath + id + ".asset");
            return video;
        }
        private static PostOfficeCaptionTimeline.Cue Cue(float start, float end, string key) => new PostOfficeCaptionTimeline.Cue(start, end, key);
        private static GameObject New(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.SetParent(parent, false); return go;
        }
        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, float size, Vector2 min, Vector2 max)
        {
            var go = New(name, parent); Anchors((RectTransform)go.transform, min, max);
            var label = Undo.AddComponent<TextMeshProUGUI>(go);
            label.font = font; label.fontSize = size; label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white; label.raycastTarget = false; label.text = ""; return label;
        }
    }
}
#endif
