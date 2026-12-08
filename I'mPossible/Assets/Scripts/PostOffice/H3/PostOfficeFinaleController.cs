using System.Collections.Generic;
using ImPossible.Localization;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Owns V05, the one automatic final imprint, and Chapter One's black exit.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-60)]
    public sealed class PostOfficeFinaleController : MonoBehaviour
    {
        public PostOfficeChapterOneController chapter;
        public PostOfficeWeekController week;
        public PostOfficeS02Controller evening;
        public PostOfficePlayerModeAdapter modes;
        public S1OpeningController opening;
        public PlayerControlGate controlGate;
        public SharedSequencePresenter presenter;
        public SharedSequenceDefinition video05;
        public PostOfficeCaptionTimeline video05Captions;
        public TMP_Text videoCaption;
        public Image exitCover;

        [Header("Optional V05 storyboard")]
        public PostOfficeStoryboardTimeline video05Storyboard;
        public RawImage video05StoryboardImage;
        public GameObject video05StoryboardViewport;

        [Header("Optional formal V05")]
        public UnityEngine.Video.VideoClip video05Clip;
        public S1VideoPlayback video05Playback;

        [SerializeField] private float phaseElapsed;
        [SerializeField] private float blackoutElapsed;
        [SerializeField] private bool finalDeskPrepared;
        [SerializeField] private bool finalStampFinished;
        private PostOfficeChapterOneController.PhaseTicket currentTicket;
        private PostOfficeChapterOneController.PhaseTicket videoTicket;
        private PostOfficeChapterOneController.PhaseTicket stampTicket;
        private PostOfficeChapterOneController.PhaseTicket blackoutTicket;
        private SharedSequencePresenter.Run videoRun;
        private S1VideoPlayback.Playback movieRun;
        private SharedSequenceDefinition formalDefinition;
        private bool moviePaused, ownsVideoAudio, ownsFinalStampFrame;
        private PlayerControlGate.Lease hold;
        private SharedGameSession session;
        private bool entered;
        private bool storyboardActive;
        private int storyboardFrame = -1;
        private PostOfficeStoryboardTimeline activeStoryboard;
        private RawImage activeStoryboardImage;
        private GameObject activeStoryboardViewport;
        private readonly List<KeyValuePair<GameObject, bool>> storyboardHidden = new List<KeyValuePair<GameObject, bool>>();

        public float PhaseElapsed => phaseElapsed;
        public float BlackoutElapsed => blackoutElapsed;
        public bool FinalDeskPrepared => finalDeskPrepared;
        public bool FinalStampFinished => finalStampFinished;
        public bool UsingFormalVideo => movieRun != null;
        public bool HasFormalVideoFrame => movieRun != null && movieRun.Player != null &&
            movieRun.Player.isPrepared && movieRun.Player.frame >= 0;
        public S1VideoPlayback.Playback FormalPlayback => movieRun;

        private void Awake()
        {
            if (chapter == null || week == null || evening == null || modes == null || opening == null ||
                controlGate == null || presenter == null || video05 == null || video05Captions == null ||
                videoCaption == null || exitCover == null || video05.sequenceId != "V05" ||
                video05Captions.sequenceId != "V05" || video05Captions.captions == null ||
                video05Captions.captions.Length != 11 || video05Captions.props == null ||
                video05Captions.props.Length != 3)
            {
                Debug.LogError("H3 finale needs V05, eleven dialogue cues, three shot beats and the original desk.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (chapter == null || presenter == null) return;
            session = SharedGameSession.Ensure();
            session.RunResetting += ResetForNewRun;
            chapter.PhaseEntered += Enter;
            chapter.ChapterCancelled += Cancel;
            presenter.Completed += VideoCompleted;
            presenter.Cancelled += VideoCancelled;
            LocalizationManager.LanguageChanged += LanguageChanged;
        }

        private void Start()
        {
            if (chapter != null && chapter.IsActive) Enter(chapter.CurrentTicket);
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= ResetForNewRun;
            if (chapter != null) { chapter.PhaseEntered -= Enter; chapter.ChapterCancelled -= Cancel; }
            if (presenter != null) { presenter.Completed -= VideoCompleted; presenter.Cancelled -= VideoCancelled; }
            LocalizationManager.LanguageChanged -= LanguageChanged;
            CancelOwnedVideo();
            if (opening != null && opening.HasExternalDeskSession &&
                (currentTicket.Phase == PostOfficeChapterPhase.FinalStamp ||
                 currentTicket.Phase == PostOfficeChapterPhase.Blackout))
                opening.CancelDeskSession();
            ClearPresentation(); ReleaseHold(); entered = false;
        }

        private void ResetForNewRun() => Cancel(0);

        private void Cancel(int generation)
        {
            CancelOwnedVideo();
            ClearPresentation(); ReleaseHold();
            phaseElapsed = blackoutElapsed = 0f;
            finalDeskPrepared = finalStampFinished = entered = false;
        }

        private void Enter(PostOfficeChapterOneController.PhaseTicket next)
        {
            // The chapter deliberately becomes inactive before publishing Completed.
            if (next.Phase == PostOfficeChapterPhase.Completed && entered &&
                currentTicket.Phase == PostOfficeChapterPhase.Blackout &&
                next.Generation == currentTicket.Generation)
            {
                currentTicket = next;
                phaseElapsed = blackoutElapsed;
                // Leave the black cover and input lease for H4's explicit handoff.
                return;
            }
            if (!chapter.IsCurrent(next) || entered && chapter.IsCurrent(currentTicket)) return;
            currentTicket = next; entered = true; phaseElapsed = 0f;
            switch (next.Phase)
            {
                case PostOfficeChapterPhase.V05:
                    StartVideo(next);
                    break;
                case PostOfficeChapterPhase.FinalStamp:
                    BeginFinalStamp(next);
                    break;
                case PostOfficeChapterPhase.Blackout:
                    BeginBlackout(next);
                    break;
                default:
                    CancelOwnedVideo(); ClearPresentation(); ReleaseHold();
                    finalDeskPrepared = finalStampFinished = false;
                    break;
            }
        }

        private void StartVideo(PostOfficeChapterOneController.PhaseTicket next)
        {
            StopStoryboard();
            HoldInput();
            exitCover.gameObject.SetActive(false);
            videoCaption.text = "";
            finalDeskPrepared = finalStampFinished = false;
            videoTicket = next;
            presenter.entryCameraPose = chapter.doorViewPose;
            presenter.exitCameraPose = chapter.finalStampViewPose;
            if (video05Clip != null && video05Playback != null)
            {
                formalDefinition = Instantiate(video05);
                formalDefinition.hideFlags = HideFlags.DontSave;
                formalDefinition.duration = float.MaxValue;
                formalDefinition.fadeOutSeconds = 0f;
                videoRun = presenter.Play(formalDefinition, () => { if (chapter.IsCurrent(next)) ShowCover(); });
                ownsVideoAudio = true;
                opening.audioFeedback?.SetVideoPaused(true);
                movieRun = video05Playback.Begin(video05Clip, presenter, videoRun, opening.audioFeedback?.router);
                week.ReleaseV05BridgeWhenVideoVisible();
                return;
            }
            // Keep the boundary covered; automatic work starts only after FinalStamp owns its ticket.
            videoRun = presenter.Play(video05, () => { if (chapter.IsCurrent(next)) ShowCover(); });
            StartStoryboard();
            RefreshCaption();
            week.ReleaseV05BridgeWhenVideoVisible();
        }

        private void VideoCompleted(string id)
        {
            var run = videoRun;
            if (run == null || run.SequenceId != id || !run.IsDone || run.WasCancelled ||
                !chapter.IsCurrent(videoTicket)) return;
            StopStoryboard();
            ReleaseFormalVideo();
            videoRun = null; videoCaption.text = "";
            chapter.TryCompletePhase(videoTicket);
        }

        private void VideoCancelled(string id)
        {
            if (videoRun == null || videoRun.SequenceId != id) return;
            StopStoryboard();
            ReleaseFormalVideo();
            videoRun = null; videoCaption.text = "";
            if (chapter.IsCurrent(videoTicket)) ShowCover();
        }

        private void BeginFinalStamp(PostOfficeChapterOneController.PhaseTicket next)
        {
            HoldInput();
            stampTicket = next;
            if (!finalDeskPrepared)
            {
                // Prepare before the first visible frame, after any temporary V05 exit has declined.
                ShowCover();
                CancelOwnedVideo();
                evening.PrepareWeekEnvironment();
                if (week.saturdayTransition != null && week.saturdayTransition.OwnsEvening)
                    evening.ApplyEveningLighting();
                modes.Sit(chapter.finalStampViewPose, false);
                finalDeskPrepared = opening.BeginAutomaticDesk(chapter.config.CreateFinalStampWork(), OnFinalStampCompleted);
            }
            if (!finalDeskPrepared)
            {
                Debug.LogError("Final stamp cannot start without its authored envelope and matching stamp.", this);
                return;
            }
            videoCaption.text = "";
            ownsFinalStampFrame = true;
            opening.SetAutomaticWorkFrame(true, true);
            exitCover.gameObject.SetActive(false); // Direct video cut to the prepared desk.
            controlGate.ConsumeInput();
        }

        private void OnFinalStampCompleted()
        {
            if (finalStampFinished || !finalDeskPrepared || !chapter.IsCurrent(stampTicket)) return;
            finalStampFinished = true;
            chapter.TryCompletePhase(stampTicket);
        }

        private void BeginBlackout(PostOfficeChapterOneController.PhaseTicket next)
        {
            blackoutTicket = next;
            blackoutElapsed = 0f;
            ShowCover();
            controlGate.ConsumeInput();
        }

        private void Update()
        {
            if (!entered || !chapter.IsCurrent(currentTicket)) return;
            if (currentTicket.Phase != PostOfficeChapterPhase.Blackout) return;
            blackoutElapsed += Mathf.Max(0f, Time.deltaTime);
            phaseElapsed = blackoutElapsed;
            if (blackoutElapsed >= chapter.config.blackoutSeconds)
                chapter.TryCompletePhase(blackoutTicket);
        }

        private void LateUpdate()
        {
            if (!entered || !chapter.IsCurrent(currentTicket) ||
                currentTicket.Phase != PostOfficeChapterPhase.V05 || videoRun == null) return;
            if (movieRun != null)
            {
                videoCaption.text = "";
                if (Time.timeScale <= 0f)
                {
                    movieRun.LastProgressAt = Time.realtimeSinceStartup;
                    if (!moviePaused && movieRun.Player != null && movieRun.Player.isPrepared)
                    {
                        moviePaused = true;
                        movieRun.Player.Pause();
                        foreach (var audio in movieRun.AudioSources ?? System.Array.Empty<AudioSource>()) audio?.Pause();
                    }
                    return;
                }
                if (moviePaused && movieRun.Player != null && !movieRun.IsDone)
                {
                    moviePaused = false;
                    movieRun.Player.Play();
                    foreach (var audio in movieRun.AudioSources ?? System.Array.Empty<AudioSource>()) audio?.UnPause();
                }
                phaseElapsed = movieRun.Player != null ? (float)movieRun.Player.time : 0f;
                week.ReleaseV05BridgeWhenVideoVisible();
                if (movieRun.IsDone)
                {
                    if (movieRun.Succeeded) CompleteFormalVideo();
                    else StartVideoFallback();
                }
                return;
            }
            phaseElapsed = presenter.Elapsed;
            RefreshCaption();
        }

        private void LanguageChanged(string language)
        {
            if (videoRun != null && chapter.IsCurrent(videoTicket)) RefreshCaption();
        }

        private void RefreshCaption()
        {
            if (movieRun != null) { videoCaption.text = ""; return; }
            if (storyboardActive) RefreshStoryboard();
            var key = PostOfficeCaptionTimeline.KeyAt(video05Captions.captions, presenter.Elapsed);
            videoCaption.text = string.IsNullOrEmpty(key) ? "" : LocalizationManager.Get(key);
            videoCaption.alpha = video05.fadeOutSeconds <= 0f ? 1f :
                Mathf.Clamp01((video05.duration - presenter.Elapsed) / video05.fadeOutSeconds);
        }

        private void StartStoryboard()
        {
            if (video05Storyboard == null || video05StoryboardImage == null || video05StoryboardViewport == null) return;
            if (!video05Storyboard.IsValidFor(video05.sequenceId, video05.duration, out string reason))
            {
                Debug.LogWarning("V05 storyboard unavailable; using its original placeholder. " + reason, this);
                return;
            }
            activeStoryboard = video05Storyboard;
            activeStoryboardImage = video05StoryboardImage;
            activeStoryboardViewport = video05StoryboardViewport;
            storyboardActive = true;
            HideForStoryboard(presenter.title);
            HideForStoryboard(presenter.subtitle);
            HideForStoryboard(presenter.progress);
            HideForStoryboard(presenter.stillImage);
            activeStoryboardViewport.SetActive(true);
            activeStoryboardImage.gameObject.SetActive(true);
        }

        private void HideForStoryboard(Component component)
        {
            if (component == null) return;
            var target = component.gameObject;
            storyboardHidden.Add(new KeyValuePair<GameObject, bool>(target, target.activeSelf));
            target.SetActive(false);
        }

        private void StopStoryboard()
        {
            storyboardActive = false;
            storyboardFrame = -1;
            ClearStoryboardImage(activeStoryboardImage);
            ClearStoryboardImage(video05StoryboardImage);
            if (activeStoryboardViewport != null) activeStoryboardViewport.SetActive(false);
            if (video05StoryboardViewport != null) video05StoryboardViewport.SetActive(false);
            activeStoryboard = null;
            activeStoryboardImage = null;
            activeStoryboardViewport = null;
            foreach (var hidden in storyboardHidden)
                if (hidden.Key != null) hidden.Key.SetActive(hidden.Value);
            storyboardHidden.Clear();
        }

        private static void ClearStoryboardImage(RawImage image)
        {
            if (image == null) return;
            image.texture = null;
            image.color = Color.white;
            image.gameObject.SetActive(false);
        }

        private void RefreshStoryboard()
        {
            int index = activeStoryboard.FrameIndexAt(presenter.Elapsed);
            if (index != storyboardFrame)
            {
                storyboardFrame = index;
                var frame = activeStoryboard.frames[index];
                activeStoryboardImage.texture = frame.image;
                var fitter = activeStoryboardImage.GetComponent<AspectRatioFitter>();
                if (fitter != null) fitter.aspectRatio = frame.aspectRatio;
            }
            float duration = Mathf.Max(.01f, video05.duration);
            float fade = Mathf.Clamp(video05.fadeOutSeconds, 0f, duration);
            float alpha = fade <= 0f ? 1f : Mathf.Clamp01((duration - presenter.Elapsed) / fade);
            activeStoryboardImage.color = new Color(1f, 1f, 1f, alpha);
        }

        private void HoldInput()
        {
            if (hold == null) hold = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Preserve);
            controlGate.ConsumeInput();
        }

        private void ShowCover()
        {
            exitCover.color = Color.black;
            exitCover.gameObject.SetActive(true);
        }

        private void CancelOwnedVideo()
        {
            StopStoryboard();
            var run = videoRun;
            videoRun = null;
            ReleaseFormalVideo();
            if (run != null && !run.IsDone && presenter != null && presenter.IsPlaying) presenter.Cancel();
        }

        public bool TrySkipDevelopmentVideo()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (movieRun == null || videoRun == null || !chapter.IsCurrent(videoTicket) || Time.timeScale <= 0f) return false;
            if (!movieRun.IsDone && !video05Playback.TrySkip(movieRun)) return false;
            if (!movieRun.Succeeded) return false;
            CompleteFormalVideo();
            return true;
#else
            return false;
#endif
        }

        private void CompleteFormalVideo()
        {
            if (formalDefinition == null || videoRun == null || videoRun.IsDone || !chapter.IsCurrent(videoTicket)) return;
            // Use the presenter's original preparation and completion callbacks, in the same frame.
            formalDefinition.duration = presenter.Elapsed;
            presenter.AdvanceClock(.01f);
        }

        private void StartVideoFallback()
        {
            var next = videoTicket;
            videoRun = null;
            ReleaseFormalVideo();
            presenter.Cancel();
            if (!chapter.IsCurrent(next)) return;
            videoRun = presenter.Play(video05, () => { if (chapter.IsCurrent(next)) ShowCover(); });
            StartStoryboard();
            RefreshCaption();
            week.ReleaseV05BridgeWhenVideoVisible();
        }

        private void ReleaseFormalVideo()
        {
            var movie = movieRun;
            movieRun = null;
            if (movie != null && video05Playback != null) video05Playback.Release(movie);
            if (formalDefinition != null) Destroy(formalDefinition);
            formalDefinition = null;
            moviePaused = false;
            if (ownsVideoAudio) opening.audioFeedback?.SetVideoPaused(false);
            ownsVideoAudio = false;
        }

        private void ClearPresentation()
        {
            if (ownsFinalStampFrame)
            {
                ownsFinalStampFrame = false;
                opening?.SetAutomaticWorkFrame(false, true);
            }
            StopStoryboard();
            if (videoCaption != null) videoCaption.text = "";
            if (exitCover != null) exitCover.gameObject.SetActive(false);
        }

        private void ReleaseHold()
        {
            hold?.Dispose(); hold = null;
        }

        /// <summary>H4 may release the completed black boundary after it owns the next scene.</summary>
        public void ReleaseCompletedBoundary()
        {
            if (chapter == null || chapter.Phase != PostOfficeChapterPhase.Completed) return;
            week.saturdayTransition?.Clear();
            ClearPresentation(); ReleaseHold();
        }
    }
}
