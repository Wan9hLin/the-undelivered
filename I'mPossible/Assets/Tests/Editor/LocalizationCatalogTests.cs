using System.Collections.Generic;
using ImPossible.Localization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class LocalizationCatalogTests
{
    private const string Manifest =
        "{\"defaultLanguage\":\"en\",\"languages\":[{\"language\":\"en\",\"resourcePath\":\"Localization/en\"},{\"language\":\"zh\",\"resourcePath\":\"Localization/zh\"}]}";
    private const string English =
        "{\"language\":\"en\",\"entries\":[{\"key\":\"hello\",\"text\":\"Hello\"},{\"key\":\"only.en\",\"text\":\"Only English\"}]}";
    private const string Chinese =
        "{\"language\":\"zh\",\"entries\":[{\"key\":\"hello\",\"text\":\"你好\"}]}";

    private static bool Parse(
        string manifest,
        Dictionary<string, string> resources,
        out LocalizationCatalog catalog,
        out List<LocalizationIssue> issues)
    {
        return LocalizationCatalog.TryCreate(
            manifest,
            path => resources.TryGetValue(path, out var text) ? text : null,
            out catalog,
            out issues);
    }

    private static Dictionary<string, string> ResourcesFor(string english = English, string chinese = Chinese)
    {
        return new Dictionary<string, string>
        {
            { "Localization/en", english },
            { "Localization/zh", chinese }
        };
    }

    [Test]
    public void EnglishDefaultChineseAndMissingTranslationFallback()
    {
        Assert.IsTrue(Parse(Manifest, ResourcesFor(), out var catalog, out var issues));
        Assert.IsEmpty(issues);
        Assert.AreEqual("en", catalog.DefaultLanguage);
        Assert.IsTrue(catalog.TryGet("hello", "en", out var english));
        Assert.AreEqual("Hello", english);
        Assert.IsTrue(catalog.TryGet("hello", "zh", out var chinese));
        Assert.AreEqual("你好", chinese);
        Assert.IsTrue(catalog.TryGet("only.en", "zh", out var fallback));
        Assert.AreEqual("Only English", fallback);
    }

    [Test]
    public void AnotherRegisteredLanguageUsesSameFallback()
    {
        var manifest =
            "{\"defaultLanguage\":\"en\",\"languages\":[{\"language\":\"en\",\"resourcePath\":\"Localization/en\"},{\"language\":\"fr\",\"resourcePath\":\"Localization/fr\"}]}";
        var resources = new Dictionary<string, string>
        {
            { "Localization/en", English },
            { "Localization/fr", "{\"language\":\"fr\",\"entries\":[{\"key\":\"hello\",\"text\":\"Bonjour\"}]}" }
        };
        Assert.IsTrue(Parse(manifest, resources, out var catalog, out _));
        Assert.IsTrue(catalog.TryGet("hello", "fr", out var translated));
        Assert.AreEqual("Bonjour", translated);
        Assert.IsTrue(catalog.TryGet("only.en", "fr", out var fallback));
        Assert.AreEqual("Only English", fallback);
    }

    [Test]
    public void InvalidJsonAndDuplicateKeyReportSourceAndKey()
    {
        Assert.IsFalse(Parse(Manifest, ResourcesFor("{ invalid", Chinese), out _, out var malformed));
        StringAssert.Contains("Localization/en", malformed[0].ToString());
        Assert.IsFalse(Parse(
            Manifest,
            ResourcesFor("{\"language\":\"en\",\"entries\":[{\"key\":\"hello\",\"text\":\"One\"},{\"key\":\"hello\",\"text\":\"Two\"}]}", Chinese),
            out _,
            out var duplicate));
        Assert.IsTrue(duplicate.Exists(issue => issue.Language == "en" && issue.Key == "hello" && issue.Message.Contains("Duplicate")));
    }

    [Test]
    public void EmptyKeyAndMissingDefaultReferenceAreReported()
    {
        var badEnglish = "{\"language\":\"en\",\"entries\":[{\"key\":\"\",\"text\":\"Bad\"}]}";
        Assert.IsFalse(Parse(Manifest, ResourcesFor(badEnglish, Chinese), out _, out var empty));
        Assert.IsTrue(empty.Exists(issue => issue.Language == "en" && issue.Message.Contains("empty")));

        Assert.IsTrue(Parse(Manifest, ResourcesFor(), out var catalog, out _));
        var missing = catalog.ValidateReferencedKeys(new[] { "hello", "missing", "missing" });
        Assert.AreEqual(1, missing.Count);
        Assert.AreEqual("missing", missing[0].Key);
        Assert.AreEqual("en", missing[0].Language);
    }

    [Test]
    public void ManagerLoadsProjectResourcesAndKeepsLanguageAcrossQueries()
    {
        Assert.IsTrue(LocalizationManager.IsReady);
        Assert.IsTrue(LocalizationManager.SetLanguage("en"));
        Assert.AreEqual("English", LocalizationManager.Get("localization.language.english"));
        var notifications = 0;
        System.Action<string> listener = language => notifications++;
        LocalizationManager.LanguageChanged += listener;
        try
        {
            Assert.IsTrue(LocalizationManager.SetLanguage("zh"));
            Assert.AreEqual("zh", LocalizationManager.CurrentLanguage);
            Assert.AreEqual("英语", LocalizationManager.Get("localization.language.english"));
            Assert.AreEqual(1, notifications);
            LogAssert.Expect(LogType.Warning, "Localization: language 'xx' is not registered.");
            Assert.IsFalse(LocalizationManager.SetLanguage("xx"));
            Assert.AreEqual("zh", LocalizationManager.CurrentLanguage);
            Assert.AreEqual(1, notifications);
        }
        finally
        {
            LocalizationManager.LanguageChanged -= listener;
            LocalizationManager.SetLanguage("en");
        }
    }
    [Test]
    public void ProjectJsonAndReferencedKeysValidateInEditor()
    {
        var issues = ImPossible.Editor.Localization.LocalizationValidation.ValidateProject();
        Assert.IsEmpty(issues);
    }
}


