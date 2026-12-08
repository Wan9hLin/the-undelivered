using ImPossible.CompactDistrict;
using ImPossible.Shared.Interaction;
using UnityEngine;
using UnityEngine.Events;

namespace ImPossible.Shared
{
    [DefaultExecutionOrder(-100)]
    public sealed class SharedPlayerAdapter : MonoBehaviour
    {
        public PlayerControlGate gate;
        public CompactDistrictTestPlayer standingPlayer;
        public UnityEvent<bool> movementAllowed = new UnityEvent<bool>();
        public UnityEvent<bool> lookAllowed = new UnityEvent<bool>();
        private bool lastMove = true, lastLook = true;
        private readonly InspectionInputAdapter input = new InspectionInputAdapter();
        private void Awake() { if (gate == null) gate = GetComponent<PlayerControlGate>(); if (standingPlayer == null) standingPlayer = GetComponent<CompactDistrictTestPlayer>(); }
        private void Update()
        {
            if (gate == null) return;
            bool move = gate.Allows(ControlChannels.Move), look = gate.Allows(ControlChannels.Look);
            if (lastMove != move) { lastMove = move; movementAllowed.Invoke(move); }
            if (lastLook != look) { lastLook = look; lookAllowed.Invoke(look); }
            // The player already checks the Move channel. A movement-only lease must leave
            // mouse look and conversation advance available; inspection/video still suppress both.
            if (standingPlayer != null) standingPlayer.SetInspectionInputSuppressed(!look || gate.InputConsumed || gate.HasCursorOwner);
            if (gate.InputConsumed) input.ConsumeEscape();
        }
        private void OnDisable() { if (standingPlayer != null) standingPlayer.SetInspectionInputSuppressed(false); movementAllowed.Invoke(true); lookAllowed.Invoke(true); }
    }
}
