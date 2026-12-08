using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Office walking offsets and footsteps; movement and scripted poses keep their existing owners.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]
    public sealed class PostOfficeWalkMotion : MonoBehaviour
    {
        public PostOfficePlayerModeAdapter modes;
        [Header("First-person walking motion")]
        [Min(0f)] public float verticalAmplitude = 0.014f;
        [Min(0f)] public float horizontalAmplitude = 0.004f;
        [Min(0.1f)] public float cycleMetres = 1.6f;
        [Min(0.01f)] public float settleSeconds = 0.08f;

        [Header("S02 player walking sound")]
        public AudioSource footstepSource;

        private SharedGameSession session;
        private Vector3 previousPosition, offset, smoothingVelocity;
        private float phase;
        private float footstepWalkPitch = 1f;
        private bool sampling, applied;
        private Transform shiftedCamera, shiftedParent;
        private Vector3 originalLocalPosition, lastLocalPosition;

        private void Awake()
        {
            if (footstepSource == null) return;
            footstepWalkPitch = footstepSource.pitch;
            footstepSource.playOnAwake = false;
            footstepSource.loop = true;
            footstepSource.spatialBlend = 0f;
            footstepSource.Stop();
            var clip = footstepSource.clip;
            if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
                clip.LoadAudioData();
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            session = SharedGameSession.Ensure();
            session.RunResetting += ClearMotion;
        }

        private void OnDisable()
        {
            if (session != null) session.RunResetting -= ClearMotion;
            ClearMotion();
        }

        private void LateUpdate()
        {
            ReleaseOffset();
            if (!CanAnimate() || Time.deltaTime <= 0f)
            { ClearMotion(); return; }

            var position = modes.PlayerRoot.position;
            if (!sampling)
            { previousPosition = position; sampling = true; return; }
            var movement = position - previousPosition;
            previousPosition = position;
            movement.y = 0f;
            float distance = movement.magnitude;
            var player = modes.standingPlayer;
            bool hasWalkSample = player.WalkSampleFrame == Time.frameCount && player.IsWalking;
            Vector3 walkDisplacement = hasWalkSample ? player.WalkDisplacement : Vector3.zero;
            walkDisplacement.y = 0f;
            // Reject unexplained position changes while allowing larger steps at sprint speed.
            if (distance > 0.5f && (movement - walkDisplacement).sqrMagnitude > 0.000001f)
            { ClearMotion(); return; }

            bool moving = distance > 0.0001f;
            SetFootstepsMoving(moving && walkDisplacement.sqrMagnitude > 0.00000001f && !AudioListener.pause,
                player.MovementSpeedMultiplier);
            var target = Vector3.zero;
            if (moving)
            {
                phase = Mathf.Repeat(phase + distance * (Mathf.PI * 2f / Mathf.Max(0.1f, cycleMetres)), Mathf.PI * 4f);
                target = new Vector3(Mathf.Sin(phase * 0.5f) * horizontalAmplitude,
                    Mathf.Sin(phase) * verticalAmplitude, 0f);
            }
            offset = Vector3.SmoothDamp(offset, target, ref smoothingVelocity,
                Mathf.Max(0.01f, settleSeconds), Mathf.Infinity, Time.deltaTime);
            if (!moving && offset.sqrMagnitude < 0.00000001f)
            { offset = smoothingVelocity = Vector3.zero; phase = 0f; }
            if (offset == Vector3.zero) return;

            shiftedCamera = modes.viewCamera.transform;
            shiftedParent = shiftedCamera.parent;
            originalLocalPosition = shiftedCamera.localPosition;
            lastLocalPosition = originalLocalPosition + offset;
            shiftedCamera.localPosition = lastLocalPosition;
            applied = true;
        }

        private bool CanAnimate() => modes != null && modes.IsStanding && modes.ChoiceMovementEnabled &&
            modes.PlayerRoot != null && modes.standingBody != null && modes.standingBody.enabled && modes.standingBody.isGrounded &&
            modes.standingPlayer != null && modes.standingPlayer.isActiveAndEnabled && modes.standingPlayer.CursorLocked &&
            modes.controlGate != null && !modes.controlGate.InputConsumed && !modes.controlGate.HasCursorOwner &&
            modes.controlGate.Allows(ControlChannels.Move | ControlChannels.Look) &&
            modes.viewCamera != null && modes.viewCamera.transform.parent == modes.standingView;

        private void SetFootstepsMoving(bool moving, float speedMultiplier)
        {
            if (!moving)
            { StopFootsteps(); return; }
            if (footstepSource == null || !footstepSource.isActiveAndEnabled || footstepSource.clip == null) return;
            footstepSource.pitch = footstepWalkPitch * speedMultiplier;
            if (!footstepSource.isPlaying) footstepSource.Play();
        }

        private void StopFootsteps()
        {
            if (footstepSource == null) return;
            if (footstepSource.isPlaying) footstepSource.Stop();
            footstepSource.pitch = footstepWalkPitch;
        }

        private void ReleaseOffset()
        {
            // A sequence or Sit may already have reparented/repositioned the camera.
            // Restore only the local position that this component last wrote.
            if (applied && shiftedCamera != null && shiftedCamera.parent == shiftedParent &&
                (shiftedCamera.localPosition - lastLocalPosition).sqrMagnitude < 0.00000001f)
                shiftedCamera.localPosition = originalLocalPosition;
            applied = false;
        }

        private void ClearMotion()
        {
            StopFootsteps();
            ReleaseOffset();
            sampling = false;
            offset = smoothingVelocity = Vector3.zero;
            phase = 0f;
            shiftedCamera = shiftedParent = null;
        }
    }
}
