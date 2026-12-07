using System;
using System.Collections.Generic;

namespace ImPossible.PostOffice.S1
{
    public enum MailCategory { Deliver, Hold, Return, Close }
    public enum MailActionResult { Accepted, NotReady, NeedsInspection, NeedsStamp, WrongCategory, AlreadyProcessed }

    [Serializable]
    public sealed class LetterDefinition
    {
        public string id;
        public string front;
        public string back;
        public string archive;
        public MailCategory category;
    }

    /// <summary>Complete all five selected letters before the three automatic presentation letters.</summary>
    public sealed class S1RunState
    {
        private readonly LetterDefinition[] letters;
        private readonly HashSet<string> processed = new HashSet<string>();
        private readonly HashSet<string> viewedBackLetters = new HashSet<string>();
        private readonly HashSet<string> viewedArchiveLetters = new HashSet<string>();
        public const int AuthoredCount = 5;
        public const int AutomaticCount = 3;
        public int CompletedCount { get; private set; }
        public int TotalCount => letters.Length;
        public int RemainingCount => IsAutomaticPhase ? AutomaticCount - AutomaticCompletedCount : AuthoredCount - CompletedCount;
        public int CurrentLetterIndex => IsAutomaticPhase ? AuthoredCount + AutomaticCompletedCount : CompletedCount;
        public LetterDefinition CurrentLetter => CurrentLetterIndex < TotalCount &&
            (IsAutomaticPhase || CompletedCount < AuthoredCount) ? letters[CurrentLetterIndex] : null;
        public bool IsHoldingLetter { get; private set; }
        public bool ViewedFront { get; private set; }
        public bool ViewedBack => CurrentLetter != null && viewedBackLetters.Contains(CurrentLetter.id);
        public bool ViewedArchive => CurrentLetter != null && viewedArchiveLetters.Contains(CurrentLetter.id);
        public MailCategory? SelectedStamp { get; private set; }
        public bool IsStamped { get; private set; }
        public bool IsAutomaticPhase { get; private set; }
        public int AutomaticCompletedCount { get; private set; }
        public bool TutorialComplete => CompletedCount >= AuthoredCount;
        public bool IsFinished => IsAutomaticPhase && AutomaticCompletedCount == AutomaticCount;

        public S1RunState(IReadOnlyList<LetterDefinition> definitions)
        {
            if (definitions == null || definitions.Count != AuthoredCount + AutomaticCount)
                throw new ArgumentException("S1 needs five selected manual and three automatic letters.", nameof(definitions));
            var ids = new HashSet<string>();
            letters = new LetterDefinition[definitions.Count];
            for (int i = 0; i < definitions.Count; i++)
            {
                var letter = definitions[i];
                if (letter == null || string.IsNullOrWhiteSpace(letter.id) || !ids.Add(letter.id))
                    throw new ArgumentException("Letters need unique, non-empty IDs.", nameof(definitions));
                letters[i] = letter;
            }
        }

        public bool PickLetter()
        {
            if (IsAutomaticPhase || CurrentLetter == null || IsStamped || SelectedStamp.HasValue) return false;
            IsHoldingLetter = true;
            ViewedFront = true;
            return true;
        }
        public void ViewBack()
        {
            if (IsHoldingLetter && CurrentLetter != null) viewedBackLetters.Add(CurrentLetter.id);
        }
        public void ViewArchive()
        {
            if (IsHoldingLetter && CurrentLetter != null) viewedArchiveLetters.Add(CurrentLetter.id);
        }
        public void CancelLetter()
        {
            IsHoldingLetter = false;
            ViewedFront = false;
            SelectedStamp = null;
            IsStamped = false;
        }
        public void ClearStampSelection() { SelectedStamp = null; }
        public MailActionResult SelectStamp(MailCategory category)
        {
            if (!IsHoldingLetter || IsAutomaticPhase || CurrentLetter == null) return MailActionResult.NotReady;
            if (IsStamped) return MailActionResult.AlreadyProcessed;
            if (category != CurrentLetter.category)
            {
                ClearStampSelection();
                return MailActionResult.WrongCategory;
            }
            if (!ViewedFront) return MailActionResult.NeedsInspection;
            SelectedStamp = category;
            return MailActionResult.Accepted;
        }
        public MailActionResult ImprintSelectedStamp()
        {
            if (!IsHoldingLetter || IsAutomaticPhase || CurrentLetter == null || !SelectedStamp.HasValue)
                return MailActionResult.NotReady;
            if (IsStamped) return MailActionResult.AlreadyProcessed;
            IsStamped = true;
            SelectedStamp = null;
            return MailActionResult.Accepted;
        }
        public MailActionResult PlaceInBasket(MailCategory basket)
        {
            if (CurrentLetter == null) return MailActionResult.AlreadyProcessed;
            if (IsAutomaticPhase || !IsHoldingLetter) return MailActionResult.NotReady;
            if (!ViewedFront) return MailActionResult.NeedsInspection;
            if (!IsStamped) return MailActionResult.NeedsStamp;
            if (basket != CurrentLetter.category) return MailActionResult.WrongCategory;
            if (!processed.Add(CurrentLetter.id)) return MailActionResult.AlreadyProcessed;
            CompletedCount++;
            CancelLetter();
            return MailActionResult.Accepted;
        }
        public void StartAutomaticPhase()
        {
            if (IsAutomaticPhase || !TutorialComplete) return;
            IsAutomaticPhase = true;
            CancelLetter();
        }
        public bool CompleteAutomatically()
        {
            if (!IsAutomaticPhase || CurrentLetter == null || !processed.Add(CurrentLetter.id)) return false;
            AutomaticCompletedCount++;
            CancelLetter();
            return true;
        }
    }

    public static class S1SessionMemory
    {
        public static S1RunState Current { get; private set; }
        public static S1RunState NewGame(IReadOnlyList<LetterDefinition> letters)
        {
            Current = new S1RunState(letters);
            return Current;
        }
    }
}
