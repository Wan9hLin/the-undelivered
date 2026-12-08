using System;
using UnityEngine;
using UnityEngine.Video;

namespace ImPossible.Shared
{
    [CreateAssetMenu(menuName = "ImPossible/Shared/Sequence")]
    public sealed class SharedSequenceDefinition : ScriptableObject
    {
        public string sequenceId = "VIDEO SAMPLE";
        public string titleText;
        [Min(.01f)] public float duration = 4f;
        [Min(0f)] public float fadeOutSeconds = 1f;
        public Texture2D still;
        [Tooltip("Reserved replacement source; placeholder does not play formal video or audio.")]
        public VideoClip replacementClip;
        public string[] subtitleKeys = Array.Empty<string>();
        [Tooltip("Existing authored S01 subtitle fallback only. New examples use keys.")]
        public string[] literalSubtitles = Array.Empty<string>();
        [Min(0f)] public float openingSeconds;
        public string openingText;
    }
}
