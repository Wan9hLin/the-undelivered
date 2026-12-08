using System;
using TMPro;
using UnityEngine;

namespace ImPossible.PostOffice.H5
{
    /// <summary>Owns the S10 desktop clock and the Later coworker's approach, pose and voice.</summary>
    [DefaultExecutionOrder(-160)]
    [DisallowMultipleComponent]
    public sealed class PostOfficeS10Coworker : MonoBehaviour
    {
        public enum Beat { Dormant, Stand, Approach, FirstLine, Gap, SecondLine, Retreat, Waiting, ReadyToSpeak }
        public PostOfficeS10Controller owner;
        public PostOfficeS10Scene scene;
        public AnimationClip walk, conversation, listening;
        [Min(.1f)] public float walkMetresPerSecond = .95f, strideMetres = .9f;
        public AudioSource tickSource, voiceSource;
        public AudioClip tickClip, firstVoice, secondVoice;
        public Transform secondHand;
        public Vector3 secondHandAxis = Vector3.right;
        public bool negativeIsClockwise = true;
        [SerializeField] private Beat beat;
        [SerializeField] private float beatElapsed, tickElapsed;
        [SerializeField] private int tickStartCount, introductionCount;
        private bool active, ticking, audioPaused, resumeTick, resumeVoice, dialogueStarted, silentPoseStarted;
        private int generation;
        private float routeLength, standingElapsed, poseBlendElapsed;
        private float tickBaseVolume;
        private Vector3 homePosition;
        private Quaternion homeRotation, secondHandHome;
        private Transform neck, head;
        private Quaternion neutralNeck, neutralHead;
        private Transform[] bones;
        private Vector3[] positions, poseStartPositions;
        private Quaternion[] rotations, poseStartRotations;
        private const string WalkState = "S10 Walk", TalkState = "S10 Conversation", ListenState = "S10 Listening";
        private const string NeckPath = "Root/Hips/Spine_01/Spine_02/Spine_03/Neck";
        private const float PoseBlendSeconds = .22f;
        private const float ReplyNodSeconds = .7f;
        private const float QuestionGestureWeight = .62f, SilentGestureWeight = .32f;
        private const float QuietTickGain = .28f;

        public Beat CurrentBeat => beat;
        public float BeatElapsed => beatElapsed;
        public float TickElapsed => tickElapsed;
        public int TickStartCount => tickStartCount;
        public int IntroductionCount => introductionCount;
        public bool ApproachStarted => active;
        public bool HasArrived => active && beat != Beat.Approach && beat != Beat.Stand;
        public bool IntroCompleted => active && dialogueStarted && beat == Beat.Waiting;
        public bool HasTickRecording => tickClip != null;
        public TMP_Text Caption => owner != null ? owner.responsePresentation?.Caption : null;
        public string CurrentTextKey => owner != null ? owner.responsePresentation?.CurrentTextKey : null;
        public float WalkDistance { get; private set; }
        public bool IsEventAudioActive => active && isActiveAndEnabled && owner != null &&
            owner.IsActive && owner.Generation == generation;

        private void OnEnable()
        {
            if (owner == null) return;
            owner.PhaseEntered += OnPhaseEntered;
            owner.Cancelled += OnEnded;
            owner.Completed += OnEnded;
        }

        private void OnPhaseEntered(PostOfficeS10Controller.PhaseTicket ticket)
        {
            if (ticket.Phase != PostOfficeS10Phase.EntryFade || !owner.IsCurrent(ticket) || ticking) return;

            generation = ticket.Generation;
            ticking = true;
            tickElapsed = 0f;
            tickStartCount = 1;
            if (secondHand != null) secondHandHome = secondHand.localRotation;
            if (tickSource != null)
            {
                tickBaseVolume = tickSource.volume;
                tickSource.Stop();
                tickSource.clip = tickClip;
                tickSource.loop = true;
                SetTickPullbackProgress(0f);
            }
            if (tickSource != null && tickClip != null)
            {
                Preload(tickClip);
                tickSource.Play();
            }
            else Debug.LogWarning("S10 clock recording is not configured; story timing continues without ticking audio.", this);
        }

        public void SetTickPullbackProgress(float progress)
        {
            if (!ticking || tickSource == null) return;
            tickSource.volume = tickBaseVolume * Mathf.SmoothStep(QuietTickGain, 1f, progress);
        }

        /// <summary>Enter at the first route anchor without revealing the old seated position.</summary>
        public bool TryBeginApproach()
        {
            if (active) return IsEventAudioActive;
            if (!isActiveAndEnabled || owner == null || !owner.IsActive ||
                owner.EndingVariant != PostOfficeS10EndingVariant.Later ||
                owner.Phase != PostOfficeS10Phase.AutomaticFifthBasketTransfer ||
                owner.CompletedLetterCount != 2 || owner.FifthBasketArrivalCount != 1) return false;
            if (scene == null || !scene.IsPresenting || scene.coworker == null || scene.coworkerAnimation == null ||
                walk == null || conversation == null || listening == null ||
                scene.approachRoute == null || scene.approachRoute.Length < 2 ||
                scene.coworkerApproach == null || tickSource == null || voiceSource == null)
            { Debug.LogError("Configure the S10 coworker clips, route and dedicated audio sources.", this); return false; }

            routeLength = 0f;
            for (int i = 0; i < scene.approachRoute.Length; i++)
            {
                if (scene.approachRoute[i] == null)
                { Debug.LogError("S10 coworker route contains a missing anchor.", this); return false; }
                if (i != 0) routeLength += Vector3.Distance(scene.approachRoute[i - 1].position, scene.approachRoute[i].position);
            }
            if (routeLength <= .01f)
            { Debug.LogError("S10 coworker needs a route with travel distance.", this); return false; }

            generation = owner.Generation;
            active = true;
            dialogueStarted = silentPoseStarted = false;
            introductionCount = 0;
            WalkDistance = standingElapsed = 0f;
            poseBlendElapsed = PoseBlendSeconds;
            Preload(firstVoice);
            Preload(secondVoice);
            var root = scene.coworker.transform;
            homePosition = root.position;
            homeRotation = root.rotation;
            var all = scene.coworker.GetComponentsInChildren<Transform>(true);
            bones = Array.FindAll(all, bone => bone != root);
            positions = Array.ConvertAll(bones, bone => bone.localPosition);
            rotations = Array.ConvertAll(bones, bone => bone.localRotation);
            poseStartPositions = new Vector3[bones.Length];
            poseStartRotations = new Quaternion[bones.Length];
            scene.SetCoworkerWorking(false);
            var animation = scene.coworkerAnimation;
            animation.AddClip(walk, WalkState);
            animation.AddClip(conversation, TalkState);
            animation.AddClip(listening, ListenState);
            RoutePose(0f, out var position, out var forward);
            root.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
            scene.coworker.SetActive(true);
            neck = root.Find(NeckPath);
            head = neck != null ? neck.Find("Head") : null;
            // Read the source clip's rest pose, then sample the walk before the first visible frame.
            Sample(ListenState, 0f);
            if (neck != null) neutralNeck = neck.localRotation;
            if (head != null) neutralHead = head.localRotation;
            Sample(WalkState, 0f);
            SetBeat(Beat.Approach);
            return true;
        }

        private static void Preload(AudioClip clip)
        {
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        public bool BeginDialogue(PostOfficeS10Controller.PhaseTicket ticket)
        {
            if (!HasArrived || dialogueStarted || !owner.IsCurrent(ticket) ||
                ticket.Phase != PostOfficeS10Phase.CoworkerIntro ||
                owner.CompletedLetterCount != 4 || !owner.FifthBasketTransferCompleted) return false;

            dialogueStarted = true;
            introductionCount++;
            SetBeat(Beat.FirstLine);
            return true;
        }

        public void BeginReply()
        {
            if (dialogueStarted) SetBeat(Beat.SecondLine);
        }

        public void EndDialogue()
        {
            HideLine();
            if (dialogueStarted && beat != Beat.Waiting) SetBeat(Beat.Waiting);
        }

        public void PlayDialogueVoice(AudioClip clip, float recordingStart = 0f)
        {
            StopVoice();
            if (voiceSource == null || clip == null) return;
            voiceSource.clip = clip;
            voiceSource.timeSamples = Mathf.Clamp(Mathf.RoundToInt(recordingStart * clip.frequency), 0, clip.samples - 1);
            voiceSource.Play();
        }

        private void StopVoice()
        {
            resumeVoice = false;
            if (voiceSource == null) return;
            voiceSource.Stop();
            voiceSource.clip = null;
        }

        public void HideLine()
        {
            StopVoice();
            if (owner != null && owner.responsePresentation != null) owner.responsePresentation.ClearCaption();
        }

        private void SetBeat(Beat next)
        {
            if (next == Beat.Stand || (beat == Beat.Approach && next == Beat.ReadyToSpeak) ||
                next == Beat.FirstLine || next == Beat.SecondLine || next == Beat.Waiting)
                CapturePoseForBlend();
            beat = next;
            beatElapsed = 0f;
        }

        private void Update()
        {
            if (!active && !ticking) return;
            if (!owner.IsActive || owner.Generation != generation) { ResetPresentation(); return; }
            bool paused = owner.IsPresentationPaused;
            SetAudioPaused(paused);
            if (paused) return;

            float delta = Time.deltaTime;
            if (ticking)
            {
                tickElapsed += delta;
                if (secondHand != null) secondHand.localRotation = secondHandHome * Quaternion.AngleAxis(
                    Mathf.Floor(tickElapsed) * 6f * (negativeIsClockwise ? -1f : 1f), secondHandAxis.normalized);
            }
            if (!active) return;
            beatElapsed += delta;
            poseBlendElapsed += delta;
            if (beat != Beat.Approach) standingElapsed += delta;
            var root = scene.coworker.transform;
            var speakingRotation = scene.coworkerApproach.rotation;
            switch (beat)
            {
                case Beat.Approach:
                    WalkDistance = Mathf.Min(routeLength, beatElapsed * Mathf.Max(.1f, walkMetresPerSecond));
                    RoutePose(WalkDistance, out var position, out var forward);
                    float distanceRemaining = routeLength - WalkDistance;
                    float turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - distanceRemaining / .6f));
                    var facing = Quaternion.Slerp(Quaternion.LookRotation(forward, Vector3.up), speakingRotation, turn);
                    root.SetPositionAndRotation(position,
                        Quaternion.RotateTowards(root.rotation, facing, 240f * delta));
                    Sample(WalkState, WalkDistance / Mathf.Max(.1f, strideMetres) * walk.length);
                    if (distanceRemaining > 0f) break;
                    if (Quaternion.Angle(root.rotation, speakingRotation) <= .5f)
                    { root.rotation = speakingRotation; SetBeat(Beat.ReadyToSpeak); }
                    else SetBeat(Beat.Stand);
                    break;
                case Beat.Stand:
                    root.rotation = Quaternion.RotateTowards(root.rotation, speakingRotation, 240f * delta);
                    Sample(ListenState, standingElapsed, suppressNod: true);
                    if (Quaternion.Angle(root.rotation, speakingRotation) <= .5f)
                    { root.rotation = speakingRotation; SetBeat(Beat.ReadyToSpeak); }
                    break;
                case Beat.ReadyToSpeak:
                case Beat.SecondLine:
                    Sample(ListenState, standingElapsed, suppressNod: true);
                    break;
                case Beat.FirstLine:
                    Sample(ListenState, standingElapsed, QuestionGestureWeight, beatElapsed);
                    break;
                case Beat.Waiting:
                    if (owner.Phase == PostOfficeS10Phase.CoworkerIntro)
                        Sample(ListenState, standingElapsed, suppressNod: true);
                    break;
            }
        }

        private void RoutePose(float distance, out Vector3 position, out Vector3 direction)
        {
            var points = scene.approachRoute;
            for (int i = 1; i < points.Length; i++)
            {
                var segment = points[i].position - points[i - 1].position;
                float length = segment.magnitude;
                if (distance > length && i < points.Length - 1) { distance -= length; continue; }
                position = Vector3.Lerp(points[i - 1].position, points[i].position, length > .0001f ? distance / length : 0f);
                segment.y = 0f;
                direction = segment.sqrMagnitude > .0001f ? segment.normalized : scene.coworkerApproach.forward;
                return;
            }
            position = points[points.Length - 1].position;
            direction = scene.coworkerApproach.forward;
        }

        private void CapturePoseForBlend()
        {
            poseBlendElapsed = 0f;
            for (int i = 0; i < bones.Length; i++)
            {
                poseStartPositions[i] = bones[i].localPosition;
                poseStartRotations[i] = bones[i].localRotation;
            }
        }

        private static void SetSample(AnimationState state, float seconds, float weight)
        {
            state.speed = 0f;
            state.weight = weight;
            state.wrapMode = WrapMode.Loop;
            state.time = Mathf.Repeat(seconds, state.length);
            state.enabled = true;
        }

        private void Sample(string name, float seconds, float gestureWeight = 0f, float gestureSeconds = 0f,
            bool suppressNod = false)
        {
            var animation = scene.coworkerAnimation;
            foreach (AnimationState state in animation) state.enabled = false;
            var current = animation[name];
            var gesture = animation[TalkState];
            SetSample(current, seconds, 1f - gestureWeight);
            if (gestureWeight > 0f) SetSample(gesture, gestureSeconds, gestureWeight);
            animation.Sample();
            current.enabled = false;
            gesture.enabled = false;

            if (suppressNod)
            {
                RemoveNodTwist(neck, neutralNeck);
                RemoveNodTwist(head, neutralHead);
            }
            if (poseBlendElapsed < PoseBlendSeconds)
            {
                float amount = Mathf.SmoothStep(0f, 1f, poseBlendElapsed / PoseBlendSeconds);
                for (int i = 0; i < bones.Length; i++)
                {
                    var bone = bones[i];
                    bone.localPosition = Vector3.Lerp(poseStartPositions[i], bone.localPosition, amount);
                    bone.localRotation = Quaternion.Slerp(poseStartRotations[i], bone.localRotation, amount);
                }
            }
            if (suppressNod && beat == Beat.Waiting && beatElapsed < ReplyNodSeconds)
            {
                // Waiting spans the end of the reply and the pullback, so this cue has one clock.
                float lobe = Mathf.Sin(Mathf.PI * beatElapsed / ReplyNodSeconds);
                float amount = lobe * lobe;
                if (neck != null) neck.localRotation = Quaternion.AngleAxis(2.5f * amount, Vector3.forward) * neck.localRotation;
                if (head != null) head.localRotation = Quaternion.AngleAxis(5f * amount, Vector3.forward) * head.localRotation;
            }
        }

        private static void RemoveNodTwist(Transform bone, Quaternion rest)
        {
            if (bone == null) return;
            // On this rig the authored nod is twist about parent-local +Z. Keep the other axes.
            var delta = bone.localRotation * Quaternion.Inverse(rest);
            var twist = Quaternion.Normalize(new Quaternion(0f, 0f, delta.z, delta.w));
            bone.localRotation = delta * Quaternion.Inverse(twist) * rest;
        }

        /// <summary>The ending owns this silent pose loop; it never restarts dialogue or moves the root.</summary>
        public void SampleSilentConversation(float seconds)
        {
            if (!IsEventAudioActive || (owner.Phase != PostOfficeS10Phase.Pullback && owner.Phase != PostOfficeS10Phase.FadeOut)) return;
            if (!silentPoseStarted)
            {
                silentPoseStarted = true;
                // Blend the underlying pose if the nod is already in progress as the camera pulls back.
                RemoveNodTwist(neck, neutralNeck);
                RemoveNodTwist(head, neutralHead);
                CapturePoseForBlend();
            }
            Sample(ListenState, standingElapsed, SilentGestureWeight, seconds, suppressNod: true);
        }

        private void SetAudioPaused(bool paused)
        {
            if (paused == audioPaused) return;
            audioPaused = paused;
            if (paused)
            {
                // AudioListener may already be paused; only undo source pauses that this component applies.
                resumeTick = ticking && tickSource != null && tickSource.isPlaying;
                resumeVoice = voiceSource != null && voiceSource.isPlaying;
                if (resumeTick) tickSource.Pause();
                if (resumeVoice) voiceSource.Pause();
            }
            else
            {
                if (resumeTick && tickSource != null) tickSource.UnPause();
                if (resumeVoice && voiceSource != null) voiceSource.UnPause();
                resumeTick = resumeVoice = false;
            }
        }

        private void OnEnded(int endedGeneration) => ResetPresentation();

        public void ResetPresentation()
        {
            bool restorePose = active;
            bool restoreClock = ticking;
            active = ticking = audioPaused = resumeTick = resumeVoice = dialogueStarted = silentPoseStarted = false;
            WalkDistance = beatElapsed = standingElapsed = 0f;
            beat = Beat.Dormant;
            neck = head = null;
            HideLine();
            if (restoreClock)
            {
                if (tickSource != null)
                {
                    tickSource.Stop();
                    tickSource.volume = tickBaseVolume;
                }
                if (secondHand != null) secondHand.localRotation = secondHandHome;
            }
            if (!restorePose) return;

            if (scene != null && scene.coworker != null)
            {
                scene.coworker.SetActive(false);
                scene.coworkerAnimation.Stop();
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i] != null) { bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i]; }
                scene.coworker.transform.SetPositionAndRotation(homePosition, homeRotation);
            }
        }

        private void OnDisable()
        {
            if (owner != null)
            {
                owner.PhaseEntered -= OnPhaseEntered;
                owner.Cancelled -= OnEnded;
                owner.Completed -= OnEnded;
                if ((active || ticking) && owner.IsActive) owner.Cancel();
            }
            ResetPresentation();
        }
    }
}
