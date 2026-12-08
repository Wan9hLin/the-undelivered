using System;
using ImPossible.Shared;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ImPossible.PostOffice.S1
{
    /// <summary>Owns the formal S01 picture and soundtrack; the existing sequence owns controls and reveal.</summary>
    [DisallowMultipleComponent]
    public sealed class S1VideoPlayback : MonoBehaviour
    {
        public enum Framing { Fit, FullScreen, Letterbox }

        public sealed class Playback
        {
            public bool IsDone { get; internal set; }
            public bool Succeeded { get; internal set; }
            public bool WasCancelled { get; internal set; }
            public bool WasSkipped { get; internal set; }
            public string Failure { get; internal set; }
            public VideoPlayer Player { get; internal set; }
            public AudioSource[] AudioSources { get; internal set; }
            internal SharedSequencePresenter Presenter;
            internal SharedSequencePresenter.Run Sequence;
            internal RawImage Screen, PreviousStill;
            internal RenderTexture Texture;
            internal GameObject Root, ScreenRoot;
            internal GameObject[] Hidden;
            internal bool[] WasVisible;
            internal Action<string> Cancelled;
            internal VideoPlayer.EventHandler Ended;
            internal VideoPlayer.ErrorEventHandler Error;
            internal bool Started;
            internal float LastProgressAt;
            internal double LastMediaTime;
        }

        [Range(0f, 1f)] public float volume = 1f;
        private const float LetterboxInset = .08f;
        private const float PrepareTimeoutSeconds = 10f;
        private const float StallTimeoutSeconds = 15f;
        private Playback current;
        private SharedGameSession session;
        public Playback Current => current;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            session = SharedGameSession.Ensure();
            session.RunResetting += Cancel;
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= Cancel;
            Cancel();
        }

        public Playback Begin(VideoClip clip, SharedSequencePresenter presenter,
            SharedSequencePresenter.Run sequence, SharedAudioRouter router, Framing framing = Framing.Fit)
        {
            Cancel();
            var run = new Playback { Presenter = presenter, Sequence = sequence };
            current = run;
            try
            {
                if (!isActiveAndEnabled || clip == null || presenter == null || presenter.panel == null || sequence == null || sequence.IsDone)
                    throw new InvalidOperationException("Formal video needs a clip and a live S01 sequence.");

                run.PreviousStill = presenter.stillImage;
                run.Hidden = new[] { presenter.title == null ? null : presenter.title.gameObject,
                    presenter.subtitle == null ? null : presenter.subtitle.gameObject,
                    presenter.progress == null ? null : presenter.progress.gameObject };
                run.WasVisible = new bool[run.Hidden.Length];
                for (int i = 0; i < run.Hidden.Length; i++)
                    if (run.Hidden[i] != null)
                    { run.WasVisible[i] = run.Hidden[i].activeSelf; run.Hidden[i].SetActive(false); }

                run.Texture = new RenderTexture((int)clip.width, (int)clip.height, 0, RenderTextureFormat.ARGB32)
                { name = "S01 " + clip.name + " Frame", hideFlags = HideFlags.DontSave };
                if (!run.Texture.Create()) throw new InvalidOperationException("Video render target could not be created.");
                var previousTarget = RenderTexture.active;
                try { RenderTexture.active = run.Texture; GL.Clear(true, true, Color.black); }
                finally { RenderTexture.active = previousTarget; }

                CreateScreen(run, (float)clip.width / clip.height, framing);

                run.Root = new GameObject("S01 Video Playback");
                run.Root.transform.SetParent(transform, false);
                run.Player = run.Root.AddComponent<VideoPlayer>();
                run.Player.playOnAwake = false; run.Player.isLooping = false;
                run.Player.source = VideoSource.VideoClip; run.Player.clip = clip;
                run.Player.renderMode = VideoRenderMode.RenderTexture; run.Player.targetTexture = run.Texture;
                run.Player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
                run.Player.waitForFirstFrame = true; run.Player.skipOnDrop = true;
                run.Player.audioOutputMode = VideoAudioOutputMode.AudioSource;
                run.Player.controlledAudioTrackCount = clip.audioTrackCount;
                run.AudioSources = new AudioSource[clip.audioTrackCount];
                for (ushort track = 0; track < clip.audioTrackCount; track++)
                {
                    var source = run.Root.AddComponent<AudioSource>();
                    source.playOnAwake = false; source.spatialBlend = 0f; source.volume = volume;
                    source.outputAudioMixerGroup = router == null ? null : router.Group(SharedAudioBus.VO);
                    run.AudioSources[track] = source;
                    run.Player.EnableAudioTrack(track, true);
                    run.Player.SetTargetAudioSource(track, source);
                }

                run.Cancelled = id => { if (current == run) Cancel(); };
                run.Ended = player => { if (current == run && !run.IsDone) { run.Succeeded = true; run.IsDone = true; } };
                run.Error = (player, error) => { if (current == run && !run.IsDone) Fail(run, error); };
                presenter.Cancelled += run.Cancelled;
                run.Player.loopPointReached += run.Ended;
                run.Player.errorReceived += run.Error;
                run.LastProgressAt = Time.realtimeSinceStartup;
                run.Player.Prepare();
            }
            catch (Exception error) { Fail(run, error.Message); }
            return run;
        }

        private static void CreateScreen(Playback run, float sourceAspect, Framing framing)
        {
            var parent = run.Presenter.panel.transform;
            if (framing == Framing.Letterbox)
            {
                var border = new GameObject("S01 Video Letterbox", typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image));
                run.ScreenRoot = border;
                border.transform.SetParent(parent, false);
                var bounds = (RectTransform)border.transform;
                bounds.anchorMin = Vector2.zero;
                bounds.anchorMax = Vector2.one;
                bounds.offsetMin = bounds.offsetMax = Vector2.zero;
                var background = border.GetComponent<Image>();
                background.color = Color.black;
                background.raycastTarget = false;
                parent = border.transform;
            }

            if (framing != Framing.Fit)
            {
                // Clip the centered video to the opening so it can fill the width without stretching.
                var aperture = new GameObject("S01 Video Aperture", typeof(RectTransform), typeof(RectMask2D));
                run.ScreenRoot ??= aperture;
                var bounds = (RectTransform)aperture.transform;
                bounds.SetParent(parent, false);
                var inset = framing == Framing.Letterbox ? LetterboxInset : 0f;
                bounds.anchorMin = new Vector2(0f, inset);
                bounds.anchorMax = new Vector2(1f, 1f - inset);
                bounds.offsetMin = bounds.offsetMax = Vector2.zero;
                parent = bounds;
            }

            var screen = new GameObject("S01 Video Frame", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(RawImage));
            run.ScreenRoot ??= screen;
            screen.transform.SetParent(parent, false);
            var aspect = screen.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = sourceAspect;
            aspect.aspectMode = framing == Framing.Fit
                ? AspectRatioFitter.AspectMode.FitInParent
                : AspectRatioFitter.AspectMode.EnvelopeParent;

            run.Screen = screen.GetComponent<RawImage>();
            run.Screen.texture = run.Texture;
            run.Screen.raycastTarget = false;
            run.Presenter.stillImage = run.Screen;
        }

        private void Update()
        {
            var run = current;
            if (run == null || run.IsDone) return;
            if (run.Player == null) { Fail(run, "Video player was removed."); return; }
            if (Time.timeScale <= 0f)
            {
                // Preparation may finish in the background, but must not start the movie or expire its watchdog.
                run.LastProgressAt = Time.realtimeSinceStartup;
                return;
            }
            if (!run.Started)
            {
                if (run.Player.isPrepared)
                {
                    run.Started = true; run.LastProgressAt = Time.realtimeSinceStartup;
                    run.LastMediaTime = -1d;
                    run.Player.Play();
                }
                else if (Time.realtimeSinceStartup - run.LastProgressAt > PrepareTimeoutSeconds)
                    Fail(run, "Video preparation timed out.");
                return;
            }
            if (run.Player.time != run.LastMediaTime)
            { run.LastMediaTime = run.Player.time; run.LastProgressAt = Time.realtimeSinceStartup; }
            else if (Time.realtimeSinceStartup - run.LastProgressAt > StallTimeoutSeconds)
                Fail(run, "Video decoding stopped making progress.");
        }

        private void Fail(Playback run, string error)
        {
            if (current != run) return;
            run.Failure = error; run.IsDone = true;
            Debug.LogWarning("S01 formal video could not play; using the existing placeholder. " + error, this);
            Release(run);
        }

        /// <summary>Development-only successful endpoint; the slot still owns preparation and reveal.</summary>
        public bool TrySkip(Playback expected)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (expected == null || current != expected || expected.IsDone ||
                expected.Sequence == null || expected.Sequence.IsDone) return false;
            expected.WasSkipped = true;
            expected.Succeeded = true;
            expected.IsDone = true;
            if (expected.Player != null && expected.Player.isPlaying) expected.Player.Pause();
            if (expected.AudioSources != null)
                foreach (var source in expected.AudioSources) if (source != null) source.Stop();
            return true;
#else
            return false;
#endif
        }

        public void Cancel()
        {
            var run = current;
            if (run == null) return;
            run.WasCancelled = true; run.IsDone = true;
            Release(run);
            if (run.Presenter != null && run.Sequence != null && !run.Sequence.IsDone) run.Presenter.Cancel();
        }

        public void Release(Playback run)
        {
            if (run == null || current != run) return;
            current = null;
            if (run.Presenter != null)
            {
                if (run.Cancelled != null) run.Presenter.Cancelled -= run.Cancelled;
                if (run.Presenter.stillImage == run.Screen) run.Presenter.stillImage = run.PreviousStill;
            }
            if (run.Player != null)
            {
                run.Player.loopPointReached -= run.Ended; run.Player.errorReceived -= run.Error;
                run.Player.Stop(); run.Player.targetTexture = null;
            }
            if (run.AudioSources != null)
                foreach (var source in run.AudioSources) if (source != null) source.Stop();
            if (run.Hidden != null)
                for (int i = 0; i < run.Hidden.Length; i++)
                    if (run.Hidden[i] != null) run.Hidden[i].SetActive(run.WasVisible[i]);
            if (run.ScreenRoot != null)
            {
                run.ScreenRoot.SetActive(false);
                Destroy(run.ScreenRoot);
            }
            if (run.Root != null) Destroy(run.Root);
            if (run.Texture != null) { run.Texture.Release(); Destroy(run.Texture); }
        }
    }
}
