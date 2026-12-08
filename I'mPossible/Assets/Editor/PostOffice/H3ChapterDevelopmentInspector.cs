#if UNITY_EDITOR
using ImPossible.PostOffice.H3;
using ImPossible.Shared;
using UnityEditor;
using UnityEngine;

namespace ImPossible.PostOffice.Editor
{
    /// <summary>Play-only Inspector tools; no debug HUD or runtime scene component.</summary>
    [CustomEditor(typeof(PostOfficeChapterOneController))]
    public sealed class H3ChapterDevelopmentInspector : UnityEditor.Editor
    {
        private double nextRefresh;

        private void OnEnable() => EditorApplication.update += RefreshWhilePlaying;
        private void OnDisable() => EditorApplication.update -= RefreshWhilePlaying;

        private void RefreshWhilePlaying()
        {
            if (!Application.isPlaying || EditorApplication.timeSinceStartup < nextRefresh) return;
            nextRefresh = EditorApplication.timeSinceStartup + .2;
            Repaint();
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var chapter = (PostOfficeChapterOneController)target;
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Development controls appear here only in Play Mode.", MessageType.Info);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("H3 Development (Inspector only)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Phase / Branch", chapter.Phase + " / " + chapter.Branch);
            EditorGUILayout.LabelField("Generation", chapter.Generation.ToString());
            var s02 = chapter.GetComponent<PostOfficeS02Controller>();
            var videos = chapter.GetComponent<PostOfficeChapterVideoController>();
            var week = chapter.GetComponent<PostOfficeWeekController>();
            var finale = chapter.GetComponent<PostOfficeFinaleController>();
            if (s02 != null) EditorGUILayout.LabelField("S02 seconds", s02.PhaseElapsed.ToString("F2"));
            if (videos != null) EditorGUILayout.LabelField("V03 / V04 seconds", videos.PhaseElapsed.ToString("F2"));
            if (week != null) EditorGUILayout.LabelField("S04 week seconds", week.Elapsed.ToString("F2"));
            if (finale != null)
            {
                EditorGUILayout.LabelField("V05 / finale seconds", finale.PhaseElapsed.ToString("F2"));
                EditorGUILayout.LabelField("Final desk / stamp", finale.FinalDeskPrepared + " / " + finale.FinalStampFinished);
                EditorGUILayout.LabelField("Blackout seconds", finale.BlackoutElapsed.ToString("F2"));
            }
            var session = SharedGameSession.Ensure();
            foreach (string flag in new[] { "FLAG_S02_FOLLOWED", "FLAG_S04_SAW_TUE", "FLAG_S04_SAW_WED",
                         "FLAG_S04_SAW_THU", "FLAG_S04_SAW_FRI", "FLAG_S04_HEARD_VOICEMAIL" })
                EditorGUILayout.LabelField(flag, session.State.TryGetBool(flag, out bool value) ? value.ToString() : "unset");

            EditorGUILayout.Space();
            if (GUILayout.Button("Preview Choice after real S01")) PreviewChoice(chapter, s02);
            if (GUILayout.Button("Preview S04 via Stay after real S01")) PreviewWeek(chapter, s02, videos);
            if (GUILayout.Button("Fast-forward current video to its end")) FastForwardVideo(chapter, s02, videos, finale);
            if (GUILayout.Button("Explicit Restart from S01 / V00"))
            {
                if (!chapter.RestartFromS01()) Debug.LogWarning("H3 restart requires the active original S1 Opening.", chapter);
            }
        }

        private static bool Ready(PostOfficeChapterOneController chapter)
        {
            if (chapter == null || !chapter.IsActive || chapter.opening == null ||
                !chapter.opening.OpeningFinished ||
                chapter.config.entryMode != PostOfficeEntryMode.ContinuousChapterOne)
            {
                Debug.LogWarning("Finish the real S01 in continuous mode before using H3 phase previews.", chapter);
                return false;
            }
            return true;
        }

        private static void PreviewChoice(PostOfficeChapterOneController chapter, PostOfficeS02Controller s02)
        {
            if (!Ready(chapter)) return;
            if (chapter.Phase == PostOfficeChapterPhase.S02Evening)
                chapter.TryCompletePhase(chapter.CurrentTicket);
            if (chapter.Phase == PostOfficeChapterPhase.V02 && s02 != null && chapter.sequencePresenter.IsPlaying)
                chapter.sequencePresenter.AdvanceClock(s02.video02.duration + .01f - chapter.sequencePresenter.Elapsed);
            if (chapter.Phase != PostOfficeChapterPhase.Choice)
                Debug.LogWarning("Choice preview needs an active S02 evening or V02 phase.", chapter);
        }

        private static void PreviewWeek(PostOfficeChapterOneController chapter,
            PostOfficeS02Controller s02, PostOfficeChapterVideoController videos)
        {
            if (!Ready(chapter) || videos == null) return;
            if (chapter.Phase == PostOfficeChapterPhase.S02Evening || chapter.Phase == PostOfficeChapterPhase.V02)
                PreviewChoice(chapter, s02);
            if (chapter.Phase == PostOfficeChapterPhase.Choice)
                chapter.TryCommitBranch(PostOfficeBranch.Stay, chapter.CurrentTicket);
            if (chapter.Phase == PostOfficeChapterPhase.S02Stay)
                chapter.TryCompletePhase(chapter.CurrentTicket);
            if (chapter.Phase == PostOfficeChapterPhase.V03Follow && chapter.sequencePresenter.IsPlaying)
                chapter.sequencePresenter.AdvanceClock(videos.video03.duration + .01f - chapter.sequencePresenter.Elapsed);
            if (chapter.Phase == PostOfficeChapterPhase.V04Dinner && chapter.sequencePresenter.IsPlaying)
                chapter.sequencePresenter.AdvanceClock(videos.video04.duration + .01f - chapter.sequencePresenter.Elapsed);
            if (chapter.Phase != PostOfficeChapterPhase.S04Week)
                Debug.LogWarning("Week preview stopped before S04; check video preparation and Console.", chapter);
        }

        private static void FastForwardVideo(PostOfficeChapterOneController chapter,
            PostOfficeS02Controller s02, PostOfficeChapterVideoController videos,
            PostOfficeFinaleController finale)
        {
            if (!Ready(chapter) || !chapter.sequencePresenter.IsPlaying) return;
            float duration;
            switch (chapter.Phase)
            {
                case PostOfficeChapterPhase.V02 when s02 != null: duration = s02.video02.duration; break;
                case PostOfficeChapterPhase.V03Follow when videos != null: duration = videos.video03.duration; break;
                case PostOfficeChapterPhase.V04Dinner when videos != null: duration = videos.video04.duration; break;
                case PostOfficeChapterPhase.V05 when finale != null: duration = finale.video05.duration; break;
                default:
                    Debug.LogWarning("Only an active V02–V05 video can be fast-forwarded.", chapter);
                    return;
            }
            chapter.sequencePresenter.AdvanceClock(Mathf.Max(.01f, duration + .01f - chapter.sequencePresenter.Elapsed));
        }
    }
}
#endif
