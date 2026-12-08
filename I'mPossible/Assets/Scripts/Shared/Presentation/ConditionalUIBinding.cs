using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.Shared
{
    /// <summary>Conditions and temporary visibility owners are evaluated independently.</summary>
    public class ConditionalUIBinding : MonoBehaviour
    {
        public GameObject visualRoot;
        public string stateId = SharedStateStore.MailboxSeen;
        public bool expectedValue = true;
        private readonly HashSet<int> hiddenOwners = new HashSet<int>();
        private int nextOwner;
        private SharedGameSession session;

        private sealed class HideLease : IDisposable
        {
            private ConditionalUIBinding binding;
            private readonly int id;
            public HideLease(ConditionalUIBinding binding, int id) { this.binding = binding; this.id = id; }
            public void Dispose()
            {
                if (binding == null) return;
                binding.hiddenOwners.Remove(id); binding.Refresh(); binding = null;
            }
        }

        protected virtual void OnEnable()
        {
            session = SharedGameSession.Ensure();
            session.State.Changed += StateChanged;
            session.RunReset += ResetVisibility;
            if (visualRoot == gameObject)
                Debug.LogError("ConditionalUIBinding.visualRoot must be a child, not its own service root.", this);
            Refresh();
        }
        protected virtual void OnDisable()
        {
            if (session != null) { session.State.Changed -= StateChanged; session.RunReset -= ResetVisibility; }
            hiddenOwners.Clear();
        }
        public IDisposable HideTemporarily()
        {
            int id = ++nextOwner; hiddenOwners.Add(id); Refresh(); return new HideLease(this, id);
        }
        private void StateChanged(string id) { if (id == stateId) Refresh(); }
        private void ResetVisibility() { hiddenOwners.Clear(); Refresh(); }
        public void Refresh()
        {
            if (session == null || visualRoot == null || visualRoot == gameObject) return;
            bool valid = session.State.TryGetBool(stateId, out bool value) && value == expectedValue;
            visualRoot.SetActive(valid && hiddenOwners.Count == 0);
        }
    }
}
