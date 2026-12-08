using System.Collections.Generic;
using ImPossible.Shared;
using TMPro;
using UnityEngine;

namespace ImPossible.PostOffice.H5
{
    /// <summary>S10 camera pullback, closing mix and opaque ending handoff.</summary>
    [DefaultExecutionOrder(-140)]
    [DisallowMultipleComponent]
    public sealed class PostOfficeS10Ending : MonoBehaviour
    {
        public PostOfficeS10Controller owner;
        [Min(.1f)] public float pullbackSeconds = 12f, fadeSeconds = 3f;
        [Min(.1f)] public float workPropSettleSeconds = .3f;
        [SerializeField] private float elapsed;
        [SerializeField] private int completionCount;
        private bool active, readyToComplete;
        private int generation, phaseFrame;
        private SharedGameSession session;
        private PostOfficeS10Controller.PhaseTicket ticket;
        private Vector3[] positions, forwards;
        private Transform workProp;
        private Vector3 workPropStart, workPropRest;
        private GameObject canvasRoot;
        private CanvasGroup cover;
        private TMP_Text thankYouCaption;
        private float thankYouElapsed;
        private const float ThankYouFadeSeconds = .8f;
        private const float BackgroundFadeSeconds = 4f;
        private readonly List<(AudioSource source, float volume)> backgroundSources = new();
        private float roomVolumeAtPullback;
        public float PhaseElapsed => elapsed;
        public float CoverAlpha => cover != null ? cover.alpha : 0f;
        public int CompletionCount => completionCount;
        public int SilencedSourceCount => backgroundSources.Count;
        public bool IsPresenting => active;
        public bool IsThankYouFullyVisible => active && owner != null &&
            owner.Phase == PostOfficeS10Phase.Completed && thankYouCaption != null &&
            thankYouElapsed >= ThankYouFadeSeconds;

        /// <summary>Release the completed cover and its silence before the start menu takes over.</summary>
        public void DismissCompletedPresentation()
        {
            if (owner != null && owner.Phase == PostOfficeS10Phase.Completed) ResetPresentation();
        }
        public bool CanComplete(PostOfficeS10Controller.PhaseTicket current) => active && readyToComplete &&
            owner.IsCurrent(ticket) && owner.IsCurrent(current);

        private void OnEnable()
        {
            if (owner == null) return;
            session = SharedGameSession.Ensure();
            session.RunResetting += ResetPresentation;
            owner.PhaseEntered += OnPhase;
            owner.Cancelled += OnCancelled;
        }
        private void OnPhase(PostOfficeS10Controller.PhaseTicket next)
        {
            if (!owner.IsCurrent(next)) return;
            if (next.Phase == PostOfficeS10Phase.Completed)
            {
                if (active)
                {
                    completionCount++;
                    phaseFrame = Time.frameCount;
                    thankYouElapsed = 0f;
                    thankYouCaption.alpha = 0f;
                    thankYouCaption.gameObject.SetActive(true);
                }
                return;
            }
            if (next.Phase != PostOfficeS10Phase.Pullback && next.Phase != PostOfficeS10Phase.FadeOut) return;
            ticket = next; elapsed = 0f; phaseFrame = Time.frameCount; readyToComplete = false;
            if (next.Phase != PostOfficeS10Phase.Pullback || active) return;
            if (!PreparePath() || owner.coworkerPresentation == null)
            { Debug.LogError("Configure a valid S10 ending path and clock presenter first.", this); owner.Cancel(); return; }
            active = true; generation = owner.Generation; completionCount = 0;
            BuildCover();
            var view = owner.opening.deskCamera.transform;
            positions[0] = view.position; forwards[0] = view.forward;
            if (owner.EndingVariant == PostOfficeS10EndingVariant.Later)
            {
                owner.coworkerPresentation.HideLine();
                workProp = owner.opening.AutomaticWorkProp;
                if (workProp != null)
                {
                    workPropStart = workProp.position;
                    // Undo the S10 pickup's 18cm lift while the camera starts withdrawing, without a new work step or sound.
                    workPropRest = workPropStart - Vector3.up * .18f;
                }
            }
            CaptureBackgroundLevels();
        }
        /// <summary>Also used by the Editor setup to validate its existing route without changing art.</summary>
        public bool PreparePath()
        {
            var route = owner != null && owner.scenePresentation != null ? owner.scenePresentation.pullbackRoute : null;
            if (route == null || route.Length < 2) return false;
            positions = new Vector3[route.Length]; forwards = new Vector3[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                if (route[i] == null) return false;
                positions[i] = route[i].position; forwards[i] = route[i].forward;
                if (!Finite(positions[i]) || !Finite(forwards[i])) return false;
            }
            return true;
        }
        private static bool Finite(Vector3 v) => !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
            !float.IsNaN(v.y) && !float.IsInfinity(v.y) && !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        public Pose SamplePath(float progress)
        {
            float value = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress)) * (positions.Length - 1);
            int i = Mathf.Min(Mathf.FloorToInt(value), positions.Length - 2);
            float t = value - i;
            var position = Curve(positions, i, t);
            var forward = Curve(forwards, i, t).normalized;
            return new Pose(position, Quaternion.LookRotation(forward, Vector3.up));
        }
        private static Vector3 Curve(Vector3[] points, int i, float t)
        {
            var a = points[Mathf.Max(0, i - 1)]; var b = points[i];
            var c = points[i + 1]; var d = points[Mathf.Min(points.Length - 1, i + 2)];
            return .5f * ((2f * b) + (-a + c) * t +
                (2f * a - 5f * b + 4f * c - d) * t * t + (-a + 3f * b - 3f * c + d) * t * t * t);
        }
        private void BuildCover()
        {
            var source = owner.opening.TimeCardTemplate.GetComponentInParent<Canvas>(true);
            canvasRoot = new GameObject("S10 Ending Cover", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler));
            canvasRoot.transform.SetParent(transform, false);
            var canvas = canvasRoot.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = source.sortingOrder + 100;
            var scaler = canvasRoot.GetComponent<UnityEngine.UI.CanvasScaler>();
            var original = source.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = original.uiScaleMode; scaler.referenceResolution = original.referenceResolution;
            scaler.screenMatchMode = original.screenMatchMode; scaler.matchWidthOrHeight = original.matchWidthOrHeight;
            var black = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(CanvasGroup));
            black.transform.SetParent(canvasRoot.transform, false);
            var rect = black.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = black.GetComponent<UnityEngine.UI.Image>(); image.color = Color.black; image.raycastTarget = false;
            cover = black.GetComponent<CanvasGroup>(); cover.alpha = 0f; cover.blocksRaycasts = cover.interactable = false;
            var captionObject = new GameObject("Thank You", typeof(RectTransform), typeof(TextMeshProUGUI));
            captionObject.transform.SetParent(canvasRoot.transform, false);
            thankYouCaption = captionObject.GetComponent<TextMeshProUGUI>();
            var template = owner.opening.SortingPromptTemplate;
            thankYouCaption.font = owner.opening.chapterTextFont != null ? owner.opening.chapterTextFont :
                template != null ? template.font : TMP_Settings.defaultFontAsset;
            if (template != null && template.font == thankYouCaption.font)
                thankYouCaption.fontSharedMaterial = template.fontSharedMaterial;
            thankYouCaption.fontSize = template != null ? template.fontSize : 48.4f;
            thankYouCaption.enableAutoSizing = false;
            thankYouCaption.textWrappingMode = TextWrappingModes.Normal;
            thankYouCaption.alignment = TextAlignmentOptions.Center;
            thankYouCaption.color = new Color32(232, 241, 255, 255);
            owner.opening.ApplyChapterPromptStyle(thankYouCaption);
            thankYouCaption.raycastTarget = false;
            thankYouCaption.text = "Thank you for playing.";
            var captionRect = thankYouCaption.rectTransform;
            captionRect.anchorMin = new Vector2(.1f, .4f); captionRect.anchorMax = new Vector2(.9f, .6f);
            captionRect.pivot = new Vector2(.5f, .5f); captionRect.offsetMin = captionRect.offsetMax = Vector2.zero;
            thankYouCaption.alpha = 0f;
            captionObject.SetActive(false);
        }
        private void Update()
        {
            if (!active) return;
            if (owner == null || session == null || session.RunGeneration != generation ||
                owner.Phase == PostOfficeS10Phase.Cancelled)
            { ResetPresentation(); return; }
            if (owner.Phase == PostOfficeS10Phase.Completed)
            {
                if (!owner.IsPresentationPaused && Time.frameCount != phaseFrame)
                {
                    thankYouElapsed = Mathf.Min(ThankYouFadeSeconds, thankYouElapsed + Time.deltaTime);
                    thankYouCaption.alpha = Mathf.SmoothStep(0f, 1f, thankYouElapsed / ThankYouFadeSeconds);
                }
                return;
            }
            if (!owner.IsCurrent(ticket)) { ResetPresentation(); return; }
            if (owner.IsPresentationPaused || Time.frameCount == phaseFrame) return;
            elapsed += Time.deltaTime;
            bool hasVisitor = owner.EndingVariant == PostOfficeS10EndingVariant.Later;
            if (ticket.Phase == PostOfficeS10Phase.Pullback)
            {
                float progress = elapsed / Mathf.Max(.1f, pullbackSeconds);
                var pose = SamplePath(progress);
                owner.opening.SetDeskViewPose(pose.position, pose.rotation);
                if (workProp != null) workProp.position = Vector3.Lerp(workPropStart, workPropRest,
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(.1f, workPropSettleSeconds))));
                if (hasVisitor) owner.coworkerPresentation.SampleSilentConversation(elapsed);
                owner.coworkerPresentation.SetTickPullbackProgress(progress);
                FadeBackground();
                if (elapsed >= pullbackSeconds) Complete();
            }
            else if (ticket.Phase == PostOfficeS10Phase.FadeOut)
            {
                cover.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(.1f, fadeSeconds)));
                if (hasVisitor) owner.coworkerPresentation.SampleSilentConversation(pullbackSeconds + elapsed);
                if (cover.alpha >= 1f)
                {
                    owner.opening.audioFeedback?.StopAll();
                    StopBackgroundSources();
                    Complete();
                }
            }
        }
        private void Complete()
        { readyToComplete = true; owner.TryCompletePhase(ticket); }
        private void CaptureBackgroundLevels()
        {
            var tick = owner.coworkerPresentation.tickSource;
            var feedback = owner.opening.audioFeedback;
            var room = feedback != null ? feedback.roomSource : null;
            roomVolumeAtPullback = room != null && feedback.roomVolume > 0f
                ? Mathf.Clamp01(room.volume / feedback.roomVolume)
                : 0f;
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (source != tick && source != room && source.gameObject.scene == gameObject.scene && source.isPlaying)
                    backgroundSources.Add((source, source.volume));
            }
        }

        private void FadeBackground()
        {
            float duration = Mathf.Min(BackgroundFadeSeconds, Mathf.Max(.1f, pullbackSeconds));
            float remaining = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(elapsed / duration));
            var feedback = owner.opening.audioFeedback;
            feedback?.SetRoomVolumeMultiplier(roomVolumeAtPullback * remaining);
            if (remaining <= 0f) feedback?.SetOfficeActive(false);
            foreach (var (source, volume) in backgroundSources)
                if (source != null) source.volume = volume * remaining;
        }

        private void StopBackgroundSources()
        {
            foreach (var (source, _) in backgroundSources)
                if (source != null) source.Stop();
        }

        private void OnCancelled(int ignored) => ResetPresentation();
        private void ResetPresentation()
        {
            if (active && owner != null)
                owner.opening?.audioFeedback?.SetRoomVolumeMultiplier(1f);
            active = readyToComplete = false;
            StopBackgroundSources();
            foreach (var (source, volume) in backgroundSources)
                if (source != null) source.volume = volume;
            backgroundSources.Clear(); positions = forwards = null; workProp = null;
            if (canvasRoot != null) { canvasRoot.SetActive(false); Destroy(canvasRoot); }
            canvasRoot = null; cover = null; thankYouCaption = null; thankYouElapsed = 0f;
        }
        private void OnDisable()
        {
            if (owner != null)
            {
                owner.PhaseEntered -= OnPhase; owner.Cancelled -= OnCancelled;
                if (active) owner.Cancel();
            }
            if (session != null) session.RunResetting -= ResetPresentation;
            ResetPresentation();
        }
    }
}
