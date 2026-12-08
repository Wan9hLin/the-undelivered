using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.Localization
{
    public static class LocalizationManager
    {
        public const string ManifestResourcePath = "Localization/languages";

        private static LocalizationCatalog catalog;
        private static string currentLanguage;
        private static bool initialized;

        public static event Action<string> LanguageChanged;

        public static string CurrentLanguage
        {
            get
            {
                EnsureInitialized();
                return currentLanguage;
            }
        }

        public static string DefaultLanguage
        {
            get
            {
                EnsureInitialized();
                return catalog == null ? "en" : catalog.DefaultLanguage;
            }
        }

        public static bool IsReady
        {
            get
            {
                EnsureInitialized();
                return catalog != null;
            }
        }

        public static string Get(string key)
        {
            EnsureInitialized();
            string text;
            if (catalog != null && catalog.TryGet(key, currentLanguage, out text))
                return text;

            Debug.LogError("Localization: missing English default text for key '" + key + "'.");
            return "[missing:" + (key ?? string.Empty) + "]";
        }

        public static bool SetLanguage(string language)
        {
            EnsureInitialized();
            if (catalog == null)
                return false;

            if (!catalog.ContainsLanguage(language))
            {
                Debug.LogWarning("Localization: language '" + language + "' is not registered.");
                return false;
            }

            if (string.Equals(currentLanguage, language, StringComparison.Ordinal))
                return true;

            currentLanguage = language;
            LanguageChanged?.Invoke(currentLanguage);
            return true;
        }

        public static IReadOnlyList<LocalizationIssue> ValidateReferencedKeys(IEnumerable<string> keys)
        {
            EnsureInitialized();
            if (catalog == null)
                return new[] { new LocalizationIssue(ManifestResourcePath, "", "", "Localization catalog could not be loaded.") };
            return catalog.ValidateReferencedKeys(keys);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnGameStart()
        {
            catalog = null;
            currentLanguage = null;
            initialized = false;
            LanguageChanged = null;
        }

        private static void EnsureInitialized()
        {
            if (initialized)
                return;

            initialized = true;
            var manifest = Resources.Load<TextAsset>(ManifestResourcePath);
            List<LocalizationIssue> issues;
            LocalizationCatalog loaded;
            var okay = LocalizationCatalog.TryCreate(
                manifest == null ? null : manifest.text,
                path =>
                {
                    var asset = Resources.Load<TextAsset>(path);
                    return asset == null ? null : asset.text;
                },
                out loaded,
                out issues);

            if (!okay)
            {
                foreach (var issue in issues)
                    Debug.LogError("Localization: " + issue);
                return;
            }

            catalog = loaded;
            currentLanguage = catalog.DefaultLanguage;
        }
    }
}

