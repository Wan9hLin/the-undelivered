using System;
using ImPossible.PostOffice.Common;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    public enum PostOfficeEntryMode { StandaloneS01, ContinuousChapterOne }
    public enum PostOfficeBranch { Unselected, Follow, Stay }
    public enum PostOfficeChapterPhase
    {
        Idle, S01Opening, S01StandaloneComplete, S02Evening, V02, Choice,
        V03Follow, S02Stay, V04Dinner, S04Week, V05, FinalStamp, Blackout, Completed, Cancelled
    }

    /// <summary>Timing only: consumers in later batches own the actual story presentation.</summary>
    [Serializable]
    public sealed class PostOfficeChapterOneConfig
    {
        public PostOfficeEntryMode entryMode = PostOfficeEntryMode.StandaloneS01;
        [Min(0.1f)] public float eveningSeconds = 10f;
        [Min(0.1f)] public float video02Seconds = 25f;
        [Min(0.1f)] public float followVideoSeconds = 20f;
        [Min(0.1f)] public float staySeconds = 15f;
        public Vector2 stayMessageWindow = new Vector2(5f, 10f);
        [Min(0.1f)] public float dinnerVideoSeconds = 55f;
        [Min(0.1f)] public float weekdaySeconds = 7f;
        public Vector2 vibrationWindow = new Vector2(28f, 30f);
        public Vector2 voicemailWindow = new Vector2(30f, 38f);
        [Min(0.1f)] public float video05Seconds = 30f;
        [Min(0.1f)] public float finalStampSeconds = 3f;
        [Min(0.1f)] public float blackoutSeconds = 1f;
        public float WeekSeconds => Mathf.Max(5f * weekdaySeconds, voicemailWindow.y);
        public PostOfficeAutomaticWork CreateEveningWork() => PostOfficeAutomaticWork.Evening(eveningSeconds);
        public PostOfficeAutomaticWork CreateStayWork() => PostOfficeAutomaticWork.Stay(staySeconds);
        public PostOfficeAutomaticWork CreateFinalStampWork() => PostOfficeAutomaticWork.FinalStamp(finalStampSeconds);
    }
}
