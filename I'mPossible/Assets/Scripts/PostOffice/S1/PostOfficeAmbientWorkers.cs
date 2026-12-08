using System;
using ImPossible.PostOffice.H3;
using UnityEngine;

namespace ImPossible.PostOffice.S1
{
    /// <summary>Background work only; never owns input, story progression, or NPC root motion.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animation))]
    public sealed class PostOfficeAmbientWorkers : MonoBehaviour
    {
        [Serializable]
        public sealed class Worker
        {
            public GameObject character;
            public AnimationClip workLoop;
            [Range(0f, 1f)] public float startOffset;
        }

        public PostOfficeChapterOneController chapter;
        public Worker[] workers = Array.Empty<Worker>();
        private Animation playback;
        private bool working;
        private bool s06Working;
        private bool s10Working;
        private PostOfficeChapterVideoController chapterVideos;
        private PostOfficeChapterOneController.PhaseTicket presentationTicket;
        private bool retainingForVideo;

        private void OnEnable()
        {
            playback = GetComponent<Animation>();
            playback.playAutomatically = false;
            playback.cullingType = AnimationCullingType.AlwaysAnimate;
            for (int i = 0; i < workers.Length; i++)
            {
                var worker = workers[i];
                if (worker.character == null || worker.workLoop == null) continue;
                playback.AddClip(worker.workLoop, StateName(i));
                var state = playback[StateName(i)];
                state.layer = i;
                state.blendMode = AnimationBlendMode.Blend;
                state.wrapMode = WrapMode.Loop;
                state.AddMixingTransform(worker.character.transform, true);
            }
            if (chapter != null)
            {
                chapter.PhaseEntered += OnPhase;
                chapter.ChapterCancelled += OnCancelled;
                chapterVideos = chapter.GetComponent<PostOfficeChapterVideoController>();
                if (chapterVideos != null) chapterVideos.OfficePresentationReleased += ReleaseForVideo;
                presentationTicket = chapter.CurrentTicket;
            }
            SetWorking(chapter == null || ShowsWorkers(chapter.Phase), true);
        }

        private void OnDisable()
        {
            if (chapter != null)
            {
                chapter.PhaseEntered -= OnPhase;
                chapter.ChapterCancelled -= OnCancelled;
            }
            if (chapterVideos != null) chapterVideos.OfficePresentationReleased -= ReleaseForVideo;
            if (playback != null) playback.Stop();
            working = false;
            s06Working = false;
            s10Working = false;
            retainingForVideo = false;
        }

        private void OnPhase(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            bool keepWorkers = working && presentationTicket.Phase == PostOfficeChapterPhase.S02Stay &&
                presentationTicket.Generation == ticket.Generation && ticket.Phase == PostOfficeChapterPhase.V04Dinner &&
                chapterVideos != null && chapterVideos.isActiveAndEnabled;
            presentationTicket = ticket;
            s06Working = false;
            s10Working = false;
            retainingForVideo = keepWorkers;
            if (keepWorkers) return;
            SetWorking(ShowsWorkers(ticket.Phase), ticket.Phase == PostOfficeChapterPhase.S01Opening);
        }

        private void ReleaseForVideo(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (!retainingForVideo || !presentationTicket.Equals(ticket)) return;
            retainingForVideo = false;
            SetWorking(false, false);
        }

        private void OnCancelled(int generation)
        {
            retainingForVideo = s06Working = s10Working = false;
            SetWorking(false, false);
        }

        /// <summary>S10 can show the existing seated workers without starting an earlier chapter.</summary>
        public void SetS10Working(bool show)
        {
            if (!isActiveAndEnabled || chapter == null) return;
            s10Working = show;
            SetWorking(s10Working || s06Working || ShowsWorkers(chapter.Phase), false);
        }

        /// <summary>S06 owns only its own extension of the seated work presentation.</summary>
        public void SetS06Working(bool show)
        {
            if (!isActiveAndEnabled || chapter == null || show && chapter.Phase != PostOfficeChapterPhase.Completed) return;
            s06Working = show;
            SetWorking(s06Working || ShowsWorkers(chapter.Phase), false);
        }

        /// <summary>The weekly presentation owns seated visibility only during S04.</summary>
        public void SetWeekWorking(bool show)
        {
            if (!isActiveAndEnabled || chapter == null || chapter.Phase != PostOfficeChapterPhase.S04Week || working == show) return;
            SetWorking(show, false);
        }

        private void SetWorking(bool show, bool restart)
        {
            if (!show) playback.Stop();
            for (int i = 0; i < workers.Length; i++)
            {
                var worker = workers[i];
                if (worker.character == null) continue;
                worker.character.SetActive(show);
                if (!show || worker.workLoop == null || (working && !restart)) continue;
                var state = playback[StateName(i)];
                state.time = worker.workLoop.length * worker.startOffset;
                state.weight = 1f;
                state.enabled = true;
            }
            working = show;
            // Sample immediately so a Restart cannot expose a standing / stale pose for one frame.
            if (show) playback.Sample();
        }

        private static string StateName(int index) => "SeatedWork_" + index;

        private bool ShowsWorkers(PostOfficeChapterPhase phase) =>
            phase == PostOfficeChapterPhase.S01Opening ||
            phase == PostOfficeChapterPhase.S01StandaloneComplete ||
            phase == PostOfficeChapterPhase.S02Evening ||
            phase == PostOfficeChapterPhase.V02 ||
            phase == PostOfficeChapterPhase.Choice ||
            phase == PostOfficeChapterPhase.S02Stay ||
            phase == PostOfficeChapterPhase.S04Week && ShowsSeatedWeek();

        private bool ShowsSeatedWeek()
        {
            var week = chapter != null ? chapter.GetComponent<PostOfficeWeekController>() : null;
            return week != null && week.coworkers != null && week.coworkers.isActiveAndEnabled &&
                week.coworkers.IsSeatedWorkday(week.Elapsed);
        }
    }
}
