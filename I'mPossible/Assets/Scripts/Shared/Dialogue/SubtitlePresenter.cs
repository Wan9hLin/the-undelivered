using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ImPossible.Shared.Dialogue
{
    /// <summary>Explicit, independent text channels. Delayed clears cannot erase newer owners.</summary>
    public sealed class SubtitlePresenter : MonoBehaviour
    {
        private sealed class Channel
        {
            public TMP_Text View;
            public string Owner;
            public int Revision;
            public Coroutine PendingClear;
        }

        private readonly Dictionary<string, Channel> channels = new Dictionary<string, Channel>();

        public void Bind(string channel, TMP_Text view)
        {
            if (string.IsNullOrEmpty(channel) || view == null)
                throw new ArgumentException("A channel and TMP view are required.");
            ClearNow(channel);
            channels[channel] = new Channel { View = view };
        }

        public void Show(string channel, string owner, string text, float alpha = 1f)
        {
            Channel state = Require(channel);
            state.Revision++;
            if (state.PendingClear != null) StopCoroutine(state.PendingClear);
            state.PendingClear = null;
            state.Owner = owner;
            state.View.text = text ?? string.Empty;
            Color color = state.View.color;
            color.a = Mathf.Clamp01(alpha);
            state.View.color = color;
        }

        public void ClearAfter(string channel, string owner, float delay)
        {
            Channel state = Require(channel);
            if (state.Owner != owner) return;
            if (state.PendingClear != null) StopCoroutine(state.PendingClear);
            int revision = state.Revision;
            state.PendingClear = StartCoroutine(DelayedClear(channel, owner, revision, delay));
        }

        private IEnumerator DelayedClear(string channel, string owner, int revision, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (channels.TryGetValue(channel, out Channel state) &&
                state.Owner == owner && state.Revision == revision)
                ClearNow(channel);
        }

        public void ClearNow(string channel, string owner = null)
        {
            if (!channels.TryGetValue(channel, out Channel state) ||
                (owner != null && state.Owner != owner)) return;
            state.Revision++;
            if (state.PendingClear != null) StopCoroutine(state.PendingClear);
            state.PendingClear = null;
            state.Owner = null;
            if (state.View != null) state.View.text = string.Empty;
        }

        public void ClearAll()
        {
            foreach (string channel in new List<string>(channels.Keys)) ClearNow(channel);
        }

        private Channel Require(string channel)
        {
            if (!channels.TryGetValue(channel, out Channel state) || state.View == null)
                throw new InvalidOperationException("Subtitle channel is not bound: " + channel);
            return state;
        }

        private void OnDisable() { ClearAll(); }
    }
}
