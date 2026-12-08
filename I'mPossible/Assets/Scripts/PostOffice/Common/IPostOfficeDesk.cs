using System;
using ImPossible.PostOffice.S1;

namespace ImPossible.PostOffice.Common
{
    /// <summary>Desk decisions are phase-local; the host owns the one set of physical actions.</summary>
    public interface IPostOfficeMailSession
    {
        LetterDefinition CurrentLetter { get; }
        bool IsHoldingLetter { get; }
        bool ViewedBack { get; }
        bool ViewedArchive { get; }
        bool IsStamped { get; }
        MailCategory? SelectedStamp { get; }
        bool PickLetter();
        void ViewBack();
        void ViewArchive();
        void ClearStampSelection();
        MailActionResult SelectStamp(MailCategory category);
        MailActionResult ImprintSelectedStamp();
        MailActionResult PlaceInBasket(MailCategory category);
    }

    public interface IPostOfficeDesk
    {
        PostOfficeMailReadMemory ReadMemory { get; }
        bool HasExternalDeskSession { get; }
        bool BeginManualDesk(PostOfficeMailDeck deck);
        bool BeginAutomaticDesk(PostOfficeAutomaticWork work, Action onCompleted = null);
        bool TryInspectDeskLetter();
        bool TryReturnDeskLetter();
        bool TrySelectDeskStamp(MailCategory category);
        bool TryImprintDeskLetter();
        bool TryDropDeskLetter(MailCategory category);
        void CancelDeskSession();
        event Action DeskWorkCompleted;
        event Action DeskWorkCancelled;
    }

    /// <summary>No second S01 rules implementation: all decisions delegate to the existing run.</summary>
    public sealed class S1DeskMailSession : IPostOfficeMailSession
    {
        private readonly S1RunState run;
        public S1DeskMailSession(S1RunState run) { this.run = run ?? throw new ArgumentNullException(nameof(run)); }
        public LetterDefinition CurrentLetter => run.CurrentLetter;
        public bool IsHoldingLetter => run.IsHoldingLetter;
        public bool ViewedBack => run.ViewedBack;
        public bool ViewedArchive => run.ViewedArchive;
        public bool IsStamped => run.IsStamped;
        public MailCategory? SelectedStamp => run.SelectedStamp;
        public bool PickLetter() => run.PickLetter();
        public void ViewBack() => run.ViewBack();
        public void ViewArchive() => run.ViewArchive();
        public void ClearStampSelection() => run.ClearStampSelection();
        public MailActionResult SelectStamp(MailCategory category) => run.SelectStamp(category);
        public MailActionResult ImprintSelectedStamp() => run.ImprintSelectedStamp();
        public MailActionResult PlaceInBasket(MailCategory category) => run.PlaceInBasket(category);
    }
}
