using System;
using ImPossible.PostOffice.S1;
using UnityEngine;
using Random = System.Random;

namespace ImPossible.PostOffice.Common
{
    public enum PostOfficeAutomaticMode { SortIntoBaskets, StampOnce, S10UnstampedTransfer }

    /// <summary>Template indices refer to the selected authored order and its matching atlas/category.</summary>
    [Serializable]
    public sealed class PostOfficeAutomaticWork
    {
        public string segment;
        public float seconds;
        public PostOfficeAutomaticMode mode;
        public int[] authoredIndices;
        public bool repeatUntilCancelled;
        // Only the S10 fourth step supplies explicit, non-interactive basket anchors.
        public Transform transferEntry, transferLanding;

        public static PostOfficeAutomaticWork Evening(float seconds = 10f) => Sort("S02.1", seconds);
        public static PostOfficeAutomaticWork Stay(float seconds = 15f) => Sort("S02.4b", seconds);
        public static PostOfficeAutomaticWork FinalStamp(float seconds = 3f) => new PostOfficeAutomaticWork
        { segment = "S04.3", seconds = seconds, mode = PostOfficeAutomaticMode.StampOnce, authoredIndices = new[] { 0 } };
        private static PostOfficeAutomaticWork Sort(string segment, float seconds) => new PostOfficeAutomaticWork
        { segment = segment, seconds = seconds, mode = PostOfficeAutomaticMode.SortIntoBaskets, authoredIndices = new[] { 0, 1, 2 } };

        /// <summary>S04 alone repeats these original four templates; other automatic segments stay finite.</summary>
        public static PostOfficeAutomaticWork Weekday(LetterDefinition[] definitions, int day,
            int[] previousOrder = null, Random random = null)
        {
            PostOfficeMailDeck.ValidateAuthored(definitions);
            if (day < 0 || day > 4) throw new ArgumentOutOfRangeException(nameof(day));
            var ids = new[] { "S1-L02", "S1-L03", "S1-L05", "S1-L08" };
            var indices = Array.ConvertAll(ids, id => Array.FindIndex(definitions, letter => letter.id == id));
            if (Array.Exists(indices, index => index < 0)) throw new ArgumentException("S04 requires its four original mail templates.");
            random = random ?? new Random();
            for (int i = indices.Length - 1; i > 0; i--)
            { int j = random.Next(i + 1); int swap = indices[i]; indices[i] = indices[j]; indices[j] = swap; }
            bool same = previousOrder != null && previousOrder.Length == indices.Length;
            for (int i = 0; same && i < indices.Length; i++) same = previousOrder[i] == indices[i];
            if (same) { int swap = indices[0]; indices[0] = indices[1]; indices[1] = swap; }
            return new PostOfficeAutomaticWork { segment = "S04.1/" + day, seconds = 8f,
                mode = PostOfficeAutomaticMode.SortIntoBaskets, authoredIndices = indices, repeatUntilCancelled = true };
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(segment) || float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0 ||
                authoredIndices == null || authoredIndices.Length == 0 ||
                !Enum.IsDefined(typeof(PostOfficeAutomaticMode), mode))
                throw new ArgumentException("Automatic work requires a segment, positive duration and valid author indices.");
            var seen = new bool[S1RunState.AuthoredCount];
            foreach (int index in authoredIndices)
            {
                if (index < 0 || index >= seen.Length || seen[index])
                    throw new ArgumentException("Automatic author indices must be unique and in the selected five-letter range.");
                seen[index] = true;
            }
            if (mode == PostOfficeAutomaticMode.StampOnce && authoredIndices.Length != 1)
                throw new ArgumentException("The final stamp cannot enqueue another envelope.");
            if (mode == PostOfficeAutomaticMode.S10UnstampedTransfer &&
                (segment != "S10.1/fifth" || authoredIndices.Length != 1 || repeatUntilCancelled ||
                 transferEntry == null || transferLanding == null))
                throw new ArgumentException("The unstamped transfer requires the single S10 fifth-basket step and its anchors.");
            if (mode != PostOfficeAutomaticMode.S10UnstampedTransfer &&
                (transferEntry != null || transferLanding != null))
                throw new ArgumentException("Ordinary work cannot override its category basket.");
            if (repeatUntilCancelled && (mode != PostOfficeAutomaticMode.SortIntoBaskets ||
                !segment.StartsWith("S04.1/", StringComparison.Ordinal)))
                throw new ArgumentException("Only the S04 work montage can repeat automatic mail.");
        }
        public PostOfficeAutomaticWork Copy()
        {
            Validate();
            return new PostOfficeAutomaticWork
            { segment = segment, seconds = seconds, mode = mode, authoredIndices = (int[])authoredIndices.Clone(),
                repeatUntilCancelled = repeatUntilCancelled, transferEntry = transferEntry, transferLanding = transferLanding };
        }
    }
}
