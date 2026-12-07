using System;
using ImPossible.PostOffice.S1;

namespace ImPossible.PostOffice.Common
{
    /// <summary>Finite H3 mail consumption. Does not reference or write S1RunState counters.</summary>
    public sealed class PostOfficeMailDeck : IPostOfficeMailSession
    {
        private readonly LetterDefinition[] authored;
        private readonly int[] order;
        private readonly PostOfficeMailReadMemory memory;
        private readonly bool automatic;
        private readonly bool unstampedTransfer;
        public int CompletedCount { get; private set; }
        public int TotalCount => order.Length;
        public bool IsFinished => CompletedCount >= TotalCount;
        public int CurrentAuthoredIndex => IsFinished ? -1 : order[CompletedCount];
        public LetterDefinition CurrentLetter => IsFinished ? null : authored[CurrentAuthoredIndex];
        public bool IsHoldingLetter { get; private set; }
        public bool ViewedBack => CurrentLetter != null && memory.HasBack(CurrentLetter.id);
        public bool ViewedArchive => CurrentLetter != null && memory.HasArchive(CurrentLetter.id);
        public bool IsStamped { get; private set; }
        public MailCategory? SelectedStamp { get; private set; }
        public bool IsAutomatic => automatic;
        public bool IsUnstampedTransfer => unstampedTransfer;
        public PostOfficeMailReadMemory ReadMemory => memory;
        public int GetAuthoredIndexAt(int position) => order[position];

        private PostOfficeMailDeck(LetterDefinition[] definitions, int[] indices,
            PostOfficeMailReadMemory readMemory, bool isAutomatic, bool isUnstampedTransfer = false)
        {
            ValidateAuthored(definitions);
            authored = new LetterDefinition[definitions.Length];
            for (int i = 0; i < authored.Length; i++) authored[i] = Copy(definitions[i]);
            order = (int[])indices.Clone();
            memory = readMemory ?? throw new ArgumentNullException(nameof(readMemory));
            automatic = isAutomatic;
            unstampedTransfer = isUnstampedTransfer;
        }

        public static PostOfficeMailDeck CreateWeek(LetterDefinition[] definitions,
            PostOfficeMailReadMemory readMemory, Random random = null)
        {
            ValidateAuthored(definitions);
            var indices = new int[definitions.Length];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            // The blue-house letter belongs to S01, not this later manual work montage.
            // Keep authored indices intact for the existing model / atlas bindings.
            indices = Array.FindAll(indices, index => definitions[index].id != "S1-L01");
            random = random ?? new Random();
            for (int i = indices.Length - 1; i > 0; i--)
            { int j = random.Next(i + 1); int temp = indices[i]; indices[i] = indices[j]; indices[j] = temp; }
            return new PostOfficeMailDeck(definitions, indices, readMemory, false);
        }

        public static PostOfficeMailDeck CreateAutomatic(LetterDefinition[] definitions,
            PostOfficeMailReadMemory readMemory, PostOfficeAutomaticWork work)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            work.Validate();
            return new PostOfficeMailDeck(definitions, work.authoredIndices, readMemory, true,
                work.mode == PostOfficeAutomaticMode.S10UnstampedTransfer);
        }

        /// <summary>Fresh daily work, retaining author bindings and this run's read memory.</summary>
        public PostOfficeMailDeck CreateNextWorkday(Random random = null)
        {
            if (automatic) throw new InvalidOperationException("Automatic mail has no manual workday.");
            var next = CreateWeek(authored, memory, random);
            bool sameOrder = next.order.Length == order.Length;
            for (int i = 0; sameOrder && i < order.Length; i++)
                sameOrder = next.order[i] == order[i];
            if (sameOrder && next.order.Length > 1)
            {
                int first = next.order[0];
                next.order[0] = next.order[1]; next.order[1] = first;
            }
            return next;
        }

        public static void ValidateAuthored(LetterDefinition[] definitions)
        {
            S1PrototypeContent.ValidateAuthoredLetters(definitions);
        }

        public bool MatchesAuthored(LetterDefinition[] definitions)
        {
            if (definitions == null || definitions.Length != authored.Length) return false;
            for (int i = 0; i < authored.Length; i++)
            {
                var a = authored[i]; var b = definitions[i];
                if (b == null || a.id != b.id || a.category != b.category || a.front != b.front ||
                    a.back != b.back || a.archive != b.archive) return false;
            }
            return true;
        }

        public bool PickLetter()
        {
            if (automatic || IsFinished || IsStamped || SelectedStamp.HasValue) return false;
            IsHoldingLetter = true;
            return true;
        }
        public void ViewBack() { if (IsHoldingLetter && !automatic) memory.MarkBack(CurrentLetter.id); }
        public void ViewArchive() { if (IsHoldingLetter && !automatic) memory.MarkArchive(CurrentLetter.id); }
        public void ClearStampSelection() => SelectedStamp = null;
        public MailActionResult SelectStamp(MailCategory category)
        {
            if (automatic || IsFinished || !IsHoldingLetter) return MailActionResult.NotReady;
            if (IsStamped) return MailActionResult.AlreadyProcessed;
            if (category != CurrentLetter.category) { SelectedStamp = null; return MailActionResult.WrongCategory; }
            SelectedStamp = category;
            return MailActionResult.Accepted;
        }
        public MailActionResult ImprintSelectedStamp()
        {
            if (automatic || IsFinished || !IsHoldingLetter || !SelectedStamp.HasValue) return MailActionResult.NotReady;
            if (IsStamped) return MailActionResult.AlreadyProcessed;
            if (SelectedStamp.Value != CurrentLetter.category) return MailActionResult.WrongCategory;
            IsStamped = true;
            SelectedStamp = null;
            return MailActionResult.Accepted;
        }
        public MailActionResult PlaceInBasket(MailCategory category)
        {
            if (automatic || IsFinished || !IsHoldingLetter) return MailActionResult.NotReady;
            if (!IsStamped) return MailActionResult.NeedsStamp;
            if (category != CurrentLetter.category) return MailActionResult.WrongCategory;
            Advance();
            return MailActionResult.Accepted;
        }
        public bool ImprintAutomatically()
        {
            if (!automatic || unstampedTransfer || IsFinished || IsStamped) return false;
            IsStamped = true;
            return true;
        }
        public bool CompleteAutomatically()
        {
            if (!automatic || IsFinished || !IsStamped) return false;
            Advance();
            return true;
        }
        /// <summary>Only the explicit S10 transfer may arrive without ever becoming stamped.</summary>
        public bool CompleteUnstampedTransfer()
        {
            if (!automatic || !unstampedTransfer || IsFinished || IsStamped) return false;
            Advance();
            return true;
        }
        private void Advance()
        { ++CompletedCount; IsHoldingLetter = false; IsStamped = false; SelectedStamp = null; }
        private static LetterDefinition Copy(LetterDefinition source) => new LetterDefinition
        { id = source.id, front = source.front, back = source.back, archive = source.archive, category = source.category };
    }
}
