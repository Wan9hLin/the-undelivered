using System;
using System.Collections.Generic;
using ImPossible.PostOffice.H3;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Video;

namespace ImPossible.PostOffice.H4
{
    /// <summary>S05's V06, with an explicit covered handoff directly to S06.</summary>
    [DisallowMultipleComponent]
    public sealed class PostOfficeS05V06Bridge : MonoBehaviour
    {
        // Keep AwaitS06's serialized value after removing the former V07 stage.
        public enum S05Stage { AwaitChapterOne = 0, V06 = 1, AwaitS06 = 3 }
        [FormerlySerializedAs("enableTemporaryV06Bridge")]
        public bool enableChapterTwoEntry = true;
        public PostOfficeChapterOneController chapter;
        public PostOfficeFinaleController finale;
        public S1OpeningController opening;
        public PlayerControlGate controlGate;
        public SharedSequencePresenter presenter;
        public S1VideoPlayback playback;
        public VideoClip video06Clip;
        [SerializeField] private S05Stage stage;

        private SharedGameSession session;
        private SharedSequenceDefinition definition;
        private SharedSequencePresenter.Run sequence;
        private S1VideoPlayback.Playback movie;
        private PlayerControlGate.Lease hold;
        private int generation = -1, consumedGeneration = -1;
        private bool moviePaused;
        private bool[] movieSourceMutes = Array.Empty<bool>();
        private readonly List<KeyValuePair<AudioSource, AudioClip>> pausedAudio =
            new List<KeyValuePair<AudioSource, AudioClip>>();

        public bool IsPlayingVideo => session != null && generation == session.RunGeneration &&
            stage == S05Stage.V06 && movie != null && !movie.IsDone;
        public string DevelopmentVideoId => IsPlayingVideo ? "V06" : null;
        public S1VideoPlayback.Playback FormalPlayback => movie;
        public S05Stage Stage => stage;
        public bool IsReadyForS06 => stage == S05Stage.AwaitS06 && session != null &&
            generation >= 0 && generation == session.RunGeneration;
        public bool LastVideoSucceeded { get; private set; }
        public bool LastVideoWasSkipped { get; private set; }
        public string LastVideoFailure { get; private set; }
        public int VideoStartedCount { get; private set; }
        public event Action<int> S06Ready;
        public event Action S06Cancelled;
        public int Generation => generation;

        /// <summary>The next owner must already hold its cover and control lease.</summary>
        public bool ReleaseToS06(int expectedGeneration)
        {
            if (!IsReadyForS06 || expectedGeneration != generation ||
                session == null || expectedGeneration != session.RunGeneration) return false;
            if (presenter != null && presenter.panel != null) presenter.panel.SetActive(false);
            pausedAudio.Clear(); // S06 explicitly starts its own office ambience; old film-era cues stay stopped.
            hold?.Dispose(); hold = null;
            return true;
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            session = SharedGameSession.Ensure();
            session.RunResetting += ResetForRun;
            if (chapter != null)
            {
                chapter.ChapterCompleted += ChapterCompleted;
                chapter.ChapterCancelled += ChapterCancelled;
            }
        }

        private void Start()
        {
            if (chapter != null && chapter.Phase == PostOfficeChapterPhase.Completed)
                ChapterCompleted(chapter.Generation);
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= ResetForRun;
            if (chapter != null)
            {
                chapter.ChapterCompleted -= ChapterCompleted;
                chapter.ChapterCancelled -= ChapterCancelled;
            }
            ClearPresentation(true);
        }

        private void ChapterCompleted(int completedGeneration)
        {
            if (!enableChapterTwoEntry || !isActiveAndEnabled || session == null || chapter == null ||
                chapter.Phase != PostOfficeChapterPhase.Completed || completedGeneration != session.RunGeneration ||
                consumedGeneration == completedGeneration) return;
            if (presenter == null || presenter.panel == null || presenter.background == null ||
                playback == null || controlGate == null || finale == null)
            {
                Debug.LogError("H4 V06: configure the presenter, playback, finale and control gate before playing.", this);
                return;
            }

            generation = consumedGeneration = completedGeneration;
            LastVideoSucceeded = LastVideoWasSkipped = false;
            LastVideoFailure = null;
            moviePaused = false;
            stage = S05Stage.V06;
            hold = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Preserve);
            controlGate.ConsumeInput();
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (source.gameObject.scene == gameObject.scene && source.isPlaying)
                {
                    pausedAudio.Add(new KeyValuePair<AudioSource, AudioClip>(source, source.clip));
                    source.Pause();
                }

            definition = ScriptableObject.CreateInstance<SharedSequenceDefinition>();
            definition.hideFlags = HideFlags.DontSave;
            definition.sequenceId = "V06";
            definition.duration = float.MaxValue;
            definition.fadeOutSeconds = 0f;
            sequence = presenter.Play(definition);
            // Our opaque surface now owns the boundary before H3 relinquishes its cover and lease.
            finale.ReleaseCompletedBoundary();
            movie = playback.Begin(video06Clip, presenter, sequence,
                opening != null ? opening.audioFeedback?.router : null, S1VideoPlayback.Framing.Letterbox);
            VideoStartedCount++;
        }

        private void LateUpdate()
        {
            if (stage == S05Stage.AwaitChapterOne) return;
            if (!enableChapterTwoEntry || session == null || generation != session.RunGeneration)
            { ClearPresentation(true); return; }
            if (stage == S05Stage.AwaitS06 || movie == null) return;
            if (Time.timeScale <= 0f)
            {
                movie.LastProgressAt = Time.realtimeSinceStartup;
                if (!moviePaused && movie.Player != null && movie.Player.isPrepared)
                {
                    moviePaused = true;
                    movie.Player.Pause();
                    var sources = movie.AudioSources ?? Array.Empty<AudioSource>();
                    movieSourceMutes = new bool[sources.Length];
                    for (int i = 0; i < sources.Length; i++)
                    {
                        if (sources[i] == null) continue;
                        movieSourceMutes[i] = sources[i].mute;
                        sources[i].Pause();
                        // Video's external audio provider can keep isPlaying=true while paused.
                        sources[i].mute = true;
                    }
                }
                return;
            }
            if (moviePaused && !movie.IsDone && movie.Player != null)
            {
                moviePaused = false;
                movie.Player.Play();
                var sources = movie.AudioSources ?? Array.Empty<AudioSource>();
                for (int i = 0; i < sources.Length; i++)
                    if (sources[i] != null)
                    {
                        sources[i].mute = i < movieSourceMutes.Length && movieSourceMutes[i];
                        sources[i].UnPause();
                    }
                movieSourceMutes = Array.Empty<bool>();
            }
            if (!movie.IsDone) return;
            if (movie.WasCancelled) { ClearPresentation(true); return; }

            LastVideoSucceeded = movie.Succeeded;
            LastVideoWasSkipped = movie.WasSkipped;
            LastVideoFailure = movie.Failure;
            if (!movie.Succeeded)
                Debug.LogWarning("H4 V06: video unavailable; continuing directly to S06. " + movie.Failure, this);
            HoldForS06();
        }

        private void HoldForS06()
        {
            if (stage != S05Stage.V06 || session == null || generation != session.RunGeneration) return;
            stage = S05Stage.AwaitS06;
            ClearMovie();
            // Keep a safe black endpoint when the next phase is absent or disabled.
            presenter.background.color = Color.black;
            presenter.panel.SetActive(true);
            if (presenter.stillImage != null) presenter.stillImage.gameObject.SetActive(false);
            S06Ready?.Invoke(generation);
        }

        public bool TrySkipDevelopmentVideo()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!IsPlayingVideo || Time.timeScale <= 0f) return false;
            return playback.TrySkip(movie);
#else
            return false;
#endif
        }

        private void ChapterCancelled(int ignored) => ClearPresentation(true);
        private void ResetForRun()
        {
            ClearPresentation(true);
            consumedGeneration = -1;
            VideoStartedCount = 0;
            LastVideoSucceeded = LastVideoWasSkipped = false;
            LastVideoFailure = null;
        }

        private void ClearMovie()
        {
            var previous = movie;
            movie = null;
            if (previous != null && playback != null)
            {
                if (!previous.IsDone) playback.Cancel();
                else playback.Release(previous);
            }
            if (sequence != null && !sequence.IsDone && presenter != null) presenter.Cancel();
            sequence = null;
            if (definition != null) Destroy(definition);
            definition = null;
            moviePaused = false;
            movieSourceMutes = Array.Empty<bool>();
        }

        private void RestoreAudio()
        {
            foreach (var item in pausedAudio)
                if (item.Key != null && item.Key.isActiveAndEnabled && item.Key.clip == item.Value) item.Key.UnPause();
            pausedAudio.Clear();
        }

        private void ClearPresentation(bool restoreAudio)
        {
            if (generation >= 0) S06Cancelled?.Invoke();
            ClearMovie();
            if (presenter != null && presenter.panel != null) presenter.panel.SetActive(false);
            if (restoreAudio) RestoreAudio(); else pausedAudio.Clear();
            hold?.Dispose(); hold = null;
            generation = -1;
            stage = S05Stage.AwaitChapterOne;
        }
    }
}
