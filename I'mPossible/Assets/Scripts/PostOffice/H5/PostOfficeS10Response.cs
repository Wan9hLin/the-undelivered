using ImPossible.Localization;
using ImPossible.Shared.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImPossible.PostOffice.H5
{
    /// <summary>Owns the automatically timed Later conversation and its camera.</summary>
    [DefaultExecutionOrder(-150)]
    [DisallowMultipleComponent]
    public sealed class PostOfficeS10Response : MonoBehaviour
    {
        private enum Beat { Idle, Question, Reply, Complete }

        public PostOfficeS10Controller owner;
        public TMP_Text subtitleTemplate;
        public Transform basketDialogueCamera;
        [Min(.1f)] public float alignmentSeconds = .8f;
        [Min(0f)] public float basketLookAtQuestionSeconds = 1.6f;
        [Min(.1f)] public float basketLookSeconds = .65f;
        [Min(0f)] public float lookBackAtReplySeconds = 1.3f;
        [Min(.1f)] public float lookBackSeconds = 1.4f;

        private const string Channel = "S10 Later dialogue", CaptionOwner = "S10 Later";
        private const string CoworkerName = "DLG_S10_LATER_COWORKER";
        private const string Question = "DLG_S10_LATER_QUESTION";
        private const string ReplyYes = "DLG_S10_LATER_REPLY_YES";
        private const string ReplyTime = "DLG_S10_LATER_REPLY_TIME";
        private const string ReplyFewDays = "DLG_S10_LATER_REPLY_FEW_DAYS";
        private const float QuestionRecordingLength = 2.9168f, ReplyRecordingLength = 12.24f;
        // The reply file includes the exact question recording offset by .25 s. Seek to
        // just before the first reply at ~3.4 s, then keep the natural pauses in that file.
        private const float ReplyRecordingStart = 3.3f;
        private const float ReplyYesEnd = 4.42f, ReplyTimeStart = 6.74f, ReplyTimeEnd = 8.98f, ReplyFewDaysStart = 9.72f;

        private Beat beat;
        private float elapsed, recordingTime;
        private bool observedPlaying;
        private Pose startPose, coworkerPose, basketPose, replyStartPose;
        private PostOfficeS10Controller.PhaseTicket ticket;
        private GameObject captionCanvas;
        private SubtitlePresenter subtitles;
        public TMP_Text Caption { get; private set; }
        public string CurrentTextKey { get; private set; }
        public float PhaseElapsed => elapsed;
        public float RecordingTime => recordingTime;

        public bool CanComplete(PostOfficeS10Controller.PhaseTicket current) =>
            owner != null && beat == Beat.Complete && owner.IsCurrent(ticket) && owner.IsCurrent(current);

        private void OnEnable()
        {
            if (owner == null) return;
            owner.PhaseEntered += OnPhase;
            owner.Cancelled += OnEnded;
            owner.Completed += OnEnded;
            LocalizationManager.LanguageChanged += LanguageChanged;
        }

        private void OnPhase(PostOfficeS10Controller.PhaseTicket next)
        {
            if (next.Phase != PostOfficeS10Phase.CoworkerIntro || !owner.IsCurrent(next)) return;
            var coworkerCamera = owner.scenePresentation.alignedCamera;
            var sourceCanvas = subtitleTemplate != null ? subtitleTemplate.GetComponentInParent<Canvas>(true) : null;
            var scaler = sourceCanvas != null ? sourceCanvas.GetComponent<CanvasScaler>() : null;
            if (owner.EndingVariant != PostOfficeS10EndingVariant.Later ||
                coworkerCamera == null || basketDialogueCamera == null || scaler == null)
            {
                Debug.LogError("Configure the two S10 Later camera anchors and the V01 caption template.", this);
                owner.Cancel();
                return;
            }

            ticket = next;
            var view = owner.opening.deskCamera.transform;
            startPose = new Pose(view.position, view.rotation);
            coworkerPose = new Pose(coworkerCamera.position, coworkerCamera.rotation);
            basketPose = new Pose(basketDialogueCamera.position, basketDialogueCamera.rotation);
            BuildCaption(sourceCanvas, scaler);
            var coworker = owner.coworkerPresentation;
            if (!coworker.BeginDialogue(ticket))
            {
                Debug.LogError("S10 Later cannot speak until the coworker and both letters have arrived.", this);
                owner.Cancel();
                return;
            }
            coworker.PlayDialogueVoice(coworker.firstVoice);
            ShowCaption(Question);
            SetBeat(Beat.Question);
        }

        private void BuildCaption(Canvas sourceCanvas, CanvasScaler original)
        {
            captionCanvas = new GameObject("S10 Later Captions", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            captionCanvas.transform.SetParent(transform, false);
            var canvas = captionCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sourceCanvas.sortingOrder;
            var scaler = captionCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = original.uiScaleMode;
            scaler.referenceResolution = original.referenceResolution;
            scaler.screenMatchMode = original.screenMatchMode;
            scaler.matchWidthOrHeight = original.matchWidthOrHeight;
            Caption = Instantiate(subtitleTemplate, captionCanvas.transform, false);
            Caption.name = "S10 Later Line";
            Caption.text = string.Empty;
            Caption.raycastTarget = false;
            Caption.gameObject.SetActive(true);
            subtitles = captionCanvas.AddComponent<SubtitlePresenter>();
            subtitles.Bind(Channel, Caption);
        }

        private void SetBeat(Beat next, float start = 0f)
        {
            beat = next;
            elapsed = 0f;
            observedPlaying = false;
            recordingTime = start;
        }

        private void Update()
        {
            if (beat == Beat.Idle) return;
            if (!owner.IsCurrent(ticket)) { ResetPresentation(); return; }
            if (owner.IsPresentationPaused) return;

            elapsed += Time.deltaTime;
            var coworker = owner.coworkerPresentation;
            switch (beat)
            {
                case Beat.Question:
                    float questionEnd = coworker.firstVoice != null ? coworker.firstVoice.length : QuestionRecordingLength;
                    SampleRecordingTime(coworker.voiceSource, 0f, questionEnd);
                    var liftedPose = BlendCamera(startPose, coworkerPose, recordingTime, alignmentSeconds);
                    var questionPose = BlendCamera(liftedPose, basketPose,
                        recordingTime - basketLookAtQuestionSeconds, basketLookSeconds);
                    SetCamera(questionPose);
                    if (recordingTime < questionEnd) break;
                    replyStartPose = questionPose;
                    coworker.BeginReply();
                    coworker.PlayDialogueVoice(coworker.secondVoice, ReplyRecordingStart);
                    ShowCaption(ReplyYes);
                    SetBeat(Beat.Reply, ReplyRecordingStart);
                    break;
                case Beat.Reply:
                    float replyEnd = coworker.secondVoice != null ? coworker.secondVoice.length : ReplyRecordingLength;
                    SampleRecordingTime(coworker.voiceSource, ReplyRecordingStart, replyEnd);
                    SetCamera(BlendCamera(replyStartPose, coworkerPose,
                        recordingTime - ReplyRecordingStart - lookBackAtReplySeconds, lookBackSeconds));
                    ShowCaption(ReplyCaption(recordingTime));
                    if (recordingTime < replyEnd) break;
                    coworker.EndDialogue();
                    DestroyCaption();
                    SetBeat(Beat.Complete);
                    owner.TryCompletePhase(ticket);
                    break;
                case Beat.Complete:
                    // A stamp or letter already in motion can finish before the pullback takes over.
                    owner.TryCompletePhase(ticket);
                    break;
            }
        }

        private void SampleRecordingTime(AudioSource source, float start, float end)
        {
            if (source != null && source.clip != null && source.isPlaying)
            {
                observedPlaying = true;
                recordingTime = Mathf.Clamp(Mathf.Max(recordingTime,
                    source.timeSamples / (float)source.clip.frequency), start, end);
            }
            else if (observedPlaying)
                recordingTime = end;
            else
                recordingTime = Mathf.Min(start + elapsed, end);
        }

        private static Pose BlendCamera(Pose from, Pose to, float progress, float seconds)
        {
            float amount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / Mathf.Max(.1f, seconds)));
            return new Pose(Vector3.Lerp(from.position, to.position, amount),
                Quaternion.Slerp(from.rotation, to.rotation, amount));
        }

        private void SetCamera(Pose pose) => owner.opening.SetDeskViewPose(pose.position, pose.rotation);

        private static string ReplyCaption(float time)
        {
            if (time < ReplyYesEnd) return ReplyYes;
            if (time < ReplyTimeStart) return null;
            if (time < ReplyTimeEnd) return ReplyTime;
            return time >= ReplyFewDaysStart ? ReplyFewDays : null;
        }

        private void ShowCaption(string key)
        {
            if (CurrentTextKey == key) return;
            CurrentTextKey = key;
            LanguageChanged(null);
        }

        public void ClearCaption() => ShowCaption(null);

        private void LanguageChanged(string ignored)
        {
            if (subtitles == null) return;
            if (CurrentTextKey == null)
            {
                subtitles.ClearNow(Channel, CaptionOwner);
                return;
            }

            bool isQuestion = CurrentTextKey == Question;
            string speaker = isQuestion ? LocalizationManager.Get(CoworkerName) : "Bodhi";
            string color = isQuestion ? "#FFCC85" : "#9ED1FF";
            subtitles.Show(Channel, CaptionOwner,
                $"<color={color}>{speaker}</color>   {LocalizationManager.Get(CurrentTextKey)}");
        }

        private void DestroyCaption()
        {
            ClearCaption();
            if (captionCanvas != null) { captionCanvas.SetActive(false); Destroy(captionCanvas); }
            captionCanvas = null;
            subtitles = null;
            Caption = null;
        }

        private void OnEnded(int generation) => ResetPresentation();

        private void ResetPresentation()
        {
            SetBeat(Beat.Idle);
            DestroyCaption();
        }

        private void OnDisable()
        {
            if (owner != null)
            {
                owner.PhaseEntered -= OnPhase;
                owner.Cancelled -= OnEnded;
                owner.Completed -= OnEnded;
                if (beat != Beat.Idle && owner.IsCurrent(ticket)) owner.Cancel();
            }
            LocalizationManager.LanguageChanged -= LanguageChanged;
            ResetPresentation();
        }
    }
}
