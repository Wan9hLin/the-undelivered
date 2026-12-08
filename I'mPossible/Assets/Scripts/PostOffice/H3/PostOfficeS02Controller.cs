using System.Collections;
using System.Collections.Generic;
using ImPossible.Localization;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImPossible.PostOffice.H3
{
    /// <summary>S02 clocks and presentation consume the chapter owner's generation-bound tickets.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class PostOfficeS02Controller : MonoBehaviour
    {
        public PostOfficeChapterOneController chapter;
        public S1OpeningController opening;
        public PostOfficePlayerModeAdapter modes;
        public PlayerControlGate controlGate;
        public SharedSequencePresenter presenter;
        public SharedSequenceDefinition video02;
        public PostOfficeCaptionTimeline video02Captions;
        [Header("Optional V02 storyboard")]
        public PostOfficeStoryboardTimeline video02Storyboard;
        public UnityEngine.UI.RawImage storyboardImage;
        public TMP_Text storyboardEnvelopeLabel;
        public PostOfficeDoorPresentation door;
        public TMP_Text timeCaption, videoCaption, envelopeText, messageText, boundaryTitle;
        public GameObject envelopePanel, messagePanel;
        public PostOfficeS02PhoneMessage phoneMessage;
        public Image transitionCover;
        public Light eveningSun, eveningLamp;
        public Color eveningSunColor = new Color(1f, .67f, .40f);
        public Color eveningLampColor = new Color(1f, .76f, .43f);
        [Min(0f)] public float eveningSunIntensity = 3f, eveningLampIntensity = 2.2f;
        public Vector3 eveningSunEuler = new Vector3(18f, 235f, 0f);
        [Header("S01 to S02 transition")]
        [Min(0f)] public float eveningBlackHoldSeconds = 0.35f;
        [Min(0.1f)] public float eveningRevealSeconds = 1.5f;
        [Header("S02 to V02 camera transition")]
        [Min(0.1f)] public float eveningCameraReturnSeconds = 1f;
        [Min(0f)] public float eveningCameraSettleSeconds = .8f;
        [Header("S02 office ambience")]
        [Range(0f, 1f)] public float choiceRoomVolumeMultiplier = 0.85f;
        [SerializeField] private float phaseElapsed;
        private Coroutine workRoutine;
        private PlayerControlGate.Lease workLease;
        private PlayerControlGate.Lease viewReturnLease;
        private PostOfficeChapterOneController.PhaseTicket currentTicket;
        private PostOfficeChapterOneController.PhaseTicket videoTicket;
        private Color sunColor, lampColor;
        private float sunIntensity, lampIntensity;
        private Quaternion sunRotation;
        private bool lightsCaptured;
        private GameObject eveningCoffeeCup;
        private bool eveningCupWasActive;
        private readonly List<KeyValuePair<GameObject, bool>> daytimeVolumes = new List<KeyValuePair<GameObject, bool>>();
        private bool ownsOfficeAmbience;
        private bool ownsChoiceDeskPreview;
        private bool ownsEveningFrame;
        private bool retainingStayMessage;
        private PostOfficeChapterVideoController chapterVideos;
        private bool storyboardActive;
        private int storyboardFrame = -1;
        private readonly List<KeyValuePair<GameObject, bool>> storyboardHidden = new List<KeyValuePair<GameObject, bool>>();
        public float PhaseElapsed => phaseElapsed;
        public bool ShowingStoryboard => storyboardActive;
        public int StoryboardFrame => storyboardFrame;
        public bool CanUseStayPhoneInput => isActiveAndEnabled && chapter != null && chapter.IsCurrent(currentTicket) &&
            currentTicket.Phase == PostOfficeChapterPhase.S02Stay && workLease != null && !controlGate.InputConsumed &&
            !controlGate.HasBlockingOwnerExcept(workLease, ControlChannels.Interact);

        private void Awake()
        {
            if (chapter == null || opening == null || modes == null || controlGate == null || presenter == null ||
                video02 == null || video02Captions == null || door == null || transitionCover == null ||
                timeCaption == null || videoCaption == null || envelopeText == null || envelopePanel == null ||
                messageText == null || messagePanel == null || boundaryTitle == null || eveningSun == null || eveningLamp == null)
            {
                Debug.LogError("S02 requires its chapter, desk, controls, V02 resources, door, lights and presentation references.", this);
                enabled = false;
                return;
            }
            // Choice hints initialize later in Awake and need this Canvas to be discoverable.
            EnableOfficePresentation();
            sunColor = eveningSun.color; sunIntensity = eveningSun.intensity; sunRotation = eveningSun.transform.rotation;
            lampColor = eveningLamp.color; lampIntensity = eveningLamp.intensity;
            var volumeRoot = eveningSun.transform.Find("volumeLight");
            if (volumeRoot != null)
                foreach (Transform volume in volumeRoot)
                    if (volume.GetComponent<Renderer>() != null)
                        daytimeVolumes.Add(new KeyValuePair<GameObject, bool>(volume.gameObject, volume.gameObject.activeSelf));
            lightsCaptured = true;
        }
        private void OnEnable()
        {
            if (chapter == null || presenter == null) return;
            chapter.PhaseEntered += Enter;
            chapter.ChapterCancelled += Cancel;
            chapterVideos = chapter.GetComponent<PostOfficeChapterVideoController>();
            if (chapterVideos != null) chapterVideos.OfficePresentationReleased += ReleaseStayMessage;
            presenter.Completed += VideoCompleted;
            presenter.Cancelled += VideoCancelled;
            LocalizationManager.LanguageChanged += LanguageChanged;
        }
        private void Start() { if (chapter != null && chapter.IsActive) Enter(chapter.CurrentTicket); }
        private void OnDisable()
        {
            ReleaseEveningFrame();
            if (chapter != null) { chapter.PhaseEntered -= Enter; chapter.ChapterCancelled -= Cancel; }
            if (chapterVideos != null) chapterVideos.OfficePresentationReleased -= ReleaseStayMessage;
            if (presenter != null)
            { presenter.Completed -= VideoCompleted; presenter.Cancelled -= VideoCancelled; }
            LocalizationManager.LanguageChanged -= LanguageChanged;
            ReleaseChoiceDeskPreview();
            StopOwnedWork();
            ReleaseOfficeAmbience();
            if (presenter != null && presenter.IsPlaying && currentTicket.Phase == PostOfficeChapterPhase.V02) presenter.Cancel();
            if (opening != null && opening.HasExternalDeskSession &&
                (currentTicket.Phase == PostOfficeChapterPhase.S02Evening || currentTicket.Phase == PostOfficeChapterPhase.S02Stay))
                opening.CancelDeskSession();
            HideText(); SetCover(false); RestoreLights(); RestoreEveningCoffeeCup();
            if (door != null) door.Restore();
        }
        private void Cancel(int generation)
        {
            ReleaseEveningFrame();
            ReleaseChoiceDeskPreview();
            ReleaseOfficeAmbience();
            StopOwnedWork(); HideText(); SetCover(false); RestoreLights(); RestoreEveningCoffeeCup(); door?.Restore();
        }
        private void ReleaseEveningFrame()
        {
            if (!ownsEveningFrame) return;
            ownsEveningFrame = false;
            opening?.SetAutomaticWorkFrame(false, true);
        }

        private void StopOwnedWork()
        {
            if (workRoutine != null) StopCoroutine(workRoutine);
            workRoutine = null;
            viewReturnLease?.Dispose(); viewReturnLease = null;
            workLease?.Dispose(); workLease = null;
        }
        private void Enter(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (!chapter.IsCurrent(ticket)) return;
            bool keepStayMessage = currentTicket.Phase == PostOfficeChapterPhase.S02Stay &&
                currentTicket.Generation == ticket.Generation && ticket.Phase == PostOfficeChapterPhase.V04Dinner &&
                chapterVideos != null && chapterVideos.isActiveAndEnabled;
            // V02 retains the frame until its existing opaque entry cover is up.
            if (ticket.Phase != PostOfficeChapterPhase.V02) ReleaseEveningFrame();
            if (ticket.Phase != PostOfficeChapterPhase.Choice && ticket.Phase != PostOfficeChapterPhase.S02Stay)
                ReleaseChoiceDeskPreview();
            bool skippingVideo = currentTicket.Phase == PostOfficeChapterPhase.V02 &&
                ticket.Phase != PostOfficeChapterPhase.V02 && presenter.IsPlaying;
            if (skippingVideo)
            {
                // A development phase completion must also retire its old sequence
                // lease. Normal V02 completion has already released the presenter.
                SetCover(true); presenter.Cancel();
                if (ticket.Phase == PostOfficeChapterPhase.Choice)
                { door.Open(); modes.Sit(chapter.doorViewPose, true); }
            }
            StopOwnedWork(); HideText(keepStayMessage); phaseElapsed = 0f; currentTicket = ticket;
            if (ticket.Phase == PostOfficeChapterPhase.S02Evening || ticket.Phase == PostOfficeChapterPhase.V02 ||
                ticket.Phase == PostOfficeChapterPhase.Choice || ticket.Phase == PostOfficeChapterPhase.S02Stay)
            {
                EnableOfficePresentation();
                SetDaytimeVolumes(false);
            }
            UpdateOfficeAmbience(ticket.Phase);
            switch (ticket.Phase)
            {
                case PostOfficeChapterPhase.S01Opening:
                    SetCover(false); RestoreLights(); RestoreEveningCoffeeCup(); door.Restore();
                    break;
                case PostOfficeChapterPhase.S02Evening:
                    // Change lighting and repopulate the desk only behind an opaque cover.
                    SetCover(true); boundaryTitle.text = "";
                    HideEveningCoffeeCup();
                    ApplyEveningLighting();
                    workRoutine = StartCoroutine(AutomaticWork(ticket, false));
                    break;
                case PostOfficeChapterPhase.V02:
                    StartVideo(ticket);
                    break;
                case PostOfficeChapterPhase.Choice:
                    PrepareChoiceDesk();
                    SetCover(false);
                    break;
                case PostOfficeChapterPhase.S02Stay:
                    SetCover(false);
                    workRoutine = StartCoroutine(AutomaticWork(ticket, true));
                    break;
                case PostOfficeChapterPhase.V03Follow:
                case PostOfficeChapterPhase.V04Dinner:
                    // The chapter video consumer owns V03/V04 and their continuous
                    // backdrop. S02 must not retain its old batch-boundary lease.
                    SetCover(false);
                    break;
            }
        }
        private void EnableOfficePresentation()
        {
            // The scene may hide the whole H3 canvas during S01. Activating its children
            // alone cannot reveal the evening clock, V02, or the following choice UI.
            var canvas = transitionCover.GetComponentInParent<Canvas>(true);
            if (canvas != null) canvas.gameObject.SetActive(true);
        }
        private void UpdateOfficeAmbience(PostOfficeChapterPhase phase)
        {
            bool inOffice = phase == PostOfficeChapterPhase.S02Evening || phase == PostOfficeChapterPhase.V02 ||
                phase == PostOfficeChapterPhase.Choice || phase == PostOfficeChapterPhase.S02Stay;
            if (!inOffice)
            {
                ReleaseOfficeAmbience();
                return;
            }
            var audio = opening != null ? opening.audioFeedback : null;
            if (audio == null) return;
            ownsOfficeAmbience = true;
            // S01 completes and hands off in one call. Keep the playing room source's
            // cursor through work and sitting/standing, pausing it only for V02.
            audio.SetRoomVolumeMultiplier(phase == PostOfficeChapterPhase.Choice || phase == PostOfficeChapterPhase.S02Stay
                ? choiceRoomVolumeMultiplier : 1f);
            audio.SetOfficeActive(true);
            audio.SetVideoPaused(phase == PostOfficeChapterPhase.V02);
            audio.SetFootstepsEnabled(false);
        }
        private void ReleaseOfficeAmbience()
        {
            if (!ownsOfficeAmbience) return;
            ownsOfficeAmbience = false;
            var audio = opening != null ? opening.audioFeedback : null;
            if (audio == null) return;
            audio.SetRoomVolumeMultiplier(1f);
            audio.SetOfficeActive(false);
            // If cancellation happens inside V02, clear only S02's own pause.
            // S01 V01 is untouched when this controller does not own the room.
            audio.SetVideoPaused(false);
        }
        private IEnumerator AutomaticWork(PostOfficeChapterOneController.PhaseTicket ticket, bool stay)
        {
            workLease = controlGate.Acquire(ControlChannels.Move | ControlChannels.Interact, SharedCursorPolicy.Preserve);
            bool done = false;
            float started = Time.time;
            var work = stay ? chapter.config.CreateStayWork() : chapter.config.CreateEveningWork();
            if (!opening.BeginAutomaticDesk(work, () => { if (chapter.IsCurrent(ticket)) done = true; }))
            {
                ReleaseChoiceDeskPreview();
                if (!stay) opening.SetAutomaticWorkFrame(false, true);
                Debug.LogError("S02 automatic desk could not start. Check the completed S01 endpoint and stamp/basket bindings.", this);
                workLease?.Dispose(); workLease = null;
                SetCover(false);
                yield break;
            }
            ownsChoiceDeskPreview = false;
            if (!stay)
            {
                timeCaption.text = "5:47 PM"; timeCaption.gameObject.SetActive(true);
                ownsEveningFrame = true;
                opening.SetAutomaticWorkFrame(true, true);
            }
            while (chapter.IsCurrent(ticket))
            {
                phaseElapsed = Time.time - started;
                if (!stay && transitionCover.gameObject.activeSelf)
                {
                    var color = transitionCover.color;
                    float reveal = (phaseElapsed - Mathf.Max(0f, eveningBlackHoldSeconds)) /
                        Mathf.Max(0.1f, eveningRevealSeconds);
                    color.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(reveal));
                    transitionCover.color = color;
                    if (color.a <= 0f) SetCover(false);
                }
                if (stay) RefreshMessage();
                if (done && phaseElapsed >= work.seconds) break;
                yield return null;
            }
            if (!stay && chapter.IsCurrent(ticket)) yield return ReturnToVideoView(ticket);
            if (chapter.IsCurrent(ticket)) chapter.TryCompletePhase(ticket);
        }
        private IEnumerator ReturnToVideoView(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            // Keep this lease until Enter hands control directly to the video presenter.
            viewReturnLease = controlGate.Acquire(ControlChannels.Look, SharedCursorPolicy.Preserve);
            controlGate.ConsumeInput();
            var cameraTransform = modes.viewCamera.transform;
            var fromPosition = cameraTransform.position;
            var fromRotation = cameraTransform.rotation;
            var toPosition = chapter.seatPose.position;
            var toRotation = chapter.seatPose.rotation;
            float duration = Mathf.Max(0.1f, eveningCameraReturnSeconds);
            float elapsed = 0f;
            while (chapter.IsCurrent(ticket) && elapsed < duration)
            {
                if (Time.timeScale > 0f && !controlGate.HasBlockingOwnerExcept(viewReturnLease, ControlChannels.Look))
                {
                    float blend = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                    // Rebase seated look as well, so later input cannot restore the old turn.
                    opening.SetDeskViewPose(Vector3.Lerp(fromPosition, toPosition, blend),
                        Quaternion.Slerp(fromRotation, toRotation, blend));
                    elapsed += Time.deltaTime;
                }
                yield return null;
            }
            if (!chapter.IsCurrent(ticket)) yield break;
            opening.SetDeskViewPose(toPosition, toRotation);
            // Let the centered composition settle before V02, retaining the same input lease.
            duration = Mathf.Max(0f, eveningCameraSettleSeconds);
            elapsed = 0f;
            while (chapter.IsCurrent(ticket) && elapsed < duration)
            {
                if (Time.timeScale > 0f && !controlGate.HasBlockingOwnerExcept(viewReturnLease, ControlChannels.Look))
                    elapsed += Time.deltaTime;
                yield return null;
            }
        }
        private void StartVideo(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            SetCover(true); boundaryTitle.text = "";
            ReleaseEveningFrame();
            opening.CancelDeskSession();
            videoTicket = ticket;
            presenter.entryCameraPose = chapter.seatPose;
            presenter.exitCameraPose = chapter.doorViewPose;
            presenter.Play(video02, () =>
            {
                if (!chapter.IsCurrent(ticket)) return;
                door.Open();
                modes.Sit(chapter.doorViewPose, false);
                PrepareChoiceDesk();
            });
            StartStoryboard();
            RefreshVideo();
            SetCover(false);
        }
        private void PrepareChoiceDesk()
        {
            if (chapter == null || opening == null || !chapter.IsCurrent(currentTicket) ||
                (currentTicket.Phase != PostOfficeChapterPhase.V02 && currentTicket.Phase != PostOfficeChapterPhase.Choice)) return;
            ownsChoiceDeskPreview = opening.PrepareAutomaticDesk(chapter.config.CreateStayWork());
            if (!ownsChoiceDeskPreview)
                Debug.LogError("S02 could not prepare the waiting desk batch before revealing the office.", this);
        }
        private void ReleaseChoiceDeskPreview()
        {
            if (!ownsChoiceDeskPreview) return;
            ownsChoiceDeskPreview = false;
            if (opening != null && opening.HasPreparedAutomaticDesk) opening.CancelDeskSession();
        }
        private void VideoCompleted(string id)
        {
            if (id == video02.sequenceId && chapter.IsCurrent(videoTicket)) chapter.TryCompletePhase(videoTicket);
        }
        private void VideoCancelled(string id)
        {
            if (video02 == null || id != video02.sequenceId || currentTicket.Phase != PostOfficeChapterPhase.V02) return;
            StopStoryboard();
            if (videoCaption != null) videoCaption.text = "";
            if (envelopePanel != null) envelopePanel.SetActive(false);
        }

        private void StartStoryboard()
        {
            StopStoryboard();
            if (video02Storyboard == null || storyboardImage == null || storyboardEnvelopeLabel == null) return;
            if (!video02Storyboard.IsValidFor(video02.sequenceId, video02.duration, out string reason))
            {
                Debug.LogWarning("V02 storyboard unavailable; using its original placeholder. " + reason, this);
                return;
            }
            storyboardActive = true;
            HideForStoryboard(presenter.title);
            HideForStoryboard(presenter.subtitle);
            HideForStoryboard(presenter.progress);
            HideForStoryboard(presenter.stillImage);
            storyboardImage.transform.parent.gameObject.SetActive(true);
            storyboardImage.gameObject.SetActive(true);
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
            if (storyboardImage != null)
            {
                storyboardImage.texture = null;
                storyboardImage.transform.parent.gameObject.SetActive(false);
            }
            if (storyboardEnvelopeLabel != null) { storyboardEnvelopeLabel.text = ""; storyboardEnvelopeLabel.gameObject.SetActive(false); }
            foreach (var hidden in storyboardHidden)
                if (hidden.Key != null) hidden.Key.SetActive(hidden.Value);
            storyboardHidden.Clear();
        }
        private void LateUpdate()
        {
            if (chapter == null || !chapter.IsCurrent(currentTicket)) return;
            if (currentTicket.Phase == PostOfficeChapterPhase.V02 && presenter.IsPlaying)
            { phaseElapsed = presenter.Elapsed; RefreshVideo(); }
        }
        private void LanguageChanged(string language)
        {
            if (chapter == null || !chapter.IsCurrent(currentTicket)) return;
            if (currentTicket.Phase == PostOfficeChapterPhase.V02) RefreshVideo();
            else if (currentTicket.Phase == PostOfficeChapterPhase.S02Stay) RefreshMessage();
        }
        private void RefreshVideo()
        {
            float seconds = presenter.Elapsed;
            string caption = PostOfficeCaptionTimeline.KeyAt(video02Captions.captions, seconds);
            string prop = PostOfficeCaptionTimeline.KeyAt(video02Captions.props, seconds);
            videoCaption.text = string.IsNullOrEmpty(caption) ? "" : LocalizationManager.Get(caption);
            if (storyboardActive)
            {
                int index = video02Storyboard.FrameIndexAt(seconds);
                if (index != storyboardFrame)
                {
                    storyboardFrame = index;
                    var frame = video02Storyboard.frames[index];
                    storyboardImage.texture = frame.image;
                    var fitter = storyboardImage.GetComponent<UnityEngine.UI.AspectRatioFitter>();
                    if (fitter != null) fitter.aspectRatio = frame.aspectRatio;
                }
                storyboardEnvelopeLabel.text = string.IsNullOrEmpty(prop) ? "" : LocalizationManager.Get(prop);
                storyboardEnvelopeLabel.gameObject.SetActive(!string.IsNullOrEmpty(prop));
                envelopePanel.SetActive(false);
                envelopeText.text = "";
                return;
            }
            envelopePanel.SetActive(!string.IsNullOrEmpty(prop));
            envelopeText.text = string.IsNullOrEmpty(prop) ? "" : LocalizationManager.Get(prop);
        }
        private void RefreshMessage()
        {
            if (phoneMessage != null)
            {
                phoneMessage.AdvanceStay(phaseElapsed);
                return;
            }
            var window = chapter.config.stayMessageWindow;
            bool visible = phaseElapsed >= window.x && phaseElapsed < window.y;
            messagePanel.SetActive(visible);
            messageText.text = visible ? LocalizationManager.Get("OST_S02_MSG") : "";
        }
        /// <summary>Called behind the V04 cover; restores this office's original daytime preset.</summary>
        public void PrepareWeekEnvironment()
        {
            RestoreLights();
            RestoreEveningCoffeeCup();
            door.Restore();
        }
        /// <summary>Reuse the authored 5:47 light preset without starting S02 or its work.</summary>
        public void ApplyEveningLighting()
        {
            eveningSun.color = eveningSunColor; eveningSun.intensity = eveningSunIntensity;
            eveningSun.transform.rotation = Quaternion.Euler(eveningSunEuler);
            eveningLamp.color = eveningLampColor; eveningLamp.intensity = eveningLampIntensity;
            SetDaytimeVolumes(false);
        }

        public void RestoreDaytimeLighting() => RestoreLights();

        private void HideEveningCoffeeCup()
        {
            if (eveningCoffeeCup != null || opening.coffeeCup == null) return;
            eveningCoffeeCup = opening.coffeeCup;
            eveningCupWasActive = eveningCoffeeCup.activeSelf;
            eveningCoffeeCup.SetActive(false);
        }
        private void RestoreEveningCoffeeCup()
        {
            if (eveningCoffeeCup == null) return;
            eveningCoffeeCup.SetActive(eveningCupWasActive);
            eveningCoffeeCup = null;
        }
        private void ReleaseStayMessage(PostOfficeChapterOneController.PhaseTicket ticket)
        {
            if (retainingStayMessage && currentTicket.Equals(ticket)) HideText();
        }
        private void HideText(bool keepStayMessage = false)
        {
            retainingStayMessage = keepStayMessage;
            StopStoryboard();
            if (timeCaption != null) { timeCaption.text = ""; timeCaption.gameObject.SetActive(false); }
            if (videoCaption != null) videoCaption.text = "";
            if (envelopeText != null) envelopeText.text = "";
            if (envelopePanel != null) envelopePanel.SetActive(false);
            if (!keepStayMessage)
            {
                if (messageText != null) messageText.text = "";
                if (messagePanel != null) messagePanel.SetActive(false);
            }
            if (boundaryTitle != null) boundaryTitle.text = "";
        }
        private void SetCover(bool visible)
        {
            if (transitionCover == null) return;
            transitionCover.color = new Color(.02f, .03f, .05f, 1f);
            transitionCover.gameObject.SetActive(visible);
        }
        private void RestoreLights()
        {
            if (!lightsCaptured) return;
            if (eveningSun != null) { eveningSun.color = sunColor; eveningSun.intensity = sunIntensity; eveningSun.transform.rotation = sunRotation; }
            if (eveningLamp != null) { eveningLamp.color = lampColor; eveningLamp.intensity = lampIntensity; }
            SetDaytimeVolumes(true);
        }
        private void SetDaytimeVolumes(bool daytime)
        {
            foreach (var volume in daytimeVolumes)
                if (volume.Key != null) volume.Key.SetActive(daytime && volume.Value);
        }
    }
}
