using System.Collections;
using System.Reflection;
using ImPossible.Localization;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ImPossible.Localization.Tests
{
    public sealed class LocalizedTMPTextPlayModeTests
    {
        private static int SubscriptionCount(LocalizedTMPText binding)
        {
            var field = typeof(LocalizationManager).GetField("LanguageChanged", BindingFlags.Static | BindingFlags.NonPublic);
            var listeners = field?.GetValue(null) as System.Action<string>;
            var count = 0;
            if (listeners == null)
                return count;
            foreach (var listener in listeners.GetInvocationList())
                if (ReferenceEquals(listener.Target, binding))
                    count++;
            return count;
        }

        [UnityTest]
        public IEnumerator LanguageSwitchRefreshesVisibleAndLaterEnabledTextAcrossScenes()
        {
            Assert.IsTrue(LocalizationManager.IsReady);
            Assert.IsTrue(LocalizationManager.SetLanguage("en"));

            var visible = new GameObject("Visible localized text");
            visible.SetActive(false);
            var visibleText = visible.AddComponent<TextMeshPro>();
            var visibleBinding = visible.AddComponent<LocalizedTMPText>();
            visibleBinding.SetKey("localization.language.english");
            visible.SetActive(true);
            Assert.AreEqual("English", visibleText.text);
            Assert.AreEqual(1, SubscriptionCount(visibleBinding));

            Assert.IsTrue(LocalizationManager.SetLanguage("zh"));
            Assert.AreEqual("英语", visibleText.text);

            visible.SetActive(false);
            Assert.AreEqual(0, SubscriptionCount(visibleBinding));
            Assert.IsTrue(LocalizationManager.SetLanguage("en"));
            Assert.AreEqual("英语", visibleText.text);
            visible.SetActive(true);
            Assert.AreEqual("English", visibleText.text);
            Assert.AreEqual(1, SubscriptionCount(visibleBinding));

            var scene = SceneManager.CreateScene("LocalizationPlayModeScene");
            var later = new GameObject("Later localized text");
            later.SetActive(false);
            var laterText = later.AddComponent<TextMeshPro>();
            var laterBinding = later.AddComponent<LocalizedTMPText>();
            laterBinding.SetKey("localization.language.chinese");
            SceneManager.MoveGameObjectToScene(later, scene);

            Assert.IsTrue(LocalizationManager.SetLanguage("zh"));
            later.SetActive(true);
            Assert.AreEqual("中文", laterText.text);
            Assert.AreEqual("zh", LocalizationManager.CurrentLanguage);

            Assert.IsTrue(LocalizationManager.SetLanguage("en"));
            Assert.AreEqual("English", visibleText.text);
            Assert.AreEqual("Chinese", laterText.text);

            Object.Destroy(visible);
            var unload = SceneManager.UnloadSceneAsync(scene);
            while (!unload.isDone)
                yield return null;
        }
    }
}
