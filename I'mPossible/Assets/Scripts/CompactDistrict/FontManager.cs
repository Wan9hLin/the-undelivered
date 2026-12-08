using TMPro;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    [DisallowMultipleComponent]
    [AddComponentMenu("ImPossible/Chapter Two/Font Manager")]
    public sealed class FontManager : MonoBehaviour
    {
        [SerializeField, Tooltip("TMP Font Asset used when you click Replace Scene UI Fonts in the Inspector.")]
        private TMP_FontAsset targetFont;

        public TMP_FontAsset TargetFont => targetFont;
    }
}
