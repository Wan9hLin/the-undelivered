using System.Collections;
using System.Collections.Generic;
using ImPossible.Localization;
using ImPossible.PostOffice.Common;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImPossible.PostOffice.H3
{
    /// <summary>V03/V04 share one opaque bridge; only a valid completed run advances the chapter.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-90)]
    public sealed class PostOfficeChapterVideoController : MonoBehaviour
    {
        public PostOfficeChapterOneController chapter;
        public S1OpeningController opening;
        public PostOfficePlayerModeAdapter modes;
        public PostOfficeS02Controller evening;
        public PlayerControlGate controlGate;
        public SharedSequencePresenter presenter;
        public SharedSequenceDefinition video03, video04;
        public PostOfficeCaptionTimeline video04Captions;
        public Image backdrop;
        public TMP_Text caption, propText;
        public GameObject propPanel;
        [Header("Optional V03 storyboard")]
        public PostOfficeStoryboardTimeline video03Storyboard;
        public RawImage video03StoryboardImage;
        [Header("Optional V04 storyboard")]
        public PostOfficeStoryboardTimeline video04Storyboard;
        public RawImage video04StoryboardImage;
        public GameObject video04StoryboardViewport;
        [Header("Optional formal V03 / V04")]
        public UnityEngine.Video.VideoClip video03Clip, video04Clip;
        public S1VideoPlayback formalPlayback;
        [Header("Video entry transitions")]
        [Min(.01f)] public float videoFadeToBlackSeconds = .6f;
        [Min(.01f)] public float videoBlackHoldSeconds = .25f;
        [SerializeField] private float phaseElapsed;
        [SerializeField] private bool weekPrepared;
        [SerializeField] private int weekGeneration = -1;
        private PostOfficeChapterOneController.PhaseTicket currentTicket;
        private SharedSequencePresenter.Run videoRun;
        private SharedSequenceDefinition currentVideo;
        private PlayerControlGate.Lease bridgeLease;
        private bool hasEntered;
        private PostOfficeMailDeck weekDeck;
        private PostOfficeAutomaticWork weekWork;
        private bool storyboardActive;
        private int storyboardFrame = -1;
        private PostOfficeStoryboardTimeline activeStoryboard;
        private RawImage activeStoryboardImage;
        private SharedSequenceDefinition formalDefinition;
        private S1VideoPlayback.Playback movieRun;
        private bool ownsVideoAudio, moviePaused;
        private Coroutine transitionRoutine;
        private bool followExitCovered;
        private int backdropSibling = -1;
        private readonly List<KeyValuePair<GameObject, bool>> storyboardHidden = new List<KeyValuePair<GameObject, bool>>();
        public float PhaseElapsed => phaseElapsed;
        public bool WeekPrepared => weekPrepared && weekGeneration == chapter.Generation;
        public PostOfficeMailDeck WeekDeck => WeekPrepared ? opening.ExternalDeskState : null;
        /// <summary>Retained office visuals may reset once entry is opaque, or when that entry is cancelled.</summary>
        public event System.Action<PostOfficeChapterOneController.PhaseTicket> OfficePresentationReleased;

        private void Awake()
        {
            if (chapter == null || opening == null || modes == null || evening == null || controlGate == null ||
                presenter == null || video03 == null || video04 == null || video04Captions == null || backdrop == null ||
                caption == null || propText == null || propPanel == null)
            {
                Debug.LogError("Chapter videos need the chapter, desk, controls, S02 environment, V03/V04 resources and dedicated presentation references.", this);
                enabled = false;
            }
        }
        private void OnEnable()
        {
            if (chapter == null || presenter == null) return;
            chapter.PhaseEntered += Enter;
            chapter.ChapterCancelled += Cancel;
            presenter.Completed += VideoCompleted;
            presenter.Cancelled += VideoCancelled;
            LocalizationManager.LanguageChanged += LanguageChanged;
        }
        private void Start() { if (chapter != null && chapter.IsActive) Enter(chapter.CurrentTicket); }
        private void OnDisable()
        {
            if (chapter != null) { chapter.PhaseEntered -= Enter; chapter.ChapterCancelled -= Cancel; }
            if (presenter != null) { presenter.Completed -= VideoCompleted; presenter.Cancelled -= VideoCancelled; }
            LocalizationManager.LanguageChanged -= LanguageChanged;
            StopTransition(); CancelOwnedVideo(); ReleaseBridge(); ClearText();
            if (weekDeck != null && opening != null && opening.HasExternalDeskSession &&
                (currentTicket.Phase == PostOfficeChapterPhase.S04Week || currentTicket.Phase == PostOfficeChapterPhase.V04Dinner))
                opening.CancelDeskSession();
            ResetWeek(); hasEntered = false;
        }
        private void Cancel(int generation)
        {
            StopTransition(); CancelOwnedVideo(); ReleaseBridge(); ClearText(); ResetWeek(); hasEntered = false;
        }
        private void ResetWeek() { weekDeck = null; weekWork = null; weekPrepared = false; weekGeneration = -1; }
        private void Enter(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (!chapter.IsCurrent(ticket) || hasEntered && chapter.IsCurrent(currentTicket)) return;
            bool movie = ticket.Phase == PostOfficeChapterPhase.V03Follow || ticket.Phase == PostOfficeChapterPhase.V04Dinner;
            bool carryingBlack = movie && currentTicket.Phase == PostOfficeChapterPhase.V03Follow &&
                backdropSibling >= 0 && backdrop.gameObject.activeSelf && backdrop.color.a >= 1f;
            StopTransition();
            if (movie) CoverBridge(carryingBlack ? 1f : 0f, true);
            CancelOwnedVideo(); ClearText(); currentTicket = ticket; hasEntered = true; phaseElapsed = 0f;
            if (movie)
            {
                transitionRoutine = StartCoroutine(EnterVideoAfterBlack(ticket, carryingBlack));
            }
            else if (ticket.Phase == PostOfficeChapterPhase.S04Week)
            {
                // Also makes the existing Editor-only phase preview leave a valid
                // desk if it skips V04 before its BeforeReveal window.
                CoverBridge();
                if (!PrepareWeekDesk(ticket)) return;
                ReleaseBridge(); controlGate.ConsumeInput();
            }
            else
            {
                ReleaseBridge();
                if (ticket.Phase == PostOfficeChapterPhase.S01Opening) ResetWeek();
            }
        }
        private IEnumerator EnterVideoAfterBlack(PostOfficeChapterOneController.PhaseTicket ticket, bool alreadyBlack)
        {
            if (!alreadyBlack) yield return FadeToBlack(ticket);
            // A pause can arrive on the last fade frame, before its deferred cleanup resumes.
            while (chapter.IsCurrent(ticket) && Time.timeScale <= 0f) yield return null;
            if (!chapter.IsCurrent(ticket)) yield break;
            OfficePresentationReleased?.Invoke(ticket);
            if (!chapter.IsCurrent(ticket)) yield break;
            opening.CancelDeskSession();
            if (ticket.Phase == PostOfficeChapterPhase.V04Dinner) modes.Sit(chapter.seatPose, false);
            float elapsed = 0f;
            while (chapter.IsCurrent(ticket) && elapsed < Mathf.Max(.01f, videoBlackHoldSeconds))
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
            while (chapter.IsCurrent(ticket) && Time.timeScale <= 0f) yield return null;
            if (!chapter.IsCurrent(ticket)) yield break;
            transitionRoutine = null;
            presenter.entryCameraPose = ticket.Phase == PostOfficeChapterPhase.V04Dinner ? chapter.seatPose : null;
            presenter.exitCameraPose = chapter.seatPose;
            currentVideo = ticket.Phase == PostOfficeChapterPhase.V03Follow ? video03 : video04;
            var clip = ticket.Phase == PostOfficeChapterPhase.V03Follow ? video03Clip : video04Clip;
            if (clip != null && formalPlayback != null)
            {
                formalDefinition = Instantiate(currentVideo);
                formalDefinition.hideFlags = HideFlags.DontSave;
                formalDefinition.duration = float.MaxValue;
                formalDefinition.fadeOutSeconds = 0f;
                videoRun = PlaySequence(formalDefinition, ticket);
                ownsVideoAudio = true;
                opening.audioFeedback?.SetVideoPaused(true);
                movieRun = formalPlayback.Begin(clip, presenter, videoRun, opening.audioFeedback?.router);
            }
            else
            {
                videoRun = PlaySequence(currentVideo, ticket);
                StartStoryboard();
            }
            RestoreBackdropOrder();
            RefreshText();
        }
        private IEnumerator FadeToBlack(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            CoverBridge(0f, true);
            float elapsed = 0f;
            float duration = Mathf.Max(.01f, videoFadeToBlackSeconds);
            while (chapter.IsCurrent(ticket) && elapsed < duration)
            {
                elapsed += Time.deltaTime;
                backdrop.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
                yield return null;
            }
            if (chapter.IsCurrent(ticket)) backdrop.color = Color.black;
        }
        private void StopTransition()
        {
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = null;
            followExitCovered = false;
            // Consumers match the exact ticket, so cancelling an old entry cannot reset a new run.
            OfficePresentationReleased?.Invoke(currentTicket);
        }
        private SharedSequencePresenter.Run PlaySequence(SharedSequenceDefinition definition,
            PostOfficeChapterOneController.PhaseTicket ticket)
        {
            return presenter.Play(definition, () =>
            {
                if (chapter.IsCurrent(ticket) && ticket.Phase == PostOfficeChapterPhase.V04Dinner)
                    PrepareWeekDesk(ticket);
            });
        }
        private void CancelOwnedVideo()
        {
            StopStoryboard();
            var run = videoRun;
            videoRun = null; currentVideo = null;
            ReleaseFormalVideo();
            if (run != null && !run.IsDone && presenter != null && presenter.IsPlaying) presenter.Cancel();
        }
        private void VideoCompleted(string id)
        {
            var run = videoRun;
            if (run == null || run.SequenceId != id || !run.IsDone || run.WasCancelled || !chapter.IsCurrent(currentTicket)) return;
            var ticket = currentTicket;
            if (ticket.Phase == PostOfficeChapterPhase.V04Dinner && !WeekPrepared)
            {
                Debug.LogError("V04 cannot reveal an unprepared S04 desk.", this);
                return;
            }
            // The fallback already fades its final still; cover its release too.
            if (ticket.Phase == PostOfficeChapterPhase.V03Follow) CoverBridge(1f, true);
            StopStoryboard();
            ReleaseFormalVideo();
            videoRun = null; currentVideo = null;
            chapter.TryCompletePhase(ticket);
        }
        private void VideoCancelled(string id)
        {
            if (videoRun == null || videoRun.SequenceId != id || !chapter.IsCurrent(currentTicket)) return;
            // A cancelled presentation is never a successful phase completion.
            StopTransition();
            StopStoryboard();
            ReleaseFormalVideo();
            videoRun = null; currentVideo = null; ClearText();
            ReleaseBridge();
        }
        public bool TrySkipDevelopmentVideo()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (movieRun == null || videoRun == null || !chapter.IsCurrent(currentTicket) || Time.timeScale <= 0f) return false;
            if (transitionRoutine != null) return true; // Already completing this clip; absorb repeated DEV clicks.
            if (!movieRun.IsDone && !formalPlayback.TrySkip(movieRun)) return false;
            if (!movieRun.Succeeded) return false;
            CompleteFormalVideo();
            return true;
#else
            return false;
#endif
        }
        private void CompleteFormalVideo()
        {
            if (formalDefinition == null || videoRun == null || videoRun.IsDone || !chapter.IsCurrent(currentTicket)) return;
            if (currentTicket.Phase == PostOfficeChapterPhase.V03Follow && !followExitCovered)
            {
                if (transitionRoutine == null) transitionRoutine = StartCoroutine(FinishFollowBehindBlack(currentTicket));
                return;
            }
            formalDefinition.duration = presenter.Elapsed;
            presenter.AdvanceClock(.01f);
        }
        private IEnumerator FinishFollowBehindBlack(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            yield return FadeToBlack(ticket);
            if (!chapter.IsCurrent(ticket)) yield break;
            followExitCovered = true;
            transitionRoutine = null;
            CompleteFormalVideo();
        }
        private void StartVideoFallback()
        {
            var ticket = currentTicket;
            videoRun = null;
            ReleaseFormalVideo();
            presenter.Cancel();
            if (!chapter.IsCurrent(ticket)) return;
            videoRun = PlaySequence(currentVideo, ticket);
            StartStoryboard();
            RefreshText();
        }
        private void ReleaseFormalVideo()
        {
            var movie = movieRun;
            movieRun = null;
            if (movie != null && formalPlayback != null) formalPlayback.Release(movie);
            if (formalDefinition != null) Destroy(formalDefinition);
            formalDefinition = null;
            moviePaused = false;
            if (ownsVideoAudio) opening.audioFeedback?.SetVideoPaused(false);
            ownsVideoAudio = false;
        }
        private void StartStoryboard()
        {
            StopStoryboard();
            bool dinner = currentTicket.Phase == PostOfficeChapterPhase.V04Dinner;
            var timeline = dinner ? video04Storyboard : video03Storyboard;
            var image = dinner ? video04StoryboardImage : video03StoryboardImage;
            if (timeline == null || image == null || dinner && video04StoryboardViewport == null) return;
            if (!timeline.IsValidFor(currentVideo.sequenceId, currentVideo.duration, out string reason))
            {
                Debug.LogWarning(currentVideo.sequenceId + " storyboard unavailable; using its original placeholder. " + reason, this);
                return;
            }
            activeStoryboard = timeline;
            activeStoryboardImage = image;
            storyboardActive = true;
            HideForStoryboard(presenter.title);
            HideForStoryboard(presenter.subtitle);
            HideForStoryboard(presenter.progress);
            HideForStoryboard(presenter.stillImage);
            if (dinner) video04StoryboardViewport.SetActive(true);
            image.gameObject.SetActive(true);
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
            ClearStoryboardImage(video03StoryboardImage);
            ClearStoryboardImage(video04StoryboardImage);
            if (video04StoryboardViewport != null) video04StoryboardViewport.SetActive(false);
            activeStoryboard = null;
            activeStoryboardImage = null;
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
            float duration = Mathf.Max(.01f, currentVideo.duration);
            float fade = Mathf.Clamp(currentVideo.fadeOutSeconds, 0f, duration);
            float alpha = fade <= 0f ? 1f : Mathf.Clamp01((duration - presenter.Elapsed) / fade);
            activeStoryboardImage.color = new Color(1f, 1f, 1f, alpha);
        }
        private bool PrepareWeekDesk(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (!chapter.IsCurrent(ticket)) return false;
            if (weekPrepared && weekGeneration == ticket.Generation) return true;
            evening.PrepareWeekEnvironment();
            modes.Sit(chapter.seatPose, false);
            var next = PostOfficeAutomaticWork.Weekday(opening.letters, 0);
            if (!opening.PrepareAutomaticDesk(next))
            {
                Debug.LogError("V04 could not prepare the automatic S04 desk behind its cover.", this);
                return false;
            }
            weekWork = next; weekDeck = opening.ExternalDeskState;
            weekGeneration = ticket.Generation; weekPrepared = true;
            // The same crane stays in its existing side-of-desk pose. Do not move,
            // replace, hide or re-land it when returning from the dinner video.
            return true;
        }
        public bool ResetWeekDesk(PostOfficeChapterOneController.PhaseTicket ticket, int day)
        {
            if (ticket.Phase != PostOfficeChapterPhase.S04Week || !chapter.IsCurrent(ticket) ||
                !WeekPrepared || weekWork == null) return false;
            var next = PostOfficeAutomaticWork.Weekday(opening.letters, day, weekWork.authoredIndices);
            if (!opening.PrepareAutomaticDesk(next))
            {
                Debug.LogError("S04 could not reset its daily desk behind the day transition.", this);
                return false;
            }
            weekWork = next; weekDeck = opening.ExternalDeskState;
            return true;
        }

        public bool StartWeekWork(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (ticket.Phase != PostOfficeChapterPhase.S04Week || !chapter.IsCurrent(ticket) ||
                !WeekPrepared || weekWork == null) return false;
            return opening.IsRepeatingAutomaticDesk || opening.BeginAutomaticDesk(weekWork);
        }
        private void LateUpdate()
        {
            if (transitionRoutine != null) return;
            if (videoRun == null || videoRun.IsDone || !chapter.IsCurrent(currentTicket)) return;
            if (movieRun != null)
            {
                ClearText();
                if (Time.timeScale <= 0f)
                {
                    movieRun.LastProgressAt = Time.realtimeSinceStartup;
                    if (movieRun.Player != null && movieRun.Player.isPlaying)
                        movieRun.Player.Pause();
                    moviePaused = true;
                    foreach (var audio in movieRun.AudioSources ?? System.Array.Empty<AudioSource>())
                        if (audio != null) audio.mute = true;
                    return;
                }
                if (moviePaused && movieRun.Player != null && movieRun.Player.isPrepared && !movieRun.IsDone)
                {
                    moviePaused = false;
                    movieRun.Player.Play();
                    foreach (var audio in movieRun.AudioSources ?? System.Array.Empty<AudioSource>())
                        if (audio != null) audio.mute = false;
                }
                phaseElapsed = movieRun.Player != null ? (float)movieRun.Player.time : 0f;
                if (movieRun.IsDone)
                {
                    if (movieRun.Succeeded) CompleteFormalVideo();
                    else StartVideoFallback();
                }
                return;
            }
            phaseElapsed = presenter.Elapsed;
            RefreshText();
        }
        private void LanguageChanged(string language)
        {
            if (videoRun != null && chapter.IsCurrent(currentTicket)) RefreshText();
        }
        private void RefreshText()
        {
            if (movieRun != null) { ClearText(); return; }
            if (storyboardActive) RefreshStoryboard();
            if (currentTicket.Phase != PostOfficeChapterPhase.V04Dinner) { ClearText(); return; }
            float seconds = presenter.Elapsed;
            string line = PostOfficeCaptionTimeline.KeyAt(video04Captions.captions, seconds);
            string prop = PostOfficeCaptionTimeline.KeyAt(video04Captions.props, seconds);
            // Authored envelope/note pictures have blank paper: read their text below
            // the image in a separate window, instead of covering it with the old prop box.
            string captionKey = storyboardActive && string.IsNullOrEmpty(line) ? prop : line;
            caption.text = string.IsNullOrEmpty(captionKey) ? "" : LocalizationManager.Get(captionKey);
            propPanel.SetActive(!storyboardActive && !string.IsNullOrEmpty(prop));
            propText.text = storyboardActive || string.IsNullOrEmpty(prop) ? "" : LocalizationManager.Get(prop);
            float alpha = currentVideo.fadeOutSeconds <= 0f ? 1f :
                Mathf.Clamp01((currentVideo.duration - seconds) / currentVideo.fadeOutSeconds);
            caption.alpha = propText.alpha = alpha;
        }
        private void CoverBridge(float alpha = 1f, bool foreground = false)
        {
            backdrop.color = new Color(0f, 0f, 0f, alpha);
            backdrop.gameObject.SetActive(true);
            if (foreground && backdropSibling < 0)
            {
                backdropSibling = backdrop.transform.GetSiblingIndex();
                backdrop.transform.SetAsLastSibling();
            }
            if (bridgeLease == null) bridgeLease = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Preserve);
            controlGate.ConsumeInput();
        }
        private void RestoreBackdropOrder()
        {
            if (backdropSibling < 0) return;
            if (backdrop != null) backdrop.transform.SetSiblingIndex(backdropSibling);
            backdropSibling = -1;
        }
        private void ReleaseBridge()
        {
            RestoreBackdropOrder();
            if (backdrop != null) { backdrop.color = Color.black; backdrop.gameObject.SetActive(false); }
            bridgeLease?.Dispose(); bridgeLease = null;
        }
        private void ClearText()
        {
            if (caption != null) caption.text = "";
            if (propText != null) propText.text = "";
            if (propPanel != null) propPanel.SetActive(false);
        }
    }
}
