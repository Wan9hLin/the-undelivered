using System.Collections.Generic;
using ImPossible.Localization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImPossible.Editor.Localization
{
    public static class LocalizationValidation
    {
        [MenuItem("Tools/Localization/Validate JSON and Keys")]
        public static void ValidateMenu()
        {
            var issues = ValidateProject();
            if (issues.Count == 0)
            {
                Debug.Log("Localization validation passed.");
                return;
            }

            foreach (var issue in issues)
                Debug.LogError("Localization validation: " + issue);
        }

        public static List<LocalizationIssue> ValidateProject()
        {
            var issues = new List<LocalizationIssue>();
            var manifest = Resources.Load<TextAsset>(LocalizationManager.ManifestResourcePath);
            LocalizationCatalog catalog;
            List<LocalizationIssue> loadIssues;
            if (!LocalizationCatalog.TryCreate(
                    manifest == null ? null : manifest.text,
                    path =>
                    {
                        var asset = Resources.Load<TextAsset>(path);
                        return asset == null ? null : asset.text;
                    },
                    out catalog,
                    out loadIssues))
            {
                issues.AddRange(loadIssues);
                return issues;
            }

            var keys = new List<string>();
            CollectSceneKeys(keys);
            CollectPrefabKeys(keys);
            issues.AddRange(catalog.ValidateReferencedKeys(keys));
            return issues;
        }

        private static void CollectSceneKeys(List<string> keys)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Scene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.StartsWith("Assets/", System.StringComparison.Ordinal))
                    continue;
                var scene = SceneManager.GetSceneByPath(path);
                var alreadyLoaded = scene.IsValid() && scene.isLoaded;
                if (!alreadyLoaded)
                    scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                try
                {
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        foreach (var binding in root.GetComponentsInChildren<LocalizedTMPText>(true))
                            keys.Add(binding.Key);
                    }
                }
                finally
                {
                    if (!alreadyLoaded)
                        EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void CollectPrefabKeys(List<string> keys)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.StartsWith("Assets/", System.StringComparison.Ordinal))
                    continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var binding in root.GetComponentsInChildren<LocalizedTMPText>(true))
                        keys.Add(binding.Key);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
    }
}



