using System;
using ImPossible.Shared.Dialogue;
using UnityEngine;
using UnityEngine.Events;

namespace ImPossible.Shared
{
    public sealed class SharedDialogueAdapter : MonoBehaviour
    {
        public DialogueSequencePlayer player;
        public SubtitlePresenter subtitles;
        public string channel = "dialogue";
        public UnityEvent<string> cue = new UnityEvent<string>();
        public event Action<string> Started, Completed, Interrupted;
        private int generation;
        private string currentId, owner;
        private SharedGameSession session;
        public bool IsPlaying => currentId != null;
        private void OnEnable() { session = SharedGameSession.Ensure(); session.RunResetting += CancelForReset; }
        private void OnDisable() { if (session != null) session.RunResetting -= CancelForReset; CancelForReset(); }
        public void Play(SharedDialogueDefinition definition)
        {
            CancelForReset();
            if (player == null || subtitles == null || definition == null || definition.lines == null || definition.lines.Length == 0)
            { Debug.LogError("Shared dialogue needs player, bound subtitles and a non-empty definition.", this); return; }
            currentId = definition.sequenceId; owner = "H1_" + GetInstanceID() + "_" + generation;
            int token = generation;
            Started?.Invoke(currentId);
            if (token != generation) return;
            player.Play(definition.lines, channel, owner,
                id => { if (token == generation) cue.Invoke(id); },
                () => Finish(token, false), () => Finish(token, true));
        }
        private void Finish(int token, bool interrupted)
        {
            if (token != generation || currentId == null) return;
            string id = currentId; currentId = null;
            if (interrupted) Interrupted?.Invoke(id); else Completed?.Invoke(id);
        }
        public void Interrupt(string reason)
        { if (currentId != null) { Debug.Log("Dialogue interrupt: " + currentId + " / " + reason, this); player.Cancel(); } }
        public void CancelForReset()
        {
            ++generation;
            if (player != null) player.Cancel();
            if (subtitles != null && owner != null) subtitles.ClearNow(channel, owner);
            currentId = owner = null;
        }
    }
}
