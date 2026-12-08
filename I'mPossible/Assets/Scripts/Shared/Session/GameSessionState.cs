using System;
using System.Collections.Generic;
using ImPossible.Shared.Capture;
using UnityEngine;

namespace ImPossible.Shared.Session
{
    /// <summary>In-memory, explicitly reset session flags shared across scenes.</summary>
    public static class GameSessionState
    {
        public const string S01TutorialDone = "FLAG_S01_TUTORIAL_DONE";
        public const string S06ReadMemo1 = "FLAG_S06_READ_MEMO_1";
        public const string BagEquipped = "FLAG_BAG_EQUIPPED";
        public const string Q1SawLogo = "FLAG_Q1_SAW_LOGO";
        public const string Q1TalkedLaundry = "FLAG_Q1_TALKED_LAUNDRY";
        public const string Q1TalkedConvenience = "FLAG_Q1_TALKED_CONVENIENCE";
        public const string Q1SawMailbox = "FLAG_Q1_SAW_MAILBOX";
        public const string Q1Complete = "FLAG_Q1_COMPLETE";

        private static readonly HashSet<string> declared = new HashSet<string>
        {
            S01TutorialDone, S06ReadMemo1, BagEquipped, Q1SawLogo, Q1TalkedLaundry,
            Q1TalkedConvenience, Q1SawMailbox, Q1Complete
        };
        private static readonly Dictionary<string, bool> flags = new Dictionary<string, bool>();
        public static int Generation { get; private set; } = 1;
        public static event Action<string, bool> FlagChanged;
        public static event Action<int> SessionReset;

        // Binding to an existing session never resets it.
        public static int Bind() => Generation;

        public static bool GetFlag(string id)
        {
            if (!Validate(id)) return false;
            return flags.TryGetValue(id, out bool value) && value;
        }

        public static bool SetFlag(string id, bool value)
        {
            if (!Validate(id)) return false;
            if (GetFlag(id) == value) return true;
            flags[id] = value;
            FlagChanged?.Invoke(id, value);
            return true;
        }

        public static void BeginNewGame()
        {
            Generation++;
            MemoryCaptureService.Clear();
            flags.Clear();
            SessionReset?.Invoke(Generation);
        }

        private static bool Validate(string id)
        {
            if (declared.Contains(id)) return true;
            Debug.LogError("GameSessionState: undeclared flag ID '" + id + "'.");
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetForPlaySession()
        {
            Generation = 1;
            FlagChanged = null;
            SessionReset = null;
            MemoryCaptureService.ClearForPlaySession();
            flags.Clear();
        }
    }
}
