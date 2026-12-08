using UnityEngine;

namespace ImPossible.PostOffice.H5
{
    /// <summary>Only the actual S10 approach owns this independent footstep source.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(250)]
    public sealed class PostOfficeS10EventAudio : MonoBehaviour
    {
        public PostOfficeS10Coworker coworker;
        public AudioSource source;
        public AudioClip stepA, stepB;
        [Range(0f, 1f)] public float volume = .7f;
        private int generation = -1, lastStep = -1;
        private float lastDistance, lastElapsed;
        private bool configured, sampled, wasWalking, paused;
        public int Steps { get; private set; }

        private void Awake()
        {
            configured = coworker != null && coworker.owner != null && coworker.scene != null &&
                source != null && stepA != null && stepB != null &&
                coworker.owner.opening.audioFeedback.router.IsConfigured;
            if (!configured)
            {
                Debug.LogError("S10 coworker footsteps need their dedicated source and two clips. Run Configure S10 event sounds.", this);
                enabled = false; return;
            }
            source.loop = source.playOnAwake = false; source.spatialBlend = 1f; source.dopplerLevel = 0f;
            source.outputAudioMixerGroup = coworker.owner.opening.audioFeedback.router.sfx;
            foreach (var clip in new[] { stepA, stepB })
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }
        private void LateUpdate()
        {
            if (!configured) return;
            if (!coworker.IsEventAudioActive) { Stop(); sampled = wasWalking = false; return; }
            if (generation != coworker.owner.Generation)
            {
                Stop(); generation = coworker.owner.Generation; Steps = 0;
                sampled = wasWalking = false; lastStep = -1;
            }
            source.transform.position = coworker.scene.coworker.transform.position + Vector3.up * .12f;
            if (coworker.owner.IsPresentationPaused)
            {
                if (source.isPlaying) { source.Pause(); paused = true; }
                return;
            }
            if (paused) { source.UnPause(); paused = false; }
            float distance = coworker.WalkDistance, time = coworker.BeatElapsed;
            bool walking = coworker.CurrentBeat == PostOfficeS10Coworker.Beat.Approach && distance > 0f;
            int step = Mathf.FloorToInt(distance / Mathf.Max(.05f, coworker.strideMetres * .5f));
            if (!walking) { Stop(); lastStep = -1; }
            else if (sampled && (distance < lastDistance || (wasWalking && time - lastElapsed > .5f)))
            { Stop(); lastStep = step; }
            else if (step != lastStep)
            {
                if (wasWalking || distance < coworker.strideMetres * .375f)
                {
                    Stop(); source.clip = (step & 1) == 0 ? stepA : stepB;
                    source.volume = Mathf.Clamp01(volume); source.Play(); Steps++;
                }
                lastStep = step;
            }
            sampled = true; wasWalking = walking; lastDistance = distance; lastElapsed = time;
        }
        private void Stop() { if (source != null) source.Stop(); paused = false; }
        private void OnDisable() { Stop(); sampled = wasWalking = false; }
    }
}
