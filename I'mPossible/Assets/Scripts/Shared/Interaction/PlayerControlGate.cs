using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.Shared
{
    [Flags] public enum ControlChannels { None = 0, Move = 1, Look = 2, Interact = 4, All = Move | Look | Interact }
    public enum SharedCursorPolicy { Preserve, Free, Locked }

    [DefaultExecutionOrder(-400)]
    [DisallowMultipleComponent]
    public sealed class PlayerControlGate : MonoBehaviour
    {
        public sealed class Lease : IDisposable
        {
            private PlayerControlGate owner;
            private readonly int id;
            internal int Id => id;
            internal Lease(PlayerControlGate owner, int id) { this.owner = owner; this.id = id; }
            public void Dispose() { if (owner != null) owner.Release(id); owner = null; }
        }
        private struct Request { public ControlChannels channels; public SharedCursorPolicy cursor; }
        private readonly Dictionary<int, Request> requests = new Dictionary<int, Request>();
        private SharedGameSession session;
        private int nextId, consumedFrame = -1;
        private bool cursorCaptured, previousVisible;
        private CursorLockMode previousLock;
        public bool HasCursorOwner { get { foreach (var item in requests.Values) if (item.cursor != SharedCursorPolicy.Preserve) return true; return false; } }
        public bool InputConsumed => consumedFrame == Time.frameCount;
        public bool Allows(ControlChannels channel)
        { foreach (var request in requests.Values) if ((request.channels & channel) != 0) return false; return true; }
        public bool HasBlockingOwnerExcept(Lease own, ControlChannels channel)
        { foreach (var item in requests) if ((own == null || item.Key != own.Id) && (item.Value.channels & channel) != 0) return true; return false; }
        public Lease Acquire(ControlChannels channels, SharedCursorPolicy cursor = SharedCursorPolicy.Preserve)
        {
            if (cursor != SharedCursorPolicy.Preserve && !cursorCaptured)
            { previousLock = Cursor.lockState; previousVisible = Cursor.visible; cursorCaptured = true; }
            int id = ++nextId; requests.Add(id, new Request { channels = channels, cursor = cursor });
            ApplyCursor(); return new Lease(this, id);
        }
        public void ConsumeInput() => consumedFrame = Time.frameCount;
        private void Release(int id) { requests.Remove(id); ApplyCursor(); }
        private void LateUpdate() => ApplyCursor();
        private void ApplyCursor()
        {
            bool free = false, locked = false;
            foreach (var item in requests.Values) { free |= item.cursor == SharedCursorPolicy.Free; locked |= item.cursor == SharedCursorPolicy.Locked; }
            if (free || locked) { Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free; }
            else if (cursorCaptured) { Cursor.lockState = previousLock; Cursor.visible = previousVisible; cursorCaptured = false; }
        }
        private void OnEnable() { session = SharedGameSession.Ensure(); session.RunResetting += Clear; }
        private void OnDisable() { if (session != null) session.RunResetting -= Clear; Clear(); }
        public void Clear() { requests.Clear(); ConsumeInput(); ApplyCursor(); }
    }
}
