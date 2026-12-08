using System;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Still frames use the existing sequence clock and the source image's aspect ratio.</summary>
    [CreateAssetMenu(menuName = "ImPossible/PostOffice/Storyboard timeline")]
    public sealed class PostOfficeStoryboardTimeline : ScriptableObject
    {
        [Serializable]
        public sealed class Frame
        {
            public float start, end;
            public Texture2D image;
            [Min(.01f)] public float aspectRatio = 16f / 9f;
        }

        public string sequenceId = "V02";
        public Frame[] frames = Array.Empty<Frame>();

        public bool IsValidFor(string id, float duration, out string reason)
        {
            if (id != sequenceId || frames == null || frames.Length == 0)
            { reason = "Missing frames or a different sequence ID."; return false; }
            float expected = 0f;
            foreach (var frame in frames)
            {
                if (frame == null || frame.image == null || !Finite(frame.start) || !Finite(frame.end) ||
                    !Finite(frame.aspectRatio) || frame.aspectRatio <= 0f || frame.end <= frame.start ||
                    Mathf.Abs(frame.start - expected) > .001f)
                { reason = "Frames must have images, valid source ratios and contiguous increasing windows."; return false; }
                expected = frame.end;
            }
            if (!Finite(duration) || duration <= 0f || Mathf.Abs(expected - duration) > .001f)
            { reason = "The frame windows must cover the complete sequence duration."; return false; }
            reason = "";
            return true;
        }

        public int FrameIndexAt(float seconds)
        {
            if (frames == null || frames.Length == 0) return -1;
            for (int i = 0; i < frames.Length; i++)
                if (seconds < frames[i].end) return i;
            return frames.Length - 1;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
