using System;
using ImPossible.PostOffice.Common;
using ImPossible.PostOffice.S1;
using UnityEngine;
using Random = System.Random;

namespace ImPossible.PostOffice.H5
{
    [Serializable]
    public sealed class PostOfficeS10Config
    {
        [Tooltip("Used by Editor Play Start = S10 only. An explicit runtime ending always takes priority.")]
        public PostOfficeS10EndingVariant editorPreviewEnding = PostOfficeS10EndingVariant.Later;
        [Min(0.1f)] public float entryFadeSeconds = 3f;
        [Min(0f)] public float basketIntroHoldSeconds = 2f;
        [Min(0.1f)] public float basketReturnSeconds = 1.5f;
        [Min(0f)] public float worthBasketHoldSeconds = 1f;
        [Min(0.1f)] public float ordinarySortingSeconds = 9f;
        public string[] ordinaryLetterIds = { "S1-L02", "S1-L03", "S1-L08" };
        public string fifthBasketLetterId = "S1-L05";
        public string secondFifthBasketLetterId = "S1-L05";

        public bool IsValid => Finite(entryFadeSeconds, .1f) && Finite(basketIntroHoldSeconds, 0f) &&
            Finite(basketReturnSeconds, .1f) && Finite(worthBasketHoldSeconds, 0f) &&
            Finite(ordinarySortingSeconds, .1f);

        private static bool Finite(float value, float minimum) =>
            !float.IsNaN(value) && !float.IsInfinity(value) && value >= minimum;

        /// <summary>Two distinct ordinary envelopes alternating with two independent fifth-basket envelopes.</summary>
        public int[] CreateAuthoredOrder(LetterDefinition[] definitions, Random random = null)
        {
            PostOfficeMailDeck.ValidateAuthored(definitions);
            if (ordinaryLetterIds == null || ordinaryLetterIds.Length != 3 || !Finite(ordinarySortingSeconds, .1f))
                throw new ArgumentException("S10 needs a three-ID pool for ordinary mail and a positive sorting duration.");
            var ids = new[] { ordinaryLetterIds[0], ordinaryLetterIds[1], ordinaryLetterIds[2],
                fifthBasketLetterId, secondFifthBasketLetterId };
            var order = new int[ids.Length];
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(ids[i]) || ids[i] == "S1-L01")
                    throw new ArgumentException("S10 mail must use an existing ID other than the S01 blue-house letter.");
                int index = Array.FindIndex(definitions, letter => string.Equals(letter.id, ids[i], StringComparison.Ordinal));
                if (index < 0) throw new ArgumentException("S10 mail ID was not found in the authored desk: " + ids[i]);
                for (int j = 0; j < i; j++)
                    if (order[j] == index && !(i == 4 && j == 3))
                        throw new ArgumentException("Only the two physical fifth-basket envelopes may share an ID.");
                order[i] = index;
            }
            random = random ?? new Random();
            for (int i = 2; i > 0; i--)
            { int j = random.Next(i + 1); int swap = order[i]; order[i] = order[j]; order[j] = swap; }
            return new[] { order[0], order[3], order[1], order[4] };
        }
    }
}
