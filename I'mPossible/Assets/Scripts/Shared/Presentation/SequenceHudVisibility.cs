using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImPossible.Shared
{
    internal static class SequenceHudVisibility
    {
        private sealed class State
        {
            public int owners;
            public float alpha;
            public bool interactable, raycasts;
        }
        private sealed class Lease : IDisposable
        {
            private CanvasGroup group;
            public Lease(CanvasGroup group) { this.group = group; }
            public void Dispose()
            {
                if (ReferenceEquals(group, null)) return;
                if (states.TryGetValue(group, out var state) && --state.owners == 0)
                {
                    if (group != null) { group.alpha = state.alpha; group.interactable = state.interactable; group.blocksRaycasts = state.raycasts; }
                    states.Remove(group);
                }
                group = null;
            }
        }
        private static readonly Dictionary<CanvasGroup, State> states = new Dictionary<CanvasGroup, State>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => states.Clear();
        public static IDisposable Hide(CanvasGroup group)
        {
            if (!states.TryGetValue(group, out var state))
            { state = new State { alpha = group.alpha, interactable = group.interactable, raycasts = group.blocksRaycasts }; states.Add(group, state); }
            state.owners++;
            group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
            return new Lease(group);
        }
    }
}
