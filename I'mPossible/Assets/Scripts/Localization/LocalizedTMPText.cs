using TMPro;
using UnityEngine;

namespace ImPossible.Localization
{
    [DisallowMultipleComponent]
    public sealed class LocalizedTMPText : MonoBehaviour
    {
        [SerializeField] private string key;
        [SerializeField] private TMP_Text target;

        public string Key => key;

        public void SetKey(string value)
        {
            key = value;
            Refresh();
        }

        private void Awake()
        {
            ResolveTarget();
        }

        private void OnEnable()
        {
            ResolveTarget();
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        public void Refresh()
        {
            if (target == null)
                ResolveTarget();
            if (target == null)
                return;

            target.text = LocalizationManager.Get(key);
        }

        private void OnLanguageChanged(string language)
        {
            Refresh();
        }

        private void ResolveTarget()
        {
            if (target == null)
                target = GetComponent<TMP_Text>();
            if (target == null)
                Debug.LogError("LocalizedTMPText needs a TMP_Text target on " + name + ".", this);
        }
    }
}

