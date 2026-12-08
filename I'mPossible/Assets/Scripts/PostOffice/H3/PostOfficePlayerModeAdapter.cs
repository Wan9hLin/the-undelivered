using ImPossible.CompactDistrict;
using ImPossible.PostOffice.S1;
using ImPossible.Shared;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Owns office mode changes; uses S01 seated look and Kx's public standing API.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-150)]
    public sealed class PostOfficePlayerModeAdapter : MonoBehaviour
    {
        public S1OpeningController opening;
        public PlayerControlGate controlGate;
        public Camera viewCamera;
        public Transform seatPose;
        public Transform standPose;
        public Transform standingView;
        public CompactDistrictTestPlayer standingPlayer;
        public CharacterController standingBody;
        [Min(.1f)] public float standingEyeHeight = 1.85f;
        [SerializeField] private bool standing;
        [SerializeField] private bool choiceMovement;
        private Transform cameraParent;
        private Vector3 seatedPosition;
        private Quaternion seatedRotation;
        private PlayerControlGate.Lease seatedCursor;
        private SharedGameSession session;
        public bool IsStanding => standing;
        public bool ChoiceMovementEnabled => choiceMovement;
        public Transform PlayerRoot => standingPlayer != null ? standingPlayer.transform : null;
        internal event System.Func<bool> StandRequested;

        private void Awake()
        {
            if (viewCamera == null || opening == null || controlGate == null || seatPose == null ||
                standPose == null || standingView == null || standingPlayer == null || standingBody == null)
            {
                Debug.LogError("PostOffice player mode needs camera, desk, gate, seat/stand poses and standing player references.", this);
                enabled = false;
                return;
            }
            cameraParent = viewCamera.transform.parent;
            seatedPosition = viewCamera.transform.position;
            seatedRotation = viewCamera.transform.rotation;
            standingPlayer.enabled = false;
            standingBody.enabled = false;
            standing = choiceMovement = false;
        }
        private void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.RunResetting += ResetForNewRun;
            if (controlGate != null) AcquireSeatedCursor();
        }
        private void OnDisable()
        {
            if (session != null) session.RunResetting -= ResetForNewRun;
            choiceMovement = false;
            if (standingPlayer != null) standingPlayer.enabled = false;
            if (standingBody != null) standingBody.enabled = false;
            RestoreCameraParent();
            if (opening != null) opening.SetDeskViewPose(seatPose);
            opening?.SetDeskLookOwnership(true);
            seatedCursor?.Dispose();
            seatedCursor = null;
            standing = false;
        }

        /// <summary>Null pose preserves the current seated view, or restores the view saved on standing.</summary>
        public void Sit(Transform pose, bool allowChoiceMovement)
        {
            if (!isActiveAndEnabled || viewCamera == null || opening == null) return;
            bool wasStanding = standing;
            choiceMovement = allowChoiceMovement;
            standingPlayer.enabled = false;
            standingBody.enabled = false;
            RestoreCameraParent();
            standing = false;
            if (pose != null) opening.SetDeskViewPose(pose);
            else if (wasStanding)
            {
                opening.SetDeskViewPose(seatedPosition, seatedRotation);
            }
            opening.SetDeskLookOwnership(true, true);
            AcquireSeatedCursor();
            controlGate.ConsumeInput();
        }
        public void SetChoiceMovement(bool allowed) => choiceMovement = allowed;
        private void ResetForNewRun() => Sit(seatPose, false);

        private void Update()
        {
            bool permitted = controlGate.Allows(ControlChannels.Move | ControlChannels.Look) && !controlGate.InputConsumed;
            if (standing)
            {
                // Kx still applies gravity when input is suppressed. Disable its component
                // under a sequence lease so the presenter alone owns the camera pose.
                bool mayRun = choiceMovement && permitted && !controlGate.HasCursorOwner;
                if (standingPlayer.enabled != mayRun) standingPlayer.enabled = mayRun;
                standingPlayer.SetInspectionInputSuppressed(!mayRun);
                return;
            }
            var keyboard = Keyboard.current;
            if (!choiceMovement || !permitted || keyboard == null) return;
            if ((keyboard.wKey.isPressed || keyboard.aKey.isPressed ||
                keyboard.sKey.isPressed || keyboard.dKey.isPressed) &&
                !(StandRequested?.Invoke() ?? false)) Stand();
        }

        public bool Stand() => StandUnderCover(null);

        /// <summary>A seat transition may stand while its own input lease keeps the view covered.</summary>
        internal bool StandUnderCover(PlayerControlGate.Lease coverLease)
        {
            if (!isActiveAndEnabled || standing || !choiceMovement || controlGate.InputConsumed ||
                controlGate.HasBlockingOwnerExcept(coverLease, ControlChannels.Move | ControlChannels.Look)) return false;
            return EnterStanding(standPose, viewCamera.transform.eulerAngles.y);
        }

        /// <summary>A sequence owner places the player while its opaque cover and control lease are held.</summary>
        public bool EnterFreeWalk(Transform pose)
        {
            if (!isActiveAndEnabled || pose == null || viewCamera == null || standingPlayer == null) return false;
            choiceMovement = true;
            bool entered = EnterStanding(pose, pose.eulerAngles.y);
            if (entered) standingPlayer.SetViewRotation(pose.rotation);
            return entered;
        }

        private bool EnterStanding(Transform pose, float heading)
        {
            seatedPosition = viewCamera.transform.position;
            seatedRotation = viewCamera.transform.rotation;
            opening.SetDeskLookOwnership(false);
            seatedCursor?.Dispose();
            seatedCursor = null;
            standingView.localPosition = Vector3.up * standingEyeHeight;
            standingView.localRotation = Quaternion.identity;
            viewCamera.transform.SetParent(standingView, false);
            viewCamera.transform.localPosition = Vector3.zero;
            viewCamera.transform.localRotation = Quaternion.identity;
            standingBody.enabled = true;
            standingPlayer.ResetPose(pose);
            standingPlayer.transform.rotation = Quaternion.Euler(0f, heading, 0f);
            standing = true;
            standingPlayer.SetInspectionInputSuppressed(true);
            standingPlayer.enabled = true;
            controlGate.ConsumeInput();
            return true;
        }
        private void RestoreCameraParent()
        {
            if (viewCamera != null && viewCamera.transform.parent != cameraParent)
                viewCamera.transform.SetParent(cameraParent, true);
        }
        private void AcquireSeatedCursor()
        {
            seatedCursor?.Dispose();
            seatedCursor = controlGate.Acquire(ControlChannels.None, SharedCursorPolicy.Free);
        }
    }
}
