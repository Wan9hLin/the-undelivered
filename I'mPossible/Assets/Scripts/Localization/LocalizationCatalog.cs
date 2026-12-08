using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.Localization
{
    [Serializable]
    public sealed class LocalizationIssue
    {
        public string Source { get; }
        public string Language { get; }
        public string Key { get; }
        public string Message { get; }

        public LocalizationIssue(string source, string language, string key, string message)
        {
            Source = source ?? string.Empty;
            Language = language ?? string.Empty;
            Key = key ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public override string ToString()
        {
            return Source + " [language=" + Language + ", key=" + Key + "]: " + Message;
        }
    }

    public sealed class LocalizationCatalog
    {
        [Serializable]
        private sealed class Manifest
        {
            public string defaultLanguage;
            public LanguageReference[] languages;
        }

        [Serializable]
        private sealed class LanguageReference
        {
            public string language;
            public string resourcePath;
        }

        [Serializable]
        private sealed class LanguageFile
        {
            public string language;
            public Entry[] entries;
        }

        [Serializable]
        private sealed class Entry
        {
            public string key;
            public string text;
        }

        private readonly Dictionary<string, Dictionary<string, string>> byLanguage;

        public string DefaultLanguage { get; }

        private LocalizationCatalog(string defaultLanguage, Dictionary<string, Dictionary<string, string>> byLanguage)
        {
            DefaultLanguage = defaultLanguage;
            this.byLanguage = byLanguage;
        }

        public bool ContainsLanguage(string language)
        {
            return !string.IsNullOrEmpty(language) && byLanguage.ContainsKey(language);
        }

        public bool HasDefaultKey(string key)
        {
            return !string.IsNullOrEmpty(key)
                && byLanguage[DefaultLanguage].ContainsKey(key);
        }

        public bool TryGet(string key, string language, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(key))
                return false;

            Dictionary<string, string> selected;
            if (!string.IsNullOrEmpty(language)
                && byLanguage.TryGetValue(language, out selected)
                && selected.TryGetValue(key, out text))
                return true;

            return byLanguage[DefaultLanguage].TryGetValue(key, out text);
        }

        public IReadOnlyList<LocalizationIssue> ValidateReferencedKeys(IEnumerable<string> keys)
        {
            var issues = new List<LocalizationIssue>();
            if (keys == null)
                return issues;

            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                var normalized = key == null ? string.Empty : key.Trim();
                if (!visited.Add(normalized))
                    continue;

                if (normalized.Length == 0)
                    issues.Add(new LocalizationIssue("Localization/" + DefaultLanguage, DefaultLanguage, normalized, "Referenced key is empty."));
                else if (!HasDefaultKey(normalized))
                    issues.Add(new LocalizationIssue("Localization/" + DefaultLanguage, DefaultLanguage, normalized, "Referenced key has no default-language text."));
            }

            return issues;
        }

        public static bool TryCreate(
            string manifestJson,
            Func<string, string> loadText,
            out LocalizationCatalog catalog,
            out List<LocalizationIssue> issues)
        {
            catalog = null;
            issues = new List<LocalizationIssue>();
            if (loadText == null)
            {
                issues.Add(new LocalizationIssue("Localization/languages", "", "", "Resource loader is missing."));
                return false;
            }

            Manifest manifest;
            if (!TryParse(manifestJson, "Localization/languages", "", "", issues, out manifest))
                return false;

            if (string.IsNullOrWhiteSpace(manifest.defaultLanguage))
                issues.Add(new LocalizationIssue("Localization/languages", "", "", "defaultLanguage is required."));
            if (manifest.languages == null || manifest.languages.Length == 0)
                issues.Add(new LocalizationIssue("Localization/languages", "", "", "At least one language is required."));
            if (issues.Count > 0)
                return false;

            var references = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in manifest.languages)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.language) || string.IsNullOrWhiteSpace(item.resourcePath))
                {
                    issues.Add(new LocalizationIssue("Localization/languages", "", "", "Each language needs language and resourcePath."));
                    continue;
                }

                if (references.ContainsKey(item.language))
                    issues.Add(new LocalizationIssue("Localization/languages", item.language, "", "Duplicate language registration."));
                else
                    references.Add(item.language, item.resourcePath);
            }

            if (!references.ContainsKey(manifest.defaultLanguage))
                issues.Add(new LocalizationIssue("Localization/languages", manifest.defaultLanguage, "", "Default language is not registered."));

            var translations = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            foreach (var pair in references)
            {
                string json = null;
                try
                {
                    json = loadText(pair.Value);
                }
                catch (Exception ex)
                {
                    issues.Add(new LocalizationIssue(pair.Value, pair.Key, "", "Unable to load resource: " + ex.Message));
                    continue;
                }

                LanguageFile file;
                if (!TryParse(json, pair.Value, pair.Key, "", issues, out file))
                    continue;

                if (!string.Equals(file.language, pair.Key, StringComparison.Ordinal))
                    issues.Add(new LocalizationIssue(pair.Value, pair.Key, "", "File language does not match registration."));
                if (file.entries == null)
                {
                    issues.Add(new LocalizationIssue(pair.Value, pair.Key, "", "entries array is required."));
                    continue;
                }

                var entries = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var entry in file.entries)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                    {
                        issues.Add(new LocalizationIssue(pair.Value, pair.Key, "", "Entry key is empty."));
                        continue;
                    }

                    if (string.IsNullOrEmpty(entry.text))
                    {
                        issues.Add(new LocalizationIssue(pair.Value, pair.Key, entry.key, "Entry text is empty."));
                        continue;
                    }

                    if (entries.ContainsKey(entry.key))
                        issues.Add(new LocalizationIssue(pair.Value, pair.Key, entry.key, "Duplicate key."));
                    else
                        entries.Add(entry.key, entry.text);
                }

                translations.Add(pair.Key, entries);
            }

            if (issues.Count > 0)
                return false;

            catalog = new LocalizationCatalog(manifest.defaultLanguage, translations);
            return true;
        }

        private static bool TryParse<T>(
            string json,
            string source,
            string language,
            string key,
            List<LocalizationIssue> issues,
            out T value) where T : class
        {
            value = default(T);
            if (string.IsNullOrWhiteSpace(json))
            {
                issues.Add(new LocalizationIssue(source, language, key, "JSON resource is missing or empty."));
                return false;
            }

            try
            {
                value = JsonUtility.FromJson<T>(json);
            }
            catch (Exception ex)
            {
                issues.Add(new LocalizationIssue(source, language, key, "Invalid JSON: " + ex.Message));
                return false;
            }

            if (value == null)
            {
                issues.Add(new LocalizationIssue(source, language, key, "JSON root is invalid."));
                return false;
            }

            return true;
        }
    }
}




