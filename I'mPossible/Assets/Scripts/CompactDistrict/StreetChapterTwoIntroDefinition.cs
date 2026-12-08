using System;
using System.Collections.Generic;
using ImPossible.Localization;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    [CreateAssetMenu(menuName = "ImPossible/Street Chapter Two Intro")]
    public sealed class StreetChapterTwoIntroDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class Card
        {
            public Texture2D image;
            [Tooltip("Original image width / height, before existing NPOT import scaling.")]
            [Min(.01f)] public float aspectRatio = 16f / 9f;
            [Min(.01f)] public float seconds;
            public string subtitleKey;
        }

        private static readonly int[] CardNumbers = { 1, 2, 3, 5, 6, 7, 8 };

        public Card[] cards = new Card[7];
        [Min(.01f)] public float revealSeconds = 1f;

        public string BindingIssue()
        {
            if (cards == null || cards.Length != CardNumbers.Length)
                return "Cards must contain ch2-p1, p2, p3, p5, p6, p7 and p8 in order (p4 is skipped).";
            var keys = new List<string>();
            float total = revealSeconds;
            for (int i = 0; i < cards.Length; i++)
            {
                int number = CardNumbers[i];
                string name = "ch2-p" + number;
                var card = cards[i];
                if (card == null) return name + " card is missing.";
                if (card.image == null) return name + " Image is missing.";
                if (card.image.name != name) return name + " Image must reference " + name + ".png.";
                if (float.IsNaN(card.aspectRatio) || float.IsInfinity(card.aspectRatio) || card.aspectRatio <= 0f)
                    return name + " Aspect Ratio must be finite and positive.";
                if (float.IsNaN(card.seconds) || float.IsInfinity(card.seconds) || card.seconds <= 0f)
                    return name + " Seconds must be finite and positive.";
                string expected = "street.intro.ch2.p" + number;
                if ((card.subtitleKey ?? string.Empty) != expected) return name + " Subtitle Key must be '" + expected + "'.";
                if (expected.Length > 0) keys.Add(expected);
                total += card.seconds;
            }
            if (float.IsNaN(revealSeconds) || float.IsInfinity(revealSeconds) || revealSeconds <= 0f)
                return "Reveal Seconds must be finite and positive.";
            if (float.IsInfinity(total)) return "Total sequence duration must be finite.";
            var issues = LocalizationManager.ValidateReferencedKeys(keys);
            return issues.Count == 0 ? null : issues[0].ToString();
        }
    }
}
