using System;
using System.Collections.Generic;
using ImPossible.Chapter3;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.Video;

namespace ImPossible.CompactDistrict
{
    /// <summary>The formal S07 exit. Readiness and the entry fade remain owned by Q1.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(500)]
    public sealed class StreetChapterThreeHandoffController : MonoBehaviour
    {
        public enum PlaybackState { Idle, Playing, Loading, Arrived, Cancelled, Failed, Preparing }

        [SerializeField] private Q1DeliveryController owner;
        [Tooltip("Optional override. Defaults to Assets/Resources/Video/V08.mp4.")]
        [SerializeField] private VideoClip videoClip;
        [Tooltip("Developer-only Enter shortcut. Disabled by default; never displays an on-screen hint.")]
        [SerializeField] private bool allowDevelopmentSkip = false;
        [SerializeField] private string chapterThreeScenePath = "Assets/Scenes/Ch3_Dev_withNPCs.unity";
        [FormerlySerializedAs("placeholderFont")]
        [SerializeField] private TMP_FontAsset presentationFont;
        [SerializeField] private PlaybackState state;
        [SerializeField, TextArea] private string diagnostic;
        private static StreetChapterThreeHandoffController instance;
        private readonly Dictionary<AudioSource, bool> sourceMutes = new Dictionary<AudioSource, bool>();
        private SharedGameSession session;
        private PlayerControlGate gate;
        private PlayerControlGate.Lease lease;
        private GameObject view;
        private VideoPlayer videoPlayer;
        private RenderTexture videoTexture;
        private AudioSource[] videoAudio;
        private TMP_FontAsset playbackFont;
        private float prepareElapsed, stalledElapsed;
        private double lastMediaTime;
        private bool videoEnded, transportPaused;
        private string videoError;
        private const float PrepareTimeoutSeconds = 10f, StallTimeoutSeconds = 15f;
        private int run, visibleFrame, armedFrame = -1;
        private bool enterArmed, subscribed;

        public PlaybackState State => state;
        public string Diagnostic => diagnostic;
        public bool IsBlocking => lease != null && (state == PlaybackState.Preparing ||
            state == PlaybackState.Playing || state == PlaybackState.Loading);
        public bool DevelopmentSkipEnabled
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return allowDevelopmentSkip;
#else
                return false;
#endif
            }
        }
        public static bool BlocksFor(Component target) => instance != null && target != null &&
            instance.gameObject.scene == target.gameObject.scene && instance.IsBlocking;
        public static void CancelFor(Component target)
        {
            if (instance != null && target != null && instance.gameObject.scene == target.gameObject.scene)
                instance.Cancel();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            instance = this;
            session = SharedGameSession.Ensure();
            session.RunResetting += Cancel;
            subscribed = true;
        }

        public bool Begin(Q1DeliveryController source, TMP_FontAsset font)
        {
            if (!Application.isPlaying || !isActiveAndEnabled || state == PlaybackState.Preparing || state == PlaybackState.Playing ||
                state == PlaybackState.Loading || Chapter3StreetEntry.HasPendingLoad) return false;
            owner = source;
            if (owner == null || !owner.isActiveAndEnabled || owner.gameObject.scene != gameObject.scene ||
                !CompactDistrictDemoController.IsStreetScene(this) || !DistrictDeliverySession.ReadyForS07)
                return Fail("S07 requires this scene's Q1 owner and two real completed deliveries.");
            gate = owner.ControlGate;
            playbackFont = presentationFont != null ? presentationFont : font;
            if (gate == null || playbackFont == null)
                return Fail("Assign a control gate and existing TMP font for the S07 presentation.");
            var clip = videoClip != null ? videoClip : Resources.Load<VideoClip>("Video/V08");
            if (clip == null || clip.width == 0 || clip.height == 0)
                return Fail("V08 VideoClip is unavailable or has invalid dimensions: Assets/Resources/Video/V08.mp4.");
            if (string.IsNullOrEmpty(chapterThreeScenePath) || !Application.CanStreamedLevelBeLoaded(chapterThreeScenePath))
                return Fail("Ch3 scene is not available in the runtime scene list: " + chapterThreeScenePath);

            session = SharedGameSession.Ensure();
            run = session.RunGeneration;
            prepareElapsed = stalledElapsed = 0f;
            lastMediaTime = -1d;
            videoEnded = transportPaused = false;
            videoError = null;
            visibleFrame = Time.frameCount;
            enterArmed = false;
            diagnostic = "";
            try
            {
                BuildView(clip);
                lease = gate.Acquire(ControlChannels.All, SharedCursorPolicy.Locked);
                gate.ConsumeInput();
                state = PlaybackState.Preparing;
                MuteSourceAudio();
                session.EnterSegment("S07", "V08");
                videoPlayer.Prepare();
                Debug.Log("S07/V08 preparing " + clip.name + "; session=" + run + ".", this);
                return true;
            }
            catch (Exception error) { return Fail(error.Message); }
        }

        private bool Current => session != null && SharedGameSession.Instance == session &&
            session.RunGeneration == run && owner != null && owner.isActiveAndEnabled &&
            owner.gameObject.scene == gameObject.scene && gameObject.scene.isLoaded;
        private bool CanAdvance => (state == PlaybackState.Preparing || state == PlaybackState.Playing) && Current && gate != null &&
            !CompactDistrictDemoController.BlocksMenuInputFor(this) && Time.timeScale > 0f &&
            !gate.InputConsumed && !gate.HasBlockingOwnerExcept(lease, ControlChannels.All) &&
            Time.frameCount > visibleFrame;

        private void Update()
        {
            if (state != PlaybackState.Preparing && state != PlaybackState.Playing) return;
            if (!Current) { Cancel(); return; }
            if (!string.IsNullOrEmpty(videoError)) { Fail(videoError); return; }
            if (videoPlayer == null) { Fail("The V08 video player was removed."); return; }
            if (!CanAdvance) { enterArmed = false; PauseVideo(); return; }
            var keyboard = Keyboard.current;
            bool held = keyboard != null && (keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed);
            if (!held && !enterArmed) { enterArmed = true; armedFrame = Time.frameCount; }
            if (DevelopmentSkipEnabled && keyboard != null &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) &&
                RequestDevelopmentSkip()) return;
            if (videoEnded) { TryCompletePlayback("video-ended"); return; }
            if (state == PlaybackState.Preparing)
            {
                if (videoPlayer.isPrepared)
                {
                    state = PlaybackState.Playing;
                    videoPlayer.Play();
                }
                else
                {
                    prepareElapsed += Time.unscaledDeltaTime;
                    if (prepareElapsed > PrepareTimeoutSeconds) Fail("V08 video preparation timed out.");
                }
                return;
            }
            if (transportPaused)
            {
                videoPlayer.Play();
                if (videoAudio != null) foreach (var audio in videoAudio) if (audio != null) audio.UnPause();
                transportPaused = false;
            }
            if (videoPlayer.time != lastMediaTime)
            { lastMediaTime = videoPlayer.time; stalledElapsed = 0f; }
            else
            {
                stalledElapsed += Time.unscaledDeltaTime;
                if (stalledElapsed > StallTimeoutSeconds) Fail("V08 decoding stopped making progress.");
            }
        }

        /// <summary>Development skip shares the same guarded completion as the actual video endpoint.</summary>
        public bool RequestDevelopmentSkip()
        {
            if (!DevelopmentSkipEnabled || !CanAdvance || !enterArmed || Time.frameCount <= armedFrame) return false;
            return TryCompletePlayback("development-enter");
        }

        private bool TryCompletePlayback(string reason)
        {
            if (!CanAdvance) return false;
            state = PlaybackState.Loading; // Claim completion before external code can re-enter.
            enterArmed = false;
            gate.ConsumeInput();
            if (!Chapter3StreetEntry.TryLoad(this, session, run, chapterThreeScenePath,
                playbackFont, out string issue))
                return Fail(issue);
            PauseVideo();
            if (videoAudio != null) foreach (var audio in videoAudio) if (audio != null) audio.Stop();
            Debug.Log("S07/V08 completed: " + reason + "; entering " + chapterThreeScenePath + "; session=" + run + ".", this);
            return true;
        }

        private void BuildView(VideoClip clip)
        {
            view = DistrictDeliveryUI.Canvas(transform, "S07 V08 Video (Runtime)", 30000);
            var background = view.AddComponent<UnityEngine.UI.Image>();
            background.color = Color.black;
            background.raycastTarget = false;
            videoTexture = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32)
            { name = "S07 V08 Frame", hideFlags = HideFlags.DontSave };
            if (!videoTexture.Create()) throw new InvalidOperationException("V08 render target could not be created.");
            var previousTarget = RenderTexture.active;
            try { RenderTexture.active = videoTexture; GL.Clear(true, true, Color.black); }
            finally { RenderTexture.active = previousTarget; }

            var screen = DistrictDeliveryUI.Rect(view.transform, "Video Frame", new Vector2(.5f, .5f),
                new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            screen.anchorMin = Vector2.zero; screen.anchorMax = Vector2.one;
            screen.offsetMin = screen.offsetMax = Vector2.zero;
            var image = screen.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            image.texture = videoTexture; image.raycastTarget = false;
            var aspect = screen.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            aspect.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = (float)clip.width / clip.height;

            var media = new GameObject("V08 Playback (Runtime)");
            media.transform.SetParent(view.transform, false);
            videoPlayer = media.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false; videoPlayer.isLooping = false;
            videoPlayer.source = VideoSource.VideoClip; videoPlayer.clip = clip;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture; videoPlayer.targetTexture = videoTexture;
            videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            videoPlayer.waitForFirstFrame = true; videoPlayer.skipOnDrop = true;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
            videoPlayer.controlledAudioTrackCount = clip.audioTrackCount;
            videoAudio = new AudioSource[clip.audioTrackCount];
            for (ushort track = 0; track < clip.audioTrackCount; track++)
            {
                var audio = media.AddComponent<AudioSource>();
                audio.playOnAwake = false; audio.spatialBlend = 0f;
                audio.outputAudioMixerGroup = owner.audioFeedback != null && owner.audioFeedback.router != null
                    ? owner.audioFeedback.router.Group(SharedAudioBus.VO) : null;
                SharedAudioManager.Prepare(audio, "video." + clip.name + "." + track);
                videoAudio[track] = audio;
                videoPlayer.EnableAudioTrack(track, true);
                videoPlayer.SetTargetAudioSource(track, audio);
            }
            videoPlayer.loopPointReached += VideoEnded;
            videoPlayer.errorReceived += VideoFailed;
        }

        private void VideoEnded(VideoPlayer player)
        {
            if (player == videoPlayer && Current && (state == PlaybackState.Playing || state == PlaybackState.Preparing))
                videoEnded = true; // Update owns completion, including a pause on the final frame.
        }

        private void VideoFailed(VideoPlayer player, string error)
        {
            if (player == videoPlayer && Current && (state == PlaybackState.Playing || state == PlaybackState.Preparing))
                videoError = "V08: " + error;
        }

        private void PauseVideo()
        {
            if (videoPlayer == null || !videoPlayer.isPlaying) return;
            videoPlayer.Pause();
            if (videoAudio != null) foreach (var audio in videoAudio) if (audio != null) audio.Pause();
            transportPaused = true;
        }

        private void LateUpdate() { if (IsBlocking) MuteSourceAudio(); }
        private void MuteSourceAudio()
        {
            SharedAudioManager.SuppressScene(this);
        }

        private bool Fail(string issue)
        {
            diagnostic = issue;
            state = PlaybackState.Failed;
            ReleasePresentation();
            Debug.LogError("S07/Ch3 handoff failed: " + issue + " Use the Street menu to leave or restart.", this);
            CompactDistrictDemoController.ShowEndingMenuFor(this);
            return false;
        }

        public void Cancel()
        {
            // Accepted Unity loads survive expected source unload; their durable entry owns recovery.
            if (state != PlaybackState.Loading) state = PlaybackState.Cancelled;
            enterArmed = false;
            ReleasePresentation();
        }

        private void ReleasePresentation()
        {
            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= VideoEnded;
                videoPlayer.errorReceived -= VideoFailed;
                videoPlayer.Stop(); videoPlayer.targetTexture = null;
                videoPlayer = null;
            }
            if (videoAudio != null) foreach (var audio in videoAudio) if (audio != null) audio.Stop();
            videoAudio = null;
            if (view != null) { view.SetActive(false); Destroy(view); view = null; }
            if (videoTexture != null) { videoTexture.Release(); Destroy(videoTexture); videoTexture = null; }
            videoEnded = transportPaused = false;
            videoError = null;
            SharedAudioManager.ReleaseSuppression(this);
            lease?.Dispose(); lease = null;
            gate?.ConsumeInput();
        }

        private void OnDisable()
        {
            if (subscribed && session != null) session.RunResetting -= Cancel;
            subscribed = false;
            Cancel();
            if (instance == this) instance = null;
        }
    }
}
