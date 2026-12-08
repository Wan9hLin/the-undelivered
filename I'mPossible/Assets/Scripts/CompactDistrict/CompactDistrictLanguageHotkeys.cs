using ImPossible.Localization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.CompactDistrict
{
    public sealed class CompactDistrictLanguageHotkeys : MonoBehaviour
    {
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.tKey.wasPressedThisFrame)
                LocalizationManager.SetLanguage(LocalizationManager.CurrentLanguage == "en" ? "zh" : "en");
        }
    }
}
