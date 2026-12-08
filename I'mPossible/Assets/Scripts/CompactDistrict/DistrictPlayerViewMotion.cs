using ImPossible.CompactDistrict.Q1;
using ImPossible.Shared;
using ImPossible.Shared.Session;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    /// <summary>An explicitly bound chapter may supply exploration without street quest instances.</summary>
    public interface IDistrictExplorationContext
    {
        CompactDistrictTestPlayer Player { get; }
        Camera ViewCamera { get; }
        bool CanExplore { get; }
    }

    /// <summary>Ch1 walking waveform, owned only by the explicitly bound street view.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(50)]
    public sealed class DistrictPlayerViewMotion : MonoBehaviour
    {
        public CompactDistrictTestPlayer player;
        public Camera viewCamera;
        public Q1DeliveryController q1;
        public Q2DeliveryController q2;
        public DistrictDeliveryHub hub;
        [Tooltip("Optional scene-owned IDistrictExplorationContext. Unassigned preserves the Ch2 quest policy.")]
        public MonoBehaviour explorationContext;
        [Min(0f)] public float verticalAmplitude = .014f;
        [Min(0f)] public float horizontalAmplitude = .004f;
        [Min(.1f)] public float cycleMetres = 1.6f;
        [Min(.01f)] public float settleSeconds = .08f;

        private CharacterController body;
        private CompactDistrictTestPlayer subscribedPlayer;
        private Vector3 previousPosition, offset, smoothingVelocity;
        private float phase;
        private bool sampling, applied;
        private Transform shiftedCamera, shiftedParent, sampledCamera, sampledParent;
        private Vector3 originalLocalPosition, lastLocalPosition;

        public bool SupportsScene => explorationContext != null
            ? explorationContext is IDistrictExplorationContext context &&
              explorationContext.gameObject.scene == gameObject.scene &&
              context.Player == player && context.ViewCamera == viewCamera
            : CompactDistrictDemoController.IsStreetScene(this);

        // The reticle observes the same state but does not depend on this effect being enabled.
        public bool CanExplore
        {
            get
            {
                if (!Application.isPlaying || !SupportsScene ||
                    player == null || !player.isActiveAndEnabled || player.InputSuppressed ||
                    !player.CursorLocked || Cursor.lockState != CursorLockMode.Locked ||
                    viewCamera == null || !viewCamera.isActiveAndEnabled || Time.timeScale <= 0f) return false;
                if (explorationContext != null)
                {
                    if (!explorationContext.isActiveAndEnabled ||
                        !((IDistrictExplorationContext)explorationContext).CanExplore) return false;
                }
                else if (CompactDistrictDemoController.BlocksInputFor(this) ||
                    StreetChapterTwoIntroController.BlocksFor(this) ||
                    q1 == null || !q1.isActiveAndEnabled || q1.BlocksExplorationFeedback ||
                    q2 != null && q2.isActiveAndEnabled && q2.IsStoryBusy ||
                    hub != null && hub.isActiveAndEnabled && hub.IsEntryBusy) return false;
                var gate = player.ControlGate;
                return gate != null && !gate.InputConsumed && !gate.HasCursorOwner && gate.Allows(ControlChannels.All);
            }
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            body = player != null ? player.GetComponent<CharacterController>() : null;
            subscribedPlayer = player;
            if (subscribedPlayer != null) subscribedPlayer.ViewPoseResetting += ClearMotion;
            GameSessionState.SessionReset += ResetRun;
            ClearMotion();
        }

        private void OnDisable()
        {
            if (subscribedPlayer != null) subscribedPlayer.ViewPoseResetting -= ClearMotion;
            subscribedPlayer = null;
            GameSessionState.SessionReset -= ResetRun;
            ClearMotion();
        }

        private void ResetRun(int _) => ClearMotion();

        private void LateUpdate()
        {
            bool retainedPose = ReleaseOffset();
            if (!retainedPose || !CanExplore || body == null || !body.enabled || !body.isGrounded ||
                Time.deltaTime <= 0f || player.WalkSampleFrame != Time.frameCount)
            { ClearMotion(); return; }

            var cameraTransform = viewCamera.transform;
            var position = player.transform.position;
            if (!sampling || sampledCamera != cameraTransform || sampledParent != cameraTransform.parent)
            {
                ClearMotion();
                previousPosition = position;
                sampledCamera = cameraTransform;
                sampledParent = cameraTransform.parent;
                sampling = true;
                return;
            }
            var rootMovement = position - previousPosition;
            previousPosition = position;
            rootMovement.y = 0f;
            var movement = player.WalkDisplacement;
            movement.y = 0f;
            // Detect even small external teleports rather than counting them as player steps.
            if ((rootMovement - movement).sqrMagnitude > .000001f || movement.magnitude > .5f)
            { ClearMotion(); return; }

            float distance = player.IsWalking ? movement.magnitude : 0f;
            bool moving = distance > .0001f;
            var target = Vector3.zero;
            if (moving)
            {
                phase = Mathf.Repeat(phase + distance * (Mathf.PI * 2f / Mathf.Max(.1f, cycleMetres)), Mathf.PI * 4f);
                target = new Vector3(Mathf.Sin(phase * .5f) * horizontalAmplitude,
                    Mathf.Sin(phase) * verticalAmplitude, 0f);
            }
            offset = Vector3.SmoothDamp(offset, target, ref smoothingVelocity,
                Mathf.Max(.01f, settleSeconds), Mathf.Infinity, Time.deltaTime);
            if (!moving && offset.sqrMagnitude < .00000001f)
            { offset = smoothingVelocity = Vector3.zero; phase = 0f; }
            if (offset == Vector3.zero) return;

            shiftedCamera = cameraTransform;
            shiftedParent = cameraTransform.parent;
            originalLocalPosition = cameraTransform.localPosition;
            lastLocalPosition = originalLocalPosition + offset;
            cameraTransform.localPosition = lastLocalPosition;
            applied = true;
        }

        private bool ReleaseOffset()
        {
            if (!applied) return true;
            bool ownsPose = shiftedCamera != null && shiftedCamera.parent == shiftedParent &&
                (shiftedCamera.localPosition - lastLocalPosition).sqrMagnitude < .00000001f;
            if (ownsPose) shiftedCamera.localPosition = originalLocalPosition;
            applied = false;
            return ownsPose;
        }

        private void ClearMotion()
        {
            ReleaseOffset();
            sampling = false;
            offset = smoothingVelocity = Vector3.zero;
            phase = 0f;
            shiftedCamera = shiftedParent = sampledCamera = sampledParent = null;
        }
    }
}
