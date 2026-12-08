using System;
using ImPossible.Shared.Dialogue;
using UnityEngine;

namespace ImPossible.Shared
{
    [CreateAssetMenu(menuName = "ImPossible/Shared/Dialogue Definition")]
    public sealed class SharedDialogueDefinition : ScriptableObject
    {
        public string sequenceId = "DLG_SEQUENCE";
        public DialogueLine[] lines = Array.Empty<DialogueLine>();
    }
}
