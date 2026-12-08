using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace ImPossible.Shared
{
    [RequireComponent(typeof(Collider))]
    public sealed class InteractionZone : MonoBehaviour
    {
        public string triggerId = "TRG_SAMPLE";
        public Transform playerRoot;
        [Min(0f)] public float dwellSeconds = 3f;
        public bool oneShot = true, triggerEnabled = true;
        public UnityEvent onEntered = new UnityEvent(), onExited = new UnityEvent(), onDwelled = new UnityEvent();
        public event Action<InteractionZone> Entered, Exited, Dwelled;
        private readonly HashSet<Collider> inside = new HashSet<Collider>();
        private bool entered, exited, dwelled;
        private float elapsed;
        private Collider zoneCollider;
        private SharedGameSession session;
        private void Awake() { zoneCollider = GetComponent<Collider>(); if (!zoneCollider.isTrigger || playerRoot == null || string.IsNullOrWhiteSpace(triggerId)) Debug.LogError("InteractionZone needs a trigger Collider, Player root and stable ID.", this); }
        private void OnEnable() { session = SharedGameSession.Ensure(); session.RunResetting += ResetZone; }
        private void OnDisable() { if (session != null) session.RunResetting -= ResetZone; ResetZone(); }
        private bool IsPlayer(Collider other) => playerRoot != null && (other.transform == playerRoot || other.transform.IsChildOf(playerRoot));
        private void OnTriggerEnter(Collider other)
        {
            if (!triggerEnabled || !IsPlayer(other) || !inside.Add(other) || inside.Count != 1) return;
            elapsed = 0f;
            if (!oneShot || !entered) { entered = true; Entered?.Invoke(this); onEntered.Invoke(); }
        }
        private void OnTriggerExit(Collider other)
        {
            if (!inside.Remove(other) || inside.Count != 0) return;
            NotifyExit();
        }
        private void NotifyExit()
        {
            elapsed = 0f;
            if (triggerEnabled && (!oneShot || !exited)) { exited = true; Exited?.Invoke(this); onExited.Invoke(); }
        }
        private void Update()
        {
            if (!triggerEnabled) { inside.Clear(); elapsed = 0f; return; }
            int before = inside.Count;
            // CharacterController ResetPose can disable/re-enable a collider without
            // delivering OnTriggerExit. Non-overlapping bounds are certainly outside;
            // regular trigger callbacks retain the precise shape test during walking.
            inside.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy || !zoneCollider.bounds.Intersects(c.bounds));
            if (before > 0 && inside.Count == 0) NotifyExit();
            if (inside.Count == 0 || dwelled && oneShot) return;
            elapsed += Time.deltaTime;
            if (elapsed >= dwellSeconds) { elapsed = 0f; dwelled = true; Dwelled?.Invoke(this); onDwelled.Invoke(); }
        }
        public void ResetZone() { inside.Clear(); elapsed = 0f; entered = exited = dwelled = false; }
    }
}
