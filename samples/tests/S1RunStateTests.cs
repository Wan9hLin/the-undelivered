using System;
using System.Linq;
using ImPossible.PostOffice.Common;
using ImPossible.PostOffice.S1;
using NUnit.Framework;

public sealed class S1RunStateTests
{
    private static LetterDefinition[] NewSession()
        => S1PrototypeContent.CreateSessionLetters(S1PrototypeContent.CreateLetters());

    private static S1RunState NewState() => new S1RunState(NewSession());

    private static MailActionResult CompleteCurrent(S1RunState state, MailCategory category)
    {
        Assert.IsTrue(state.PickLetter());
        Assert.AreEqual(MailActionResult.Accepted, state.SelectStamp(category));
        Assert.IsFalse(state.IsStamped);
        Assert.AreEqual(MailActionResult.NeedsStamp, state.PlaceInBasket(category));
        Assert.AreEqual(MailActionResult.Accepted, state.ImprintSelectedStamp());
        return state.PlaceInBasket(category);
    }

    [Test]
    public void SelectionImprintAndWrongBasketStayDistinct()
    {
        var state = NewState();
        foreach (MailCategory category in Enum.GetValues(typeof(MailCategory)))
            Assert.AreEqual(MailActionResult.NotReady, state.SelectStamp(category));
        Assert.IsNull(state.SelectedStamp);
        Assert.IsTrue(state.PickLetter());
        Assert.IsTrue(state.ViewedFront);
        Assert.IsFalse(state.ViewedBack);
        Assert.IsFalse(state.ViewedArchive);
        Assert.AreEqual(MailActionResult.Accepted, state.SelectStamp(MailCategory.Close));
        Assert.AreEqual(MailCategory.Close, state.SelectedStamp);
        Assert.IsFalse(state.PickLetter());
        Assert.AreEqual(MailActionResult.WrongCategory, state.SelectStamp(MailCategory.Deliver));
        Assert.IsNull(state.SelectedStamp);
        Assert.IsFalse(state.IsStamped);
        Assert.AreEqual(MailActionResult.Accepted, state.SelectStamp(MailCategory.Close));
        Assert.AreEqual(MailActionResult.Accepted, state.ImprintSelectedStamp());
        Assert.IsNull(state.SelectedStamp);
        Assert.IsTrue(state.IsStamped);
        Assert.AreEqual(MailActionResult.WrongCategory, state.PlaceInBasket(MailCategory.Return));
        Assert.AreEqual(0, state.CompletedCount);
        Assert.AreEqual(MailActionResult.Accepted, state.PlaceInBasket(MailCategory.Close));
        Assert.AreEqual(1, state.CompletedCount);
        Assert.IsFalse(state.IsHoldingLetter);
        Assert.IsFalse(state.ViewedFront);
        foreach (MailCategory category in Enum.GetValues(typeof(MailCategory)))
            Assert.AreEqual(MailActionResult.NotReady, state.SelectStamp(category));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SharedWeekRequiresOpeningEachLetterWithoutRequiringFlips(bool readInEarlierSession)
    {
        var letters = S1PrototypeContent.CreateLetters();
        var memory = new PostOfficeMailReadMemory();
        if (readInEarlierSession)
            foreach (var letter in letters)
            {
                memory.MarkBack(letter.id);
                memory.MarkArchive(letter.id);
            }
        var deck = PostOfficeMailDeck.CreateWeek(letters, memory, new Random(7));
        for (int i = 0; i < deck.TotalCount; i++)
        {
            Assert.IsFalse(deck.IsHoldingLetter);
            foreach (MailCategory category in Enum.GetValues(typeof(MailCategory)))
                Assert.AreEqual(MailActionResult.NotReady, deck.SelectStamp(category));
            Assert.IsNull(deck.SelectedStamp);
            Assert.IsTrue(deck.PickLetter());
            Assert.AreEqual(readInEarlierSession, deck.ViewedBack);
            Assert.AreEqual(readInEarlierSession, deck.ViewedArchive);
            var correct = deck.CurrentLetter.category;
            Assert.AreEqual(MailActionResult.Accepted, deck.SelectStamp(correct));
            Assert.AreEqual(MailActionResult.NeedsStamp, deck.PlaceInBasket(correct));
            Assert.AreEqual(MailActionResult.Accepted, deck.ImprintSelectedStamp());
            Assert.AreEqual(MailActionResult.Accepted, deck.PlaceInBasket(correct));
        }
        Assert.IsTrue(deck.IsFinished);
    }

    [TestCase(0)]
    [TestCase(7)]
    [TestCase(42)]
    public void WeekExcludesBlueHouseOnlyFromManualWork(int seed)
    {
        var letters = S1PrototypeContent.CreateLetters();
        var originalText = string.Join("\n", letters.Select(l => l.id + "|" + l.front + "|" + l.back + "|" + l.archive));
        var memory = new PostOfficeMailReadMemory();
        var deck = PostOfficeMailDeck.CreateWeek(letters, memory, new Random(seed));
        Assert.AreEqual(4, deck.TotalCount);
        var seen = new string[deck.TotalCount];
        for (int i = 0; i < seen.Length; i++)
        {
            var current = deck.CurrentLetter;
            var authored = letters[deck.CurrentAuthoredIndex];
            seen[i] = current.id;
            Assert.AreNotEqual("S1-L01", current.id);
            Assert.AreEqual(authored.id, current.id);
            Assert.AreEqual(authored.category, current.category);
            Assert.AreEqual(authored.front, current.front);
            Assert.AreEqual(authored.back, current.back);
            Assert.AreEqual(authored.archive, current.archive);
            Assert.IsTrue(deck.PickLetter());
            Assert.AreEqual(MailActionResult.Accepted, deck.SelectStamp(current.category));
            Assert.AreEqual(MailActionResult.Accepted, deck.ImprintSelectedStamp());
            Assert.AreEqual(MailActionResult.Accepted, deck.PlaceInBasket(current.category));
        }
        CollectionAssert.AreEquivalent(new[] { "S1-L02", "S1-L03", "S1-L05", "S1-L08" }, seen);
        Assert.IsTrue(deck.IsFinished);
        Assert.IsNull(deck.CurrentLetter);
        Assert.IsFalse(deck.PickLetter());
        Assert.AreEqual(originalText, string.Join("\n", letters.Select(l => l.id + "|" + l.front + "|" + l.back + "|" + l.archive)));
        Assert.AreEqual(5, S1RunState.AuthoredCount);
        Assert.AreEqual("S1-L01", NewState().CurrentLetter.id);
        Assert.AreEqual("S1-L01", PostOfficeMailDeck.CreateAutomatic(letters, memory,
            PostOfficeAutomaticWork.Evening(10f)).CurrentLetter.id);
        Assert.AreEqual("S1-L01", PostOfficeMailDeck.CreateAutomatic(letters, memory,
            PostOfficeAutomaticWork.FinalStamp(3f)).CurrentLetter.id);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(4)]
    public void NextWorkdayStartsFreshWithoutChangingPreviousWork(int completed)
    {
        var letters = S1PrototypeContent.CreateLetters();
        var memory = new PostOfficeMailReadMemory();
        var deck = PostOfficeMailDeck.CreateWeek(letters, memory, new Random(42));
        for (int i = 0; i < completed; i++)
        {
            var category = deck.CurrentLetter.category;
            Assert.IsTrue(deck.PickLetter());
            deck.ViewArchive();
            Assert.AreEqual(MailActionResult.Accepted, deck.SelectStamp(category));
            Assert.AreEqual(MailActionResult.Accepted, deck.ImprintSelectedStamp());
            Assert.AreEqual(MailActionResult.Accepted, deck.PlaceInBasket(category));
        }
        if (!deck.IsFinished)
        {
            Assert.IsTrue(deck.PickLetter());
            deck.ViewBack();
            Assert.AreEqual(MailActionResult.Accepted, deck.SelectStamp(deck.CurrentLetter.category));
            Assert.AreEqual(MailActionResult.Accepted, deck.ImprintSelectedStamp());
        }
        var oldOrder = Enumerable.Range(0, deck.TotalCount).Select(deck.GetAuthoredIndexAt).ToArray();
        var next = deck.CreateNextWorkday(new Random(42)); // Forces the same shuffle before fallback.
        var nextOrder = Enumerable.Range(0, next.TotalCount).Select(next.GetAuthoredIndexAt).ToArray();
        Assert.AreNotSame(deck, next);
        Assert.AreSame(memory, next.ReadMemory);
        Assert.AreEqual(0, next.CompletedCount);
        Assert.AreEqual(4, next.TotalCount);
        Assert.IsFalse(next.IsFinished);
        Assert.IsFalse(next.IsHoldingLetter);
        Assert.IsFalse(next.IsStamped);
        Assert.IsNull(next.SelectedStamp);
        CollectionAssert.AreEquivalent(oldOrder, nextOrder);
        CollectionAssert.AreNotEqual(oldOrder, nextOrder);
        Assert.IsTrue(next.MatchesAuthored(letters));
        Assert.AreEqual(MailActionResult.NotReady, next.SelectStamp(next.CurrentLetter.category));
        Assert.IsTrue(next.PickLetter());
        Assert.AreEqual(MailActionResult.Accepted, next.SelectStamp(next.CurrentLetter.category));
        Assert.AreEqual(completed, deck.CompletedCount);
        Assert.AreEqual(completed == 4, deck.IsFinished);
        Assert.AreEqual(completed < 4, deck.IsStamped);
        CollectionAssert.AreEqual(oldOrder, Enumerable.Range(0, deck.TotalCount).Select(deck.GetAuthoredIndexAt));
    }

    [Test]
    public void EachWorkdayKeepsFourOriginalLettersAndReadMemory()
    {
        var letters = S1PrototypeContent.CreateLetters();
        var memory = new PostOfficeMailReadMemory();
        foreach (var letter in letters) { memory.MarkBack(letter.id); memory.MarkArchive(letter.id); }
        var deck = PostOfficeMailDeck.CreateWeek(letters, memory, new Random(7));
        for (int day = 1; day < 5; day++)
        {
            var previous = Enumerable.Range(0, deck.TotalCount).Select(deck.GetAuthoredIndexAt).ToArray();
            deck = deck.CreateNextWorkday(new Random(day));
            var indices = Enumerable.Range(0, deck.TotalCount).Select(deck.GetAuthoredIndexAt).ToArray();
            CollectionAssert.AreNotEqual(previous, indices);
            CollectionAssert.AreEquivalent(new[] { "S1-L02", "S1-L03", "S1-L05", "S1-L08" },
                indices.Select(index => letters[index].id));
            Assert.IsTrue(deck.ViewedBack && deck.ViewedArchive);
            Assert.IsFalse(deck.IsHoldingLetter);
            Assert.AreEqual(MailActionResult.NotReady, deck.SelectStamp(deck.CurrentLetter.category));
            Assert.IsTrue(deck.MatchesAuthored(letters));
            Assert.AreSame(memory, deck.ReadMemory);
        }
        var automatic = PostOfficeMailDeck.CreateAutomatic(letters, memory, PostOfficeAutomaticWork.Evening());
        Assert.Throws<InvalidOperationException>(() => automatic.CreateNextWorkday());
    }

    [Test]
    public void FiveSelectedThenThreeAutomatic()
    {
        var state = NewState();
        Assert.IsFalse(state.CompleteAutomatically());
        for (int i = 0; i < S1RunState.AuthoredCount; i++)
        {
            Assert.AreEqual(i, state.CurrentLetterIndex);
            Assert.AreEqual(MailActionResult.Accepted, CompleteCurrent(state, state.CurrentLetter.category));
        }
        Assert.IsTrue(state.TutorialComplete);
        Assert.IsNull(state.CurrentLetter);
        state.StartAutomaticPhase();
        Assert.IsFalse(state.PickLetter());
        Assert.AreEqual(5, state.CurrentLetterIndex);
        for (int i = 0; i < S1RunState.AutomaticCount; i++)
            Assert.IsTrue(state.CompleteAutomatically());
        Assert.IsFalse(state.CompleteAutomatically());
        Assert.IsTrue(state.IsFinished);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void AutomaticPhaseCannotSkipUnfinishedManualLetters(int completed)
    {
        var state = NewState();
        for (int i = 0; i < completed; i++)
            Assert.AreEqual(MailActionResult.Accepted, CompleteCurrent(state, state.CurrentLetter.category));
        string id = state.CurrentLetter.id;
        state.StartAutomaticPhase();
        Assert.IsFalse(state.IsAutomaticPhase);
        Assert.IsFalse(state.CompleteAutomatically());
        Assert.AreEqual(completed, state.CompletedCount);
        Assert.AreEqual(completed, state.CurrentLetterIndex);
        Assert.AreEqual(id, state.CurrentLetter.id);
        Assert.AreEqual(0, state.AutomaticCompletedCount);
    }

    [Test]
    public void FifthLetterMustEnterBasketBeforeAutomaticPhase()
    {
        var state = NewState();
        for (int i = 0; i < 4; i++)
            Assert.AreEqual(MailActionResult.Accepted, CompleteCurrent(state, state.CurrentLetter.category));
        var category = state.CurrentLetter.category;
        Assert.IsTrue(state.PickLetter());
        Assert.AreEqual(MailActionResult.Accepted, state.SelectStamp(category));
        Assert.AreEqual(MailActionResult.Accepted, state.ImprintSelectedStamp());
        state.StartAutomaticPhase();
        Assert.IsFalse(state.IsAutomaticPhase);
        Assert.IsTrue(state.IsStamped);
        Assert.IsFalse(state.TutorialComplete);
        Assert.AreEqual(MailActionResult.WrongCategory, state.PlaceInBasket(MailCategory.Close));
        Assert.AreEqual(4, state.CompletedCount);
        Assert.AreEqual(MailActionResult.Accepted, state.PlaceInBasket(category));
        Assert.IsTrue(state.TutorialComplete);
        state.StartAutomaticPhase();
        Assert.IsTrue(state.IsAutomaticPhase);
        Assert.AreEqual(5, state.CurrentLetterIndex);
    }

    [Test]
    public void SelectedOrderKeepsContentAndAutomaticCuesUnreadable()
    {
        var source = S1PrototypeContent.CreateLetters();
        var session = S1PrototypeContent.CreateSessionLetters(source);
        CollectionAssert.AreEqual(new[] { "S1-L01", "S1-L02", "S1-L03", "S1-L05", "S1-L08" },
            source.Select(letter => letter.id));
        CollectionAssert.AreEqual(new[] { MailCategory.Close, MailCategory.Deliver, MailCategory.Return,
            MailCategory.Close, MailCategory.Hold }, source.Select(letter => letter.category));
        Assert.AreEqual(8, session.Select(letter => letter.id).Distinct().Count());
        for (int i = 0; i < S1RunState.AuthoredCount; i++)
            AssertLetterMatches(source[i], session[i]);
        for (int i = 5; i < 8; i++)
        {
            StringAssert.StartsWith("S1-A", session[i].id);
            Assert.AreEqual(source[i - 5].category, session[i].category);
            Assert.IsEmpty(session[i].front);
            Assert.IsEmpty(session[i].back);
            Assert.IsEmpty(session[i].archive);
        }
    }

    [TestCase(-1)]
    [TestCase(5)]
    [TestCase(7)]
    public void AutomaticTemplatesRejectRemovedIndices(int index)
    {
        var work = PostOfficeAutomaticWork.Evening();
        work.authoredIndices = new[] { index };
        Assert.Throws<ArgumentException>(() => work.Validate());
    }

    [Test]
    public void LastSelectedAtlasIsStillL08InSharedWork()
    {
        var work = PostOfficeAutomaticWork.Evening();
        work.authoredIndices = new[] { 4 };
        var deck = PostOfficeMailDeck.CreateAutomatic(S1PrototypeContent.CreateLetters(), new PostOfficeMailReadMemory(), work);
        Assert.AreEqual("S1-L08", deck.CurrentLetter.id);
        Assert.AreEqual(MailCategory.Hold, deck.CurrentLetter.category);
        Assert.AreEqual(4, deck.CurrentAuthoredIndex);
    }

    private static void AssertLetterMatches(LetterDefinition expected, LetterDefinition actual)
    {
        Assert.AreEqual(expected.id, actual.id);
        Assert.AreEqual(expected.category, actual.category);
        Assert.AreEqual(expected.front, actual.front);
        Assert.AreEqual(expected.back, actual.back);
        Assert.AreEqual(expected.archive, actual.archive);
    }

    [Test]
    public void NewGameClearsSelectionAndProgress()
    {
        var first = S1SessionMemory.NewGame(NewSession());
        Assert.IsTrue(first.PickLetter());
        first.ViewBack();
        first.ViewArchive();
        Assert.AreEqual(MailActionResult.Accepted, first.SelectStamp(MailCategory.Close));
        var second = S1SessionMemory.NewGame(NewSession());
        Assert.AreNotSame(first, second);
        Assert.AreEqual(0, second.CompletedCount);
        Assert.IsNull(second.SelectedStamp);
        Assert.IsFalse(second.IsStamped);
        Assert.IsFalse(second.IsAutomaticPhase);
        Assert.AreEqual(MailCategory.Close, second.CurrentLetter.category);
    }
}
