using System;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Absolute seconds on the sequence clock; language never owns the clock.</summary>
    [CreateAssetMenu(menuName = "ImPossible/PostOffice/Caption timeline")]
    public sealed class PostOfficeCaptionTimeline : ScriptableObject
    {
        [Serializable]
        public struct Cue
        {
            public float start, end;
            public string key;
            public Cue(float start, float end, string key)
            { this.start = start; this.end = end; this.key = key; }
        }
        public string sequenceId;
        public Cue[] captions = Array.Empty<Cue>();
        public Cue[] props = Array.Empty<Cue>();

        public static string KeyAt(Cue[] cues, float seconds)
        {
            if (cues == null) return "";
            foreach (var cue in cues)
                if (seconds >= cue.start && seconds < cue.end) return cue.key;
            return "";
        }
    }
}
