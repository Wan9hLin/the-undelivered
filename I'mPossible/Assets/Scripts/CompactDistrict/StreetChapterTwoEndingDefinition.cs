using System;
using System.Collections.Generic;
using ImPossible.Localization;
using UnityEngine;

namespace ImPossible.CompactDistrict
{
    [CreateAssetMenu(menuName = "ImPossible/Street Chapter Two Ending")]
    public sealed class StreetChapterTwoEndingDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class Card
        {
            public Texture2D image;
            [Tooltip("Original source width / height, before NPOT import scaling.")]
            [Min(.01f)] public float aspectRatio = 16f / 9f;
            [Min(.01f)] public float seconds;
            public string subtitleKey;
        }

        public Card[] cards = new Card[10];

        public string BindingIssue()
        {
            if (cards == null || cards.Length != 10) return "Ending requires image 102 through image 111 in order.";
            var keys = new List<string>();
            float total = 0f;
            for (int i = 0; i < cards.Length; i++)
            {
                string name = "image " + (102 + i);
                var card = cards[i];
                if (card == null || card.image == null) return name + " is missing.";
                if (card.image.name != name) return "Card " + i + " must reference " + name + ".png.";
                if (!PositiveFinite(card.aspectRatio)) return name + " Aspect Ratio must be finite and positive.";
                if (!PositiveFinite(card.seconds)) return name + " Seconds must be finite and positive.";
                string expected = "street.ending.ch2.p" + (102 + i);
                if (card.subtitleKey != expected) return name + " Subtitle Key must be '" + expected + "'.";
                keys.Add(expected);
                total += card.seconds;
            }
            if (!PositiveFinite(total)) return "Total ending duration must be finite and positive.";
            var issues = LocalizationManager.ValidateReferencedKeys(keys);
            return issues.Count == 0 ? null : issues[0].ToString();
        }

        private static bool PositiveFinite(float value) => value > 0f && !float.IsInfinity(value) && !float.IsNaN(value);
    }
}
