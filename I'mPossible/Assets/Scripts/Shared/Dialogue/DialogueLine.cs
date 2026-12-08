using System;
using UnityEngine;

namespace ImPossible.Shared.Dialogue
{
    [Serializable]
    public sealed class DialogueLine
    {
        public string textKey;
        public AudioClip voiceover;
        [Min(0.1f)] public float displaySeconds = 2.5f;
        [Min(0f)] public float beforeSeconds;
        public string preCueId;
        // Negative means the sequence default (1.5 seconds between lines).
        public float afterSeconds = -1f;
        public string cueId;
    }
}
