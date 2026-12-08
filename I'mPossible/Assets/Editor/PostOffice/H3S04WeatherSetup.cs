#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ImPossible.PostOffice.H3;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.PostOffice.Editor
{
    public static class H3S04WeatherSetup
    {
        [MenuItem("ImPossible/PostOffice/H3/Configure Wednesday office weather")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/PostOffice.unity")
                throw new InvalidOperationException("Open PostOffice outside Play Mode first.");
            if ((File.GetAttributes(scene.path) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Confirm p4 edit for PostOffice.unity first.");
            var roots = scene.GetRootGameObjects();
            var chapter = roots.SelectMany(g => g.GetComponentsInChildren<PostOfficeChapterOneController>(true)).Single();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            var evening = chapter.GetComponent<PostOfficeS02Controller>();
            if (week == null || evening == null || evening.eveningSun == null)
                throw new InvalidOperationException("The existing week and office daylight are required.");
            if (week.environment != null || chapter.GetComponent<PostOfficeWeekEnvironment>() != null)
                throw new InvalidOperationException("Wednesday weather is already configured; inspect its current settings.");
            const string golden = "Assets/PostalOfficeART/Textures/Golden Sunset Over a Tuscan Town.png";
            const string rainy = "Assets/PostalOfficeART/Textures/Rainy Twilight Overlooking a Cozy Town.png";
            var background = roots.SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>(true))
                .Single(r => r.sprite != null && AssetDatabase.GetAssetPath(r.sprite) == golden);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(rainy);
            var importer = (TextureImporter)AssetImporter.GetAtPath(rainy);
            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
            var volumeRoot = evening.eveningSun.transform.Find("volumeLight");
            var volumes = volumeRoot == null ? Array.Empty<GameObject>() : volumeRoot.Cast<Transform>()
                .Where(t => t.GetComponent<Renderer>() != null).Select(t => t.gameObject).ToArray();
            if (texture == null || volumes.Length != 2)
                throw new InvalidOperationException("Assign the delivered rain texture and the two existing sunlight volumes.");
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure Wednesday office weather");
            var environment = Undo.AddComponent<PostOfficeWeekEnvironment>(chapter.gameObject);
            environment.windowBackground = background; environment.rainyTexture = texture;
            environment.rainySourceAspect = (float)sourceWidth / sourceHeight;
            environment.daylight = evening.eveningSun; environment.sunlightVolumes = volumes;
            Undo.RecordObject(week, "Bind Wednesday weather"); week.environment = environment;
            EditorUtility.SetDirty(environment); EditorUtility.SetDirty(week);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save Wednesday weather references.");
            Undo.CollapseUndoOperations(group);
            Debug.Log("Configured Wednesday weather; authored art and transforms are unchanged.", week);
        }
    }
}
#endif
