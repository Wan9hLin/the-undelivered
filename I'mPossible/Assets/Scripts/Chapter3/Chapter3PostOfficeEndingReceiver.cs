using ImPossible.PostOffice.H5;
using ImPossible.Shared;
using UnityEngine;

namespace ImPossible.Chapter3
{
    /// <summary>Scene-owned subscription only. The short-lived transfer owns loading and the arrival cover.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-155)]
    public sealed class Chapter3PostOfficeEndingReceiver : MonoBehaviour
    {
        public Chapter3FinalChoice choice;
#if UNITY_EDITOR
        [Tooltip("Play-mode fault injection only: exercise the same recovery path as a rejected load without changing PostOffice assets.")]
        public bool rejectLoadInEditor;
#endif
        public int RequestCount { get; private set; }
        public string Diagnostic { get; private set; } = "";
        private Chapter3PostOfficeTransfer transfer;
        private bool subscribed;

        private void OnEnable() { if (choice != null) Bind(choice); }
        public void Bind(Chapter3FinalChoice source)
        {
            if (subscribed && choice == source) return;
            Unbind(); choice = source;
            if (!isActiveAndEnabled || choice == null) return;
            choice.EndingRequested += Receive;
            subscribed = true;
            if (choice.IsAwaitingEnding && choice.Committed != null) Receive(choice.Committed);
        }
        public static bool TryMapEnding(Chapter3FinalRoute route, out PostOfficeS10EndingVariant ending)
        {
            switch (route)
            {
                case Chapter3FinalRoute.FERRY: ending = PostOfficeS10EndingVariant.WorthDeliver; return true;
                case Chapter3FinalRoute.HOME: ending = PostOfficeS10EndingVariant.Later; return true;
                default: ending = default; return false;
            }
        }
        private void Receive(Chapter3FinalChoice.Submission request)
        {
            if (!isActiveAndEnabled || transfer != null || Chapter3PostOfficeTransfer.Active != null ||
                choice == null || !choice.IsCurrent(request) || !choice.IsAwaitingEnding ||
                !TryMapEnding(request.Route, out var ending)) return;
            var notes = choice.notes;
            if (notes == null || notes.chapter == null || notes.chapter.IsPaused || Time.timeScale <= 0f) return;
            transfer = Chapter3PostOfficeTransfer.Begin(choice, request, ending);
            if (transfer == null) { Diagnostic = "The current ending presentation could not be claimed."; return; }
#if UNITY_EDITOR
            transfer.RejectLoadInEditor = rejectLoadInEditor;
#endif
            RequestCount++;
            Diagnostic = "PostOffice handoff prepared: " + ending + "; session=" + request.SessionGeneration;
        }
        private void Unbind()
        {
            if (subscribed && choice != null) choice.EndingRequested -= Receive;
            subscribed = false;
            // Before the irreversible API call a disabled source cancels the transfer. Once accepted,
            // normal source unload must leave the separate arrival cover alive until S10 has started.
            if (transfer != null) transfer.CancelBeforeLoad();
            transfer = null;
        }
        private void OnDisable() => Unbind();
    }
}
