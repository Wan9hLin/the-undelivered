using System.Collections.Generic;
using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.H4
{
    /// <summary>Owns the supervisor's lines and footsteps, the bag and the exit door sounds.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(250)]
    public sealed class PostOfficeS06EventAudio : MonoBehaviour
    {
        public PostOfficeS06Controller owner;
        public SharedAudioRouter router;
        public AudioSource supervisorSource, bagSource, doorSource;
        public AudioClip stepA, stepB, bagOpen, doorOpen;
        public AudioSource voiceSource;
        public AudioClip supervisorLineOne, supervisorLineTwo;
        [Range(0f, 1f)] public float voiceVolume = .65f;
        [Range(0f, 1f)] public float stepVolume = .7f, bagVolume = .9f, doorVolume = .9f;

        private readonly HashSet<AudioSource> paused = new HashSet<AudioSource>();
        private bool configured, sampled, wasWalking;
        private int entry = -1, lastBagEntry = -1, lastDoorEntry = -1, lastStep = -1;
        private int lastVoiceLine = -1;
        private float lastElapsed, lastDistance;
        public int SupervisorSteps { get; private set; }
        public int BagOpens { get; private set; }
        public int DoorOpens { get; private set; }

        private void Awake()
        {
            configured = owner != null && router != null && router.IsConfigured &&
                supervisorSource != null && bagSource != null && doorSource != null &&
                stepA != null && stepB != null && bagOpen != null && doorOpen != null;
            if (!configured)
            {
                Debug.LogError("S06 event sounds need three dedicated routed sources and the selected clips. Run Configure S06 event sounds.", this);
                enabled = false;
                return;
            }
            foreach (var source in Sources())
            {
                bool isVoice = source == voiceSource;
                source.playOnAwake = source.loop = false;
                source.spatialBlend = isVoice ? 0f : 1f; source.dopplerLevel = 0f;
                source.outputAudioMixerGroup = router.Group(isVoice ? SharedAudioBus.VO : SharedAudioBus.SFX);
            }
            if (voiceSource != null) voiceSource.ignoreListenerPause = false;
            foreach (var clip in new[] { stepA, stepB, bagOpen, doorOpen, supervisorLineOne, supervisorLineTwo })
                if (clip != null && clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
        }

        private void OnEnable()
        {
            if (owner == null) return;
            owner.BagOpeningStarted += OpenBag;
            owner.DoorOpeningStarted += OpenDoor;
            owner.PresentationCancelled += Cancel;
        }

        private void LateUpdate()
        {
            if (!configured) return;
            if (!owner.IsEventAudioActive) { Cancel(); return; }
            BeginEntry();
            supervisorSource.transform.position = owner.supervisor.position + Vector3.up * .12f;
            bagSource.transform.position = owner.bagFlap.position;
            doorSource.transform.position = owner.door.knob.position;
            if (owner.EventAudioPaused)
            {
                foreach (var source in Sources())
                    if (source.isPlaying) { source.Pause(); paused.Add(source); }
                return;
            }
            foreach (var source in Sources()) if (paused.Remove(source)) source.UnPause();
            UpdateSupervisorVoice();

            float distance = owner.SupervisorWalkDistance;
            float time = owner.PhaseElapsed;
            bool walking = owner.SupervisorIsWalking;
            int step = Mathf.FloorToInt(distance / Mathf.Max(.05f, owner.strideMetres * .5f));
            if (!walking) { Stop(supervisorSource); lastStep = -1; wasWalking = false; }
            else if (sampled && (distance < lastDistance || (wasWalking && time - lastElapsed > .5f)))
            {
                Stop(supervisorSource); lastStep = step; // No catch-up after a preview jump.
            }
            else if (step != lastStep)
            {
                if (wasWalking || distance < owner.strideMetres * .375f)
                {
                    Play(supervisorSource, (step & 1) == 0 ? stepA : stepB, stepVolume);
                    SupervisorSteps++;
                }
                lastStep = step;
            }
            sampled = true; wasWalking = walking; lastDistance = distance; lastElapsed = time;
        }

        private void UpdateSupervisorVoice()
        {
            if (voiceSource == null) return;
            int line = owner.SupervisorLineIndex;
            if (line == lastVoiceLine) return;
            lastVoiceLine = line;
            var clip = line == 0 ? supervisorLineOne : line == 1 ? supervisorLineTwo : null;
            if (clip != null) Play(voiceSource, clip, voiceVolume);
            else
            {
                Stop(voiceSource);
                voiceSource.clip = null;
            }
        }

        private void BeginEntry()
        {
            if (entry == owner.EntryCount) return;
            StopAll(); entry = owner.EntryCount; lastBagEntry = lastDoorEntry = lastVoiceLine = -1;
            SupervisorSteps = BagOpens = DoorOpens = 0; sampled = wasWalking = false; lastStep = -1;
        }

        private void OpenBag()
        {
            if (!configured || !isActiveAndEnabled || !owner.IsEventAudioActive || owner.EventAudioPaused ||
                owner.Stage != PostOfficeS06Controller.S06Stage.OpeningBag) return;
            BeginEntry();
            if (lastBagEntry == entry) return;
            lastBagEntry = entry;
            bagSource.transform.position = owner.bagFlap.position;
            Play(bagSource, bagOpen, bagVolume); BagOpens++;
        }

        private void Play(AudioSource source, AudioClip clip, float volume)
        {
            Stop(source); source.clip = clip; source.volume = Mathf.Clamp01(volume); source.Play();
        }
        private void OpenDoor()
        {
            if (!configured || !isActiveAndEnabled || !owner.IsEventAudioActive || owner.EventAudioPaused ||
                owner.Stage != PostOfficeS06Controller.S06Stage.ExitReady || owner.CollectedCount != 3) return;
            BeginEntry();
            if (lastDoorEntry == entry) return;
            lastDoorEntry = entry;
            doorSource.transform.position = owner.door.knob.position;
            Play(doorSource, doorOpen, doorVolume); DoorOpens++;
        }
        private IEnumerable<AudioSource> Sources()
        {
            yield return supervisorSource;
            yield return bagSource;
            yield return doorSource;
            if (voiceSource != null) yield return voiceSource;
        }
        private void Stop(AudioSource source)
        {
            if (source != null) source.Stop(); // Also discard voices suspended by the pause menu.
            paused.Remove(source);
        }
        private void StopAll() { foreach (var source in Sources()) Stop(source); }
        private void Cancel()
        {
            StopAll(); sampled = wasWalking = false; lastStep = -1;
            entry = lastBagEntry = lastDoorEntry = lastVoiceLine = -1;
            if (voiceSource != null) voiceSource.clip = null;
        }
        private void OnDisable()
        {
            if (owner != null)
            {
                owner.BagOpeningStarted -= OpenBag;
                owner.DoorOpeningStarted -= OpenDoor;
                owner.PresentationCancelled -= Cancel;
            }
            Cancel();
        }
    }
}
