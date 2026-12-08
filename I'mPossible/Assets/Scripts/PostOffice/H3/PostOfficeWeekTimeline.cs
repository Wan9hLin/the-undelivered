using System;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    [Serializable]
    public struct PostOfficeWeekCue
    {
        public string key;
        public float start;
        public float end;
        public bool Contains(float seconds) => seconds >= start && seconds < end;
    }

    /// <summary>One absolute clock for the S04 weekdays, peripheral events and voicemail.</summary>
    public sealed class PostOfficeWeekTimeline : ScriptableObject
    {
        public PostOfficeWeekCue[] days = Array.Empty<PostOfficeWeekCue>();
        public PostOfficeWeekCue[] events = Array.Empty<PostOfficeWeekCue>();
        public float duration = 49f;
        public float exitCoverSeconds = .25f;

        public string DayAt(float seconds)
        {
            foreach (var cue in days)
                if (cue.Contains(seconds)) return cue.key;
            return string.Empty;
        }

        public PostOfficeWeekCue Event(string key)
        {
            foreach (var cue in events)
                if (cue.key == key) return cue;
            throw new ArgumentException("Missing S04 event cue: " + key);
        }
    }
}
