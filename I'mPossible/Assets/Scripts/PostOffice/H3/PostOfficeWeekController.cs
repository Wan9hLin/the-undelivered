using ImPossible.Localization;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImPossible.PostOffice.H3
{
    /// <summary>S04's clock drives automatic mail, camera direction and the weekday events.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-70)]
    public sealed class PostOfficeWeekController : MonoBehaviour
    {
        public PostOfficeChapterOneController chapter;
        public PostOfficeChapterVideoController chapterVideos;
        public S1OpeningController opening;
        public PlayerControlGate controlGate;
        public SharedSequencePresenter presenter;
        public Camera viewCamera;
        public PostOfficeWeekTimeline timeline;
        public Image exitCover;
        public TMP_Text weekdayText, voicemailText, videoBoundaryText, phoneText;
        public Image phoneProgress;
        public GameObject phonePanel;
        public Transform phone, phoneAim, staffA, staffB, staffAim, fridayAim, windowAim, corridorAim;
        public GameObject windowRain;
        [Header("S04 coworker and day presentation")]
        public PostOfficeWeekCoworkers coworkers;
        public PostOfficeWeekDayTransition dayTransition;
        public PostOfficeS04PhoneMessage phoneMessage;
        public PostOfficeWeekEnvironment environment;
        public PostOfficeSaturdayTransition saturdayTransition;
        public PostOfficeWeekCameraDirector cameraDirector;

        [SerializeField] private float elapsed;
        [SerializeField] private bool closing;
        [SerializeField] private bool voicemailCompleted;
        [SerializeField] private bool[] eventStarted = new bool[6];
        private PostOfficeChapterOneController.PhaseTicket ticket;
        private bool entered;
        private float coverElapsed;
        private PlayerControlGate.Lease coverLease;
        private Vector3 phoneHome, staffAHome, staffBHome;
        private Quaternion phoneRotation, staffARotation, staffBRotation;
        private int preparedMailDay = -1;
        private SharedGameSession session;
        private bool ownsWeekDesk;
        private bool ownsWeekFrame;
        private bool ownsWeekAmbience;

        public float Elapsed => elapsed;
        public bool Closing => closing;
        public bool IsCurrentWeek => isActiveAndEnabled && entered && chapter != null &&
            ticket.Phase == PostOfficeChapterPhase.S04Week && chapter.IsCurrent(ticket);

        private void Awake()
        {
            if (chapter == null || chapterVideos == null || opening == null || controlGate == null || presenter == null ||
                viewCamera == null || timeline == null || exitCover == null || weekdayText == null || voicemailText == null ||
                videoBoundaryText == null || phoneText == null || phoneProgress == null || phonePanel == null ||
                phone == null || phoneAim == null || staffA == null || staffB == null || staffAim == null || fridayAim == null ||
                windowAim == null || corridorAim == null || windowRain == null ||
                timeline.days.Length != 5 || timeline.events.Length != 6)
            {
                Debug.LogError("S04 needs its chapter, desk, six timed events, four observation anchors and dedicated UI.", this);
                enabled = false;
                return;
            }
            phoneHome = phone.localPosition; phoneRotation = phone.localRotation;
            staffAHome = staffA.position; staffBHome = staffB.position;
            staffARotation = staffA.rotation; staffBRotation = staffB.rotation;
            session = SharedGameSession.Ensure();
            ResetVisuals();
        }

        private void OnEnable()
        {
            if (chapter == null) return;
            chapter.PhaseEntered += Enter;
            chapter.ChapterCancelled += Cancel;
            LocalizationManager.LanguageChanged += LanguageChanged;
        }

        private void Start()
        {
            if (chapter != null && chapter.IsActive) Enter(chapter.CurrentTicket);
        }

        private void OnDisable()
        {
            ReleaseWeekAmbience();
            saturdayTransition?.Clear();
            if (chapter != null) { chapter.PhaseEntered -= Enter; chapter.ChapterCancelled -= Cancel; }
            LocalizationManager.LanguageChanged -= LanguageChanged;
            ReleaseCover();
            ClearPresentation();
            ResetVisuals();
            entered = false; preparedMailDay = -1;
        }

        private void Cancel(int generation)
        {
            ReleaseWeekAmbience();
            saturdayTransition?.Clear();
            ReleaseCover();
            ClearPresentation();
            ResetVisuals();
            entered = false; closing = false; voicemailCompleted = false; preparedMailDay = -1;
        }

        private void Enter(PostOfficeChapterOneController.PhaseTicket next)
        {
            if (!chapter.IsCurrent(next) || entered && chapter.IsCurrent(ticket)) return;
            bool leavingWeek = entered && ticket.Phase == PostOfficeChapterPhase.S04Week;
            if (next.Phase != PostOfficeChapterPhase.S04Week) ReleaseWeekAmbience();
            ticket = next; entered = true;
            if (next.Phase == PostOfficeChapterPhase.S04Week)
            {
                saturdayTransition?.Clear();
                if (!chapterVideos.WeekPrepared || !opening.HasExternalDeskSession)
                {
                    Debug.LogError("S04 clock requires V04's prepared automatic desk.", this);
                    enabled = false;
                    return;
                }
                ReleaseCover();
                BeginWeekAmbience();
                elapsed = coverElapsed = 0f;
                ownsWeekDesk = true;
                preparedMailDay = 0; // Monday's deck is already prepared behind V04 / the Editor entry.
                closing = voicemailCompleted = false;
                eventStarted = new bool[timeline.events.Length];
                if (coworkers != null) coworkers.BeginWeek();
                else { staffA.gameObject.SetActive(true); staffB.gameObject.SetActive(true); }
                phone.gameObject.SetActive(true); windowRain.SetActive(false);
                environment?.BeginWeek();
                videoBoundaryText.text = "";
                dayTransition?.BeginWeek();
                cameraDirector?.BeginWeek();
                RefreshPresentation();
            }
            else if (next.Phase == PostOfficeChapterPhase.V05 && leavingWeek)
            {
                // The week owns the black bridge until the V05 consumer starts its own cover.
                ClearPresentation(); ResetVisuals();
                if (exitCover != null && exitCover.gameObject.activeSelf)
                {
                    videoBoundaryText.text = "V05 / VIDEO PLACEHOLDER";
                    videoBoundaryText.gameObject.SetActive(true);
                }
            }
            else
            {
                ReleaseCover(); ClearPresentation(); ResetVisuals();
            }
        }

        private void BeginWeekAmbience()
        {
            var audio = opening != null ? opening.audioFeedback : null;
            if (audio == null) return;
            ownsWeekAmbience = true;
            audio.SetRoomVolumeMultiplier(1f);
            audio.SetOfficeActive(true);
            audio.SetVideoPaused(false);
            audio.SetFootstepsEnabled(false);
        }

        private void ReleaseWeekAmbience()
        {
            if (!ownsWeekAmbience) return;
            ownsWeekAmbience = false;
            var audio = opening != null ? opening.audioFeedback : null;
            if (audio == null) return;
            audio.SetOfficeActive(false);
        }

        /// <summary>Called under the day cover, once per date, before returning the view.</summary>
        public bool ResetDeskForDay(int day)
        {
            if (!entered || closing || ticket.Phase != PostOfficeChapterPhase.S04Week ||
                !chapter.IsCurrent(ticket) || day < 0 || day >= timeline.days.Length) return false;
            environment?.ApplyDay(day);
            if (preparedMailDay != day)
            {
                if (!chapterVideos.ResetWeekDesk(ticket, day)) return false;
                preparedMailDay = day;
            }
            // Desk preparation resets the shared frame. Reapply under the day cover,
            // and remove it before Friday reveals its optional phone interaction.
            if (day < 4)
            {
                ownsWeekFrame = true;
                opening.SetAutomaticWorkFrame(true, true);
            }
            else ReleaseWeekFrame();
            return true;
        }

        private void ReleaseWeekFrame()
        {
            if (!ownsWeekFrame) return;
            ownsWeekFrame = false;
            opening?.SetAutomaticWorkFrame(false, true);
        }

        private void Update()
        {
            if (!entered || !chapter.IsCurrent(ticket)) return;
            if (ticket.Phase == PostOfficeChapterPhase.V05)
            {
                ReleaseV05BridgeWhenVideoVisible();
                return;
            }
            if (ticket.Phase != PostOfficeChapterPhase.S04Week) return;
            float delta = Mathf.Max(0f, Time.deltaTime);
            if (closing)
            {
                if (saturdayTransition != null && saturdayTransition.IsActive)
                {
                    if (saturdayTransition.Advance(delta)) chapter.TryCompletePhase(ticket);
                    return;
                }
                coverElapsed += delta;
                var color = exitCover.color;
                color.a = Mathf.Clamp01(coverElapsed / Mathf.Max(.01f, timeline.exitCoverSeconds));
                exitCover.color = color;
                if (color.a < 1f) return;
                // The desk's own cancellation returns a held/dragged/stamping visual.
                // It never increments the mail deck's completed count.
                opening.CancelDeskSession();
                controlGate.ConsumeInput();
                chapter.TryCompletePhase(ticket);
                return;
            }

            float previous = elapsed;
            elapsed = Mathf.Min(timeline.duration, elapsed + delta);
            dayTransition?.ApplyTime(elapsed);
            cameraDirector?.ApplyWorkPause(elapsed);
            if (delta > 0f && (dayTransition == null || !dayTransition.IsActive))
                chapterVideos.StartWeekWork(ticket);
            RefreshPresentation();
            UpdateWorldEvents(previous);
            if (elapsed < timeline.duration) return;
            if (!voicemailCompleted && previous < timeline.Event("VOICEMAIL").end)
            {
                voicemailCompleted = true;
                session.State.TrySetBool("FLAG_S04_HEARD_VOICEMAIL", true);
            }
            BeginClosing();
        }

        private void BeginClosing()
        {
            if (closing || !chapter.IsCurrent(ticket)) return;
            closing = true; coverElapsed = 0f;
            coverLease = controlGate.Acquire(ControlChannels.All, SharedCursorPolicy.Preserve);
            controlGate.ConsumeInput();
            exitCover.color = new Color(0f, 0f, 0f, 0f);
            exitCover.gameObject.SetActive(true);
            weekdayText.text = voicemailText.text = "";
            phonePanel.SetActive(false);
            if (saturdayTransition != null && saturdayTransition.Begin(ticket))
                exitCover.gameObject.SetActive(false);
        }

        /// <summary>Only called by the opaque Saturday cover, before the next visible office frame.</summary>
        public void PrepareSaturdayDesk()
        {
            opening.CancelDeskSession();
            ResetVisuals();
            opening.SetDeskViewPose(chapter.seatPose.position, opening.OpeningDeskRotation);
        }

        private void RefreshPresentation()
        {
            if (closing || ticket.Phase != PostOfficeChapterPhase.S04Week) return;
            // The weekday is shown only by the cross-day cover, never over the work view.
            weekdayText.text = "";
            // The optional phone owns notification and reading. Scripted gaze is not a player choice.
            voicemailText.text = phoneText.text = "";
            phonePanel.SetActive(false);
            phoneProgress.fillAmount = 0f;
        }

        private void LanguageChanged(string language)
        {
            if (entered && chapter.IsCurrent(ticket) && !closing) RefreshPresentation();
        }

        private void UpdateWorldEvents(float previous)
        {
            for (int i = 0; i < timeline.events.Length; i++)
                if (!eventStarted[i] && previous <= timeline.events[i].start && elapsed >= timeline.events[i].start)
                    eventStarted[i] = true;
            var tue = timeline.Event("TUE");
            var fri = timeline.Event("FRI");
            if (coworkers != null) coworkers.ApplyTime(elapsed);
            else if (elapsed >= fri.end)
            { staffA.gameObject.SetActive(false); staffB.gameObject.SetActive(false); }
            else if (elapsed >= fri.start)
            {
                // Both colleagues leave through the existing left aisle, without colliders.
                float p = Mathf.Clamp01((elapsed - fri.start) / (fri.end - fri.start));
                staffA.position = StaffExit(Station(staffAHome, -3.4f), p);
                staffB.position = StaffExit(Station(staffBHome, -3.2f), p);
                staffA.rotation = staffARotation * Quaternion.Euler(0f, -45f * p, 0f);
                staffB.rotation = staffBRotation * Quaternion.Euler(0f, -45f * p, 0f);
            }
            else if (tue.Contains(elapsed))
            {
                // Motion, not dialogue: no new story line or temporary voice clip.
                float beat = elapsed - tue.start;
                staffA.rotation = staffARotation * Quaternion.Euler(0f, 11f * Mathf.Sin(beat * 5f), 0f);
                staffB.rotation = staffBRotation * Quaternion.Euler(0f, -9f * Mathf.Sin(beat * 4f), 0f);
            }
            else if (elapsed >= tue.end)
            {
                float leavingConversation = Mathf.Clamp01((elapsed - tue.end) / 3f);
                staffA.position = Vector3.Lerp(staffAHome, Station(staffAHome, -3.4f), leavingConversation);
                staffB.position = Vector3.Lerp(staffBHome, Station(staffBHome, -3.2f), leavingConversation);
                staffA.rotation = staffARotation; staffB.rotation = staffBRotation;
            }
            fridayAim.position = (staffA.position + staffB.position) * .5f + Vector3.up * 1.4f;
            windowRain.SetActive(timeline.Event("WED").Contains(elapsed));
            if (phoneMessage != null) phoneMessage.AdvanceWeek(elapsed);
            else
            {
                var vibration = timeline.Event("VIBRATION");
                phone.localPosition = phoneHome + (vibration.Contains(elapsed) ?
                    new Vector3(.006f * Mathf.Sin(elapsed * 70f), 0f, .004f * Mathf.Sin(elapsed * 91f)) : Vector3.zero);
                phone.localRotation = phoneRotation;
            }
            // Thunder and Emilia's laugh remain silent timing cues until their audio is delivered.
        }

        private static Vector3 Station(Vector3 home, float shiftZ) => home + Vector3.forward * shiftZ;
        private static Vector3 StaffExit(Vector3 home, float progress)
        {
            var turn = new Vector3(-4.55f, home.y, -2.9f);
            var door = new Vector3(-5.02f, home.y, -4.55f);
            return progress < .75f ? Vector3.Lerp(home, turn, progress / .75f) :
                Vector3.Lerp(turn, door, (progress - .75f) / .25f);
        }

        private void ClearPresentation()
        {
            if (weekdayText != null) weekdayText.text = "";
            if (voicemailText != null) voicemailText.text = "";
            if (videoBoundaryText != null) { videoBoundaryText.text = ""; videoBoundaryText.gameObject.SetActive(false); }
            if (phoneText != null) phoneText.text = "";
            if (phoneProgress != null) phoneProgress.fillAmount = 0f;
            if (phonePanel != null) phonePanel.SetActive(false);
        }

        private void ResetVisuals()
        {
            ReleaseWeekFrame();
            cameraDirector?.Clear();
            if (ownsWeekDesk)
            {
                ownsWeekDesk = false;
                opening?.CancelDeskSession();
            }
            environment?.ResetPresentation();
            phoneMessage?.ResetPresentation();
            dayTransition?.Clear();
            coworkers?.ResetPresentation();
            if (staffA != null) { staffA.position = staffAHome; staffA.rotation = staffARotation; staffA.gameObject.SetActive(false); }
            if (staffB != null) { staffB.position = staffBHome; staffB.rotation = staffBRotation; staffB.gameObject.SetActive(false); }
            if (phone != null) { phone.localPosition = phoneHome; phone.localRotation = phoneRotation; phone.gameObject.SetActive(false); }
            if (windowRain != null) windowRain.SetActive(false);
        }

        private void ReleaseCover()
        {
            if (exitCover != null) exitCover.gameObject.SetActive(false);
            coverLease?.Dispose(); coverLease = null;
        }

        /// <summary>Called by V05's consumer in the same phase event, before the next rendered frame.</summary>
        public void ReleaseV05BridgeWhenVideoVisible()
        {
            if (!entered || ticket.Phase != PostOfficeChapterPhase.V05 || presenter == null ||
                !presenter.IsPlaying || presenter.panel == null || !presenter.panel.activeInHierarchy) return;
            var finale = chapter.GetComponent<PostOfficeFinaleController>();
            if (finale != null && finale.UsingFormalVideo && !finale.HasFormalVideoFrame) return;
            saturdayTransition?.CompleteVideoHandoff();
            videoBoundaryText.gameObject.SetActive(false);
            ReleaseCover();
        }
    }
}
