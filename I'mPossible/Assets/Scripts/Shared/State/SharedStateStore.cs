using System;
using System.Collections.Generic;
using ImPossible.Shared.Session;

namespace ImPossible.Shared
{
    public enum SharedStateKind { Bool, Integer, Route, Chapter3Choice }
    public enum Chapter3FinalRoute { UNSET, FERRY, HOME }

    public sealed class SharedStateDefinition
    {
        public readonly string Id;
        public readonly SharedStateKind Kind;
        public readonly bool Statistical;
        public SharedStateDefinition(string id, SharedStateKind kind, bool statistical = false)
        { Id = id; Kind = kind; Statistical = statistical; }
    }

    /// <summary>Canonical story keys; this store never decides story progression.</summary>
    public sealed class SharedStateStore : IDisposable
    {
        public const string TutorialDone = "FLAG_S01_TUTORIAL_DONE";
        public const string MailboxSeen = "FLAG_Q1_SAW_MAILBOX";
        public const string BlueHouseChecked = "FLAG_S08_BLUE_HOUSE_CHECKED";
        public const string IslandClueHeard = "FLAG_S08_ISLAND_CLUE_HEARD";
        public const string FinalChoice = "S08_FINAL_CHOICE";
        private readonly Dictionary<string, SharedStateDefinition> definitions = new Dictionary<string, SharedStateDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.Ordinal);
        private int finalChoiceChapterGeneration = -1, finalChoiceSessionGeneration = -1;
        private static readonly HashSet<string> existingFlags = new HashSet<string>(StringComparer.Ordinal)
        {
            GameSessionState.S01TutorialDone, GameSessionState.S06ReadMemo1, GameSessionState.BagEquipped,
            GameSessionState.Q1SawLogo, GameSessionState.Q1TalkedLaundry, GameSessionState.Q1TalkedConvenience,
            GameSessionState.Q1SawMailbox, GameSessionState.Q1Complete
        };
        public event Action<string> Changed;
        public event Action<string> Diagnostic;
        public IEnumerable<SharedStateDefinition> Definitions => definitions.Values;

        public SharedStateStore()
        {
            AddBool(TutorialDone);
            AddBool(BlueHouseChecked); AddBool(IslandClueHeard);
            AddBool("FLAG_S02_FOLLOWED", true);
            foreach (var day in new[] { "TUE", "WED", "THU", "FRI" }) AddBool("FLAG_S04_SAW_" + day, true);
            AddBool("FLAG_S04_HEARD_VOICEMAIL", true);
            for (int i = 1; i <= 3; i++) AddBool("FLAG_S06_READ_MEMO_" + i);
            AddBool("FLAG_BAG_EQUIPPED"); AddBool(MailboxSeen); AddBool("FLAG_Q1_COMPLETE");
            AddBool(GameSessionState.Q1SawLogo, true); AddBool(GameSessionState.Q1TalkedLaundry, true);
            AddBool(GameSessionState.Q1TalkedConvenience);
            AddBool("FLAG_Q2_SAW_STAMP", true); AddBool("FLAG_Q2_STAYED"); AddBool("FLAG_Q2_COMPLETE");
            AddBool("FLAG_Q3_COMPLETE"); AddBool("FLAG_BAG_HAS_MARIN_LETTER");
            AddBool("FLAG_ROSE_BADGE_COMPLETE"); AddBool("FLAG_ROSE_BADGE_MEMO_READ");
            AddBool("FLAG_DISTRICT_LETTERS_ISSUED"); AddBool("FLAG_Q2_BRANCH_SETTLED");
            AddBool("FLAG_Q3_LETTER_RETURNED"); AddBool("FLAG_Q3_DOOR_SETTLED");
            AddBool("FLAG_DISTRICT_EXIT_NOTIFIED"); AddBool("FLAG_Q3_REREAD_MEMO", true);
            AddBool("FLAG_Q2_BRANCH_CHOSEN");
            AddBool("FLAG_Q2_TELEPHONE_CUED", true); AddBool("FLAG_Q3_GAP_LINE_STARTED");
            for (int i = 1; i <= 3; i++) AddBool("FLAG_S08_BEAT" + i);
            AddBool("FLAG_S08_GRABBED", true);
            definitions.Add("S08_MISSED_BEAT", new SharedStateDefinition("S08_MISSED_BEAT", SharedStateKind.Integer));
            definitions.Add("FLAG_S08_PATH", new SharedStateDefinition("FLAG_S08_PATH", SharedStateKind.Route, true));
            definitions.Add(FinalChoice, new SharedStateDefinition(FinalChoice, SharedStateKind.Chapter3Choice));
            AddBool("FLAG_S10_FIFTH_BASKET", true); AddBool("FLAG_S10_CHAIR_TURNED");
            Reset();
            GameSessionState.FlagChanged += ExistingFlagChanged;
        }

        private void AddBool(string id, bool statistical = false) => definitions.Add(id, new SharedStateDefinition(id, SharedStateKind.Bool, statistical));
        // Legacy FLAG_S08_PATH / A / B never initializes this chapter-owned choice.
        public Chapter3FinalRoute FinalRoute => (Chapter3FinalRoute)values[FinalChoice];
        public void BeginChapter3FinalChoice(int chapterGeneration, int sessionGeneration)
        {
            if (finalChoiceChapterGeneration == chapterGeneration && finalChoiceSessionGeneration == sessionGeneration) return;
            finalChoiceChapterGeneration = chapterGeneration; finalChoiceSessionGeneration = sessionGeneration;
            ResetChapter3FinalChoice();
        }
        public bool TryCommitFinalChoice(Chapter3FinalRoute route)
        {
            if (route != Chapter3FinalRoute.FERRY && route != Chapter3FinalRoute.HOME ||
                FinalRoute != Chapter3FinalRoute.UNSET) return false;
            return Set(FinalChoice, SharedStateKind.Chapter3Choice, route);
        }
        public void ResetChapter3FinalChoice() => Set(FinalChoice, SharedStateKind.Chapter3Choice, Chapter3FinalRoute.UNSET);
        public bool TryGetBool(string id, out bool value) { value = false; if (!Check(id, SharedStateKind.Bool)) return false; value = existingFlags.Contains(id) ? GameSessionState.GetFlag(id) : (bool)values[id]; return true; }
        public bool TryGetInteger(string id, out int value) { value = 0; if (!Check(id, SharedStateKind.Integer)) return false; value = (int)values[id]; return true; }
        public bool TryGetRoute(string id, out string value) { value = ""; if (!Check(id, SharedStateKind.Route)) return false; value = (string)values[id]; return true; }
        public bool TrySetBool(string id, bool value) => Set(id, SharedStateKind.Bool, value);
        public bool TrySetInteger(string id, int value) => value >= 0 && value <= 3 ? Set(id, SharedStateKind.Integer, value) : Fail(id + " requires an integer from 0 to 3.");
        public bool TrySetRoute(string id, string value) => value == "A" || value == "B" ? Set(id, SharedStateKind.Route, value) : Fail(id + " requires route A or B.");
        private bool Check(string id, SharedStateKind kind) => id != null && definitions.TryGetValue(id, out var definition) && definition.Kind == kind || Fail("Unknown state ID or incompatible type: " + id + " (" + kind + ").");
        private bool Fail(string message) { Diagnostic?.Invoke(message); return false; }
        private bool Set(string id, SharedStateKind kind, object value)
        {
            if (!Check(id, kind)) return false;
            if (existingFlags.Contains(id)) return GameSessionState.SetFlag(id, (bool)value);
            if (Equals(values[id], value)) return true;
            values[id] = value; Changed?.Invoke(id); return true;
        }
        public void Reset()
        {
            finalChoiceChapterGeneration = finalChoiceSessionGeneration = -1;
            foreach (var definition in definitions.Values)
                if (!existingFlags.Contains(definition.Id))
                    values[definition.Id] = definition.Kind == SharedStateKind.Bool ? (object)false :
                        definition.Kind == SharedStateKind.Integer ? (object)0 :
                        definition.Kind == SharedStateKind.Chapter3Choice ? (object)Chapter3FinalRoute.UNSET : "";
        }
        private void ExistingFlagChanged(string id, bool value) => Changed?.Invoke(id);
        public void Dispose() => GameSessionState.FlagChanged -= ExistingFlagChanged;
    }
}
