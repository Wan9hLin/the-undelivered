using ImPossible.Chapter3;
using ImPossible.CompactDistrict;
using ImPossible.CompactDistrict.Q1;
using ImPossible.Shared.Session;
using UnityEngine;

namespace ImPossible.Shared
{
    /// <summary>Listens to chapter state; never changes a task, a timer or a choice.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(500)]
    public sealed class ChapterAudioAmbience : MonoBehaviour
    {
        private const string StreetAmbienceCue = "ch2.street";

        // Unity scales the curve to the tram cue's maximum distance.
        private static readonly AnimationCurve TramDistanceRolloff = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(2f, 1f),
            new Keyframe(5f, .36f),
            new Keyframe(10f, .10f),
            new Keyframe(16f, .02f),
            new Keyframe(22f, 0f));

        public Chapter3Foundation chapter;
        public Chapter3FinalChoice choice;
        public Q1DeliveryController street;
        public DistrictDeliveryHub hub;
        public StreetTramPatrol tram;
        public AudioSource environment, vehicle, departure;
        private bool started, broadcastPlayed, committed;
        private Chapter3BlueHouseInvestigation investigation;
        private float broadcastDelayRemaining = -1f;
        private int broadcastScheduledFrame;
        private Vector3 lastTramPosition;
        private float lastFixedTime = -1f;
        private bool moving;

        private void OnEnable()
        {
            ResetAudio();
            PreloadStreetAmbience();
            if (chapter == null && tram != null && vehicle != null)
                vehicle.SetCustomCurve(AudioSourceCurveType.CustomRolloff, TramDistanceRolloff);
            GameSessionState.SessionReset += SessionReset;
            if (chapter != null) chapter.ChapterResetting += ChapterReset;
            if (choice != null) choice.ChoiceCommitted += ChoiceCommitted;
            if (chapter != null)
            {
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    foreach (var candidate in root.GetComponentsInChildren<Chapter3BlueHouseInvestigation>(true))
                        if (candidate.chapter == chapter)
                        {
                            if (investigation != null)
                            { Debug.LogWarning("Chapter audio needs one blue-house interaction owner; departure remains silent.", this); investigation = null; return; }
                            investigation = candidate;
                        }
                if (investigation != null) investigation.InteractionCompleted += HouseInteractionCompleted;
            }
        }
        private void SessionReset(int _)
        {
            ResetAudio();
            PreloadStreetAmbience();
        }

        private void PreloadStreetAmbience()
        {
            if (chapter != null || street == null || environment == null) return;
            // Keep the source detached until playback so intro cleanup cannot stop the preloaded stream.
            environment.clip = null;
            SharedAudioManager.PreloadInBackground(StreetAmbienceCue);
        }
        private void ChapterReset(int _) => ResetAudio();
        private void ChoiceCommitted(Chapter3FinalChoice.Submission _)
        {
            committed = true; broadcastDelayRemaining = -1f;
            SharedAudioManager.Stop(environment, true);
            SharedAudioManager.Stop(vehicle); SharedAudioManager.Stop(departure);
        }
        private void HouseInteractionCompleted(int generation)
        {
            if (chapter == null || !chapter.IsCurrent(generation) || committed || broadcastPlayed || broadcastDelayRemaining >= 0f) return;
            broadcastDelayRemaining = 5f;
            broadcastScheduledFrame = Time.frameCount;
        }
        private void ResetAudio()
        { StopSources(); started = broadcastPlayed = committed = moving = false; lastFixedTime = -1f; broadcastDelayRemaining = -1f; }
        private void StopSources()
        { SharedAudioManager.Stop(environment); SharedAudioManager.Stop(vehicle); SharedAudioManager.Stop(departure); }

        private void LateUpdate()
        {
            bool harbor = chapter != null;
            bool valid = harbor ? chapter.isActiveAndEnabled && chapter.IsReady : street != null && street.isActiveAndEnabled;
            bool presentation = !harbor && (StreetChapterTwoIntroController.BlocksFor(this) ||
                StreetChapterTwoEndingController.BlocksFor(this) || StreetChapterThreeHandoffController.BlocksFor(this));
            if (!valid || presentation || harbor && chapter.SceneHandoffPending)
            { StopSources(); return; }
            // The manager owns the selected route's sea fade; do not restart or hard-stop it here.
            if (committed) return;
            if (AudioListener.pause || Time.timeScale <= 0f || harbor && chapter.IsPaused ||
                !harbor && CompactDistrictDemoController.PausedFor(this)) return;
            if (!started)
            {
                bool ready = harbor ? chapter.IsLetterInstructionActive || chapter.CanExplore :
                    (hub != null && hub.IsEntryBusy) || !street.IsStoryBusy;
                if (!ready) return;
                started = true;
            }
            if (environment != null && !environment.isPlaying && SharedAudioManager.Prepare(environment, harbor ? "ch3.sea" : StreetAmbienceCue))
                environment.Play();
            if (harbor && !broadcastPlayed && broadcastDelayRemaining >= 0f && Time.frameCount > broadcastScheduledFrame)
            {
                broadcastDelayRemaining -= Time.deltaTime;
                if (broadcastDelayRemaining <= 0f)
                {
                    broadcastDelayRemaining = -1f;
                    broadcastPlayed = true;
                    if (departure != null && SharedAudioManager.Prepare(departure, "ch3.departure")) departure.Play();
                }
            }
            if (harbor) return;
            if (tram == null || !tram.isActiveAndEnabled || tram.LastError != null)
            { SharedAudioManager.Stop(vehicle); moving = false; return; }
            // Compare only on physics ticks: a rendered frame without FixedUpdate isn't a parked vehicle.
            if (lastFixedTime != Time.fixedTime)
            {
                moving = lastFixedTime >= 0f && (tram.transform.position - lastTramPosition).sqrMagnitude > .00000001f &&
                    tram.State != StreetTramPatrol.PatrolState.WaitingForPlayer &&
                    tram.State != StreetTramPatrol.PatrolState.InvalidConfiguration;
                lastFixedTime = Time.fixedTime; lastTramPosition = tram.transform.position;
            }
            SharedAudioManager.SetLoopActive(vehicle, "ch2.tram", moving);
        }
        private void OnDisable()
        {
            GameSessionState.SessionReset -= SessionReset;
            if (chapter != null) chapter.ChapterResetting -= ChapterReset;
            if (choice != null) choice.ChoiceCommitted -= ChoiceCommitted;
            if (investigation != null) investigation.InteractionCompleted -= HouseInteractionCompleted;
            investigation = null;
            ResetAudio();
        }
    }
}
