using System;
using System.IO;
using System.Linq;
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ImPossible.EditorTools
{
    /// <summary>Explicit authoring action; never runs on reload or enters Play Mode.</summary>
    public static class StreetChapterTwoEndingSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/CompactDistrict_dev.unity";
        private const string Folder = "Assets/CompactDistrict/Ending";
        private const string AssetPath = Folder + "/StreetChapterTwoEnding.asset";

        // Confirm scene / existing asset checkout with p4 fstat before invoking this authoring action.
        [MenuItem("ImPossible/Chapter Two/Configure Ending Slideshow")]
        public static void Configure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Configure the ending only in Edit Mode.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("Open CompactDistrict_dev first; no scene is loaded or replaced automatically.");
            if (new FileInfo(ScenePath).IsReadOnly) throw new InvalidOperationException("Scene is read-only; confirm Perforce checkout first.");
            var intro = UnityEngine.Object.FindObjectsByType<StreetChapterTwoIntroController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(x => x.gameObject.scene == scene);
            var owner = UnityEngine.Object.FindObjectsByType<Q1DeliveryController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(x => x.gameObject.scene == scene);
            var existing = UnityEngine.Object.FindObjectsByType<StreetChapterTwoEndingController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(x => x.gameObject.scene == scene).ToArray();
            if (existing.Length > 1) throw new InvalidOperationException("Multiple ending controllers exist; inspect them before configuring.");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/CompactDistrict", "Ending");
            var definition = AssetDatabase.LoadAssetAtPath<StreetChapterTwoEndingDefinition>(AssetPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<StreetChapterTwoEndingDefinition>();
                float[] seconds = { 6, 6, 5, 8, 6, 6, 5, 6, 6, 9 };
                definition.cards = new StreetChapterTwoEndingDefinition.Card[10];
                for (int i = 0; i < 10; i++)
                {
                    int number = 102 + i;
                    string path = "Assets/Resources/PreviewPics/image " + number + ".png";
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (texture == null || importer == null) throw new InvalidOperationException("Missing source texture: " + path);
                    importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                    definition.cards[i] = new StreetChapterTwoEndingDefinition.Card
                    {
                        image = texture, aspectRatio = (float)width / height, seconds = seconds[i],
                        subtitleKey = "street.ending.ch2.p" + number
                    };
                }
                AssetDatabase.CreateAsset(definition, AssetPath);
            }
            // An existing asset is intentionally preserved, including authored timing / image settings.
            var ending = existing.SingleOrDefault();
            if (ending == null)
            {
                var clone = UnityEngine.Object.Instantiate(intro.gameObject, intro.transform.parent);
                clone.name = "StreetChapterEndingCanvas";
                Undo.RegisterCreatedObjectUndo(clone, "Configure Chapter Two Ending");
                var copiedIntro = clone.GetComponent<StreetChapterTwoIntroController>();
                var copied = new SerializedObject(copiedIntro);
                var content = (CanvasGroup)copied.FindProperty("content").objectReferenceValue;
                var image = (UnityEngine.UI.RawImage)copied.FindProperty("image").objectReferenceValue;
                var aspect = (UnityEngine.UI.AspectRatioFitter)copied.FindProperty("imageAspect").objectReferenceValue;
                var subtitle = (TextMeshProUGUI)copied.FindProperty("subtitle").objectReferenceValue;
                var panel = (GameObject)copied.FindProperty("subtitlePanel").objectReferenceValue;
                var next = (UnityEngine.UI.Button)copied.FindProperty("nextButton").objectReferenceValue;
                Undo.DestroyObjectImmediate(copiedIntro);
                ending = Undo.AddComponent<StreetChapterTwoEndingController>(clone);
                var so = new SerializedObject(ending);
                Set(so, "definition", definition);
                Set(so, "owner", owner);
                Set(so, "content", content);
                Set(so, "image", image);
                Set(so, "imageAspect", aspect);
                Set(so, "subtitle", subtitle);
                Set(so, "subtitlePanel", panel);
                Set(so, "nextButton", next);
                var hub = UnityEngine.Object.FindObjectsByType<DistrictDeliveryHub>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(x => x.gameObject.scene == scene);
                var hubGroup = new SerializedObject(hub).FindProperty("content").objectReferenceValue;
                so.FindProperty("hiddenContent").arraySize = 1;
                so.FindProperty("hiddenContent").GetArrayElementAtIndex(0).objectReferenceValue = hubGroup;
                so.ApplyModifiedPropertiesWithoutUndo();
                content.name = "EndingContent";
                content.alpha = 0f;
                content.interactable = content.blocksRaycasts = false;
                content.gameObject.SetActive(false);
                image.texture = definition.cards[0].image;
                aspect.aspectRatio = definition.cards[0].aspectRatio;
                // Match the intro: the picture uses the full frame, with subtitles overlaid below.
                var viewport = new GameObject("ImageViewport", typeof(RectTransform)).GetComponent<RectTransform>();
                viewport.SetParent(content.transform, false);
                viewport.SetSiblingIndex(image.transform.GetSiblingIndex());
                viewport.anchorMin = Vector2.zero;
                viewport.anchorMax = Vector2.one;
                viewport.offsetMin = viewport.offsetMax = Vector2.zero;
                image.transform.SetParent(viewport, false);
                subtitle.text = string.Empty;
                subtitle.maxVisibleLines = int.MaxValue;
                subtitle.overflowMode = TextOverflowModes.Overflow;
                EditorUtility.SetDirty(ending);
            }
            var endingSo = new SerializedObject(ending);
            var endingContent = (CanvasGroup)endingSo.FindProperty("content").objectReferenceValue;
            var savedViewport = endingContent.transform.Find("ImageViewport") as RectTransform;
            if (savedViewport != null)
            {
                Undo.RecordObject(savedViewport, "Match Ending Frame To Intro");
                savedViewport.anchorMin = Vector2.zero;
                savedViewport.anchorMax = Vector2.one;
                savedViewport.offsetMin = savedViewport.offsetMax = Vector2.zero;
            }
            var ownerSo = new SerializedObject(owner);
            Set(ownerSo, "chapterTwoEnding", ending);
            ownerSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(owner);
            EditorSceneManager.MarkSceneDirty(scene);
            // Save only this scene and the newly created asset, preserving unrelated dirty assets.
            AssetDatabase.SaveAssetIfDirty(definition);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Ending configured but scene save failed.");
            Debug.Log("STREET_CH2_ENDING: Saved ten-card ending and scene. Existing intro and demo configuration preserved.");
        }

        private static void Set(SerializedObject target, string field, UnityEngine.Object value)
            => target.FindProperty(field).objectReferenceValue = value;
    }
}
