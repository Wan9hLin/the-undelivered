using System;
using System.Collections.Generic;
using ImPossible.Localization;
using ImPossible.Shared.Dialogue;

namespace ImPossible.Chapter3
{
    [Serializable]
    public sealed class Chapter3NoteEntry
    {
        public string id, cueId, subtitleKey, textKey;
    }

    /// <summary>Shared by the cost note, the home note and the final comparison.</summary>
    [Serializable]
    public sealed class Chapter3NoteDefinition
    {
        public string id, titleKey;
        public Chapter3NoteEntry[] entries = Array.Empty<Chapter3NoteEntry>();

        public DialogueLine[] CreateLines(float seconds)
        {
            var lines = new DialogueLine[entries.Length];
            for (int i = 0; i < lines.Length; i++) lines[i] = new DialogueLine
            { textKey = entries[i].subtitleKey, cueId = entries[i].cueId, displaySeconds = seconds, afterSeconds = .3f };
            return lines;
        }

        public static Chapter3NoteDefinition FerryCost()
        {
            var definition = new Chapter3NoteDefinition { id = "ferry-cost", titleKey = "ch3.note.go.title" };
            string[] ids = { "fare", "journey", "overnight", "work", "uncertainty" };
            definition.entries = new Chapter3NoteEntry[ids.Length];
            for (int i = 0; i < ids.Length; i++) definition.entries[i] = new Chapter3NoteEntry
            {
                id = ids[i], cueId = "go-" + ids[i], subtitleKey = "S08-GO-" + (i + 1).ToString("00"),
                textKey = "ch3.note.go." + ids[i]
            };
            return definition;
        }

        public static Chapter3NoteDefinition HomeConsequence()
        {
            var definition = new Chapter3NoteDefinition { id = "home-consequence", titleKey = "ch3.note.home.title" };
            string[] ids = { "work", "travel", "address", "week", "letter" };
            definition.entries = new Chapter3NoteEntry[ids.Length];
            for (int i = 0; i < ids.Length; i++) definition.entries[i] = new Chapter3NoteEntry
            {
                id = ids[i], cueId = "home-" + ids[i], subtitleKey = "S08-HOME-" + (i + 1).ToString("00"),
                textKey = "ch3.note.home." + ids[i]
            };
            return definition;
        }
    }

    /// <summary>Copies both stable localization keys and the text seen at completion; no mutable arrays escape.</summary>
    public sealed class Chapter3NoteSnapshot
    {
        public sealed class Entry
        {
            public string Id { get; }
            public string TextKey { get; }
            public string Text { get; }
            internal Entry(Chapter3NoteEntry entry)
            { Id = entry.id; TextKey = entry.textKey; Text = LocalizationManager.Get(entry.textKey); }
        }
        public int Generation { get; }
        public int SessionGeneration { get; }
        public string Id { get; }
        public string TitleKey { get; }
        public string Title { get; }
        public IReadOnlyList<Entry> Entries { get; }
        internal Chapter3NoteSnapshot(Chapter3NoteDefinition definition, int generation, int sessionGeneration)
        {
            Generation = generation; SessionGeneration = sessionGeneration; Id = definition.id; TitleKey = definition.titleKey;
            Title = LocalizationManager.Get(TitleKey);
            var entries = new Entry[definition.entries.Length];
            for (int i = 0; i < entries.Length; i++) entries[i] = new Entry(definition.entries[i]);
            Entries = Array.AsReadOnly(entries);
        }
    }
}
