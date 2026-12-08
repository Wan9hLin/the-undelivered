using ImPossible.Shared;
using ImPossible.Shared.Session;

namespace ImPossible.CompactDistrict
{
    // Values 2/3 are retained legacy identities, never current player quest numbers.
    public enum DeliveryTaskId { Q1 = 1, Q2 = 2, Q3 = 3, RoseBadge = 4 }

    public static class DistrictDeliveryCatalog
    {
        private static readonly System.Collections.ObjectModel.ReadOnlyCollection<DeliveryTaskId> active =
            System.Array.AsReadOnly(new[] { DeliveryTaskId.Q1, DeliveryTaskId.RoseBadge });
        public static System.Collections.Generic.IReadOnlyList<DeliveryTaskId> Active => active;
        public static bool IsActive(DeliveryTaskId id) => id == DeliveryTaskId.Q1 || id == DeliveryTaskId.RoseBadge;
        public static int DisplayNumber(DeliveryTaskId id) => id == DeliveryTaskId.Q1 ? 1 : id == DeliveryTaskId.RoseBadge ? 2 : 0;
        public static string ContentPrefix(DeliveryTaskId id) => id == DeliveryTaskId.Q1 ? "district.letter.1" :
            id == DeliveryTaskId.RoseBadge ? "district.letter.rose" : null;
        public static string NoteKey(DeliveryTaskId id) => id == DeliveryTaskId.Q1 ? "OST_Q1_MEMO" :
            id == DeliveryTaskId.RoseBadge ? "OST_ROSE_BADGE_MEMO" : null;
        public static DeliveryTaskId FromDisplayNumber(int number) => number == 1 ? DeliveryTaskId.Q1 :
            number == 2 ? DeliveryTaskId.RoseBadge : (DeliveryTaskId)0;
    }
    public enum DeliveryStatus { Pending, Delivered, AwaitingReturn, NotDelivered }

    /// <summary>One QID contract over the existing session, never a second inventory.</summary>
    public static class DistrictDeliverySession
    {
        public const string RoseBadgeComplete = "FLAG_ROSE_BADGE_COMPLETE";
        public const string RoseBadgeMemoRead = "FLAG_ROSE_BADGE_MEMO_READ";
        public const string LettersIssued = "FLAG_DISTRICT_LETTERS_ISSUED";
        public const string Q2Complete = "FLAG_Q2_COMPLETE";
        public const string Q2Stayed = "FLAG_Q2_STAYED";
        public const string Q2BranchSettled = "FLAG_Q2_BRANCH_SETTLED";
        public const string Q3Complete = "FLAG_Q3_COMPLETE";
        public const string MarinLetterInBag = "FLAG_BAG_HAS_MARIN_LETTER";
        public const string Q3LetterReturned = "FLAG_Q3_LETTER_RETURNED";
        public const string Q3DoorSettled = "FLAG_Q3_DOOR_SETTLED";
        public static SharedStateStore State => SharedGameSession.Ensure().State;
        public static bool Get(string key) => State.TryGetBool(key, out bool value) && value;
        public static void Set(string key, bool value) => State.TrySetBool(key, value);
        public static bool BagEquipped => GameSessionState.GetFlag(GameSessionState.BagEquipped);

        public static void InitializeCarriedLetters()
        {
            if (!BagEquipped || Get(LettersIssued)) return;
            Set(LettersIssued, true);
            // Only the two active letters are issued. Legacy Marin ownership stays false.
        }

        /// <summary>S06 calls this after the physical bag handoff, without starting a new run.</summary>
        public static void EnterFromS06()
        {
            GameSessionState.Bind();
            GameSessionState.SetFlag(GameSessionState.BagEquipped, true);
            InitializeCarriedLetters();
            SharedGameSession.Ensure().EnterSegment("CompactDistrict", "Deliveries");
        }

        public static DeliveryStatus Status(DeliveryTaskId id)
        {
            if (id == DeliveryTaskId.Q1)
                return GameSessionState.GetFlag(GameSessionState.Q1Complete) ? DeliveryStatus.Delivered : DeliveryStatus.Pending;
            if (id == DeliveryTaskId.RoseBadge) return Get(RoseBadgeComplete) ? DeliveryStatus.Delivered : DeliveryStatus.Pending;
            if (id == DeliveryTaskId.Q2) return Get(Q2Complete) ? DeliveryStatus.Delivered : DeliveryStatus.Pending;
            if (id != DeliveryTaskId.Q3) return DeliveryStatus.Pending;
            if (!Get(Q3Complete)) return DeliveryStatus.Pending;
            return Get(Q3LetterReturned) ? DeliveryStatus.NotDelivered : DeliveryStatus.AwaitingReturn;
        }

        public static bool CanInspect(DeliveryTaskId id) => DistrictDeliveryCatalog.IsActive(id) && Status(id) != DeliveryStatus.Delivered;
        public static bool IsArchiveCopy(DeliveryTaskId id) => DistrictDeliveryCatalog.IsActive(id) && Status(id) == DeliveryStatus.Delivered;
        public static bool ReadyForS07 => BagEquipped &&
            GameSessionState.GetFlag(GameSessionState.Q1Complete) && Get(RoseBadgeComplete);
    }
}
