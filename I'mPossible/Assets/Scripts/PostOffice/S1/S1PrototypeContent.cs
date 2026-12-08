using System;
using System.Collections.Generic;

namespace ImPossible.PostOffice.S1
{
    /// <summary>Editable S1 prototype mail; production content can replace the serialized examples.</summary>
    public static class S1PrototypeContent
    {
        private static readonly string[] AuthoredIds = { "S1-L01", "S1-L02", "S1-L03", "S1-L05", "S1-L08" };
        private static readonly MailCategory[] AuthoredCategories =
            { MailCategory.Close, MailCategory.Deliver, MailCategory.Return, MailCategory.Close, MailCategory.Hold };

        public static LetterDefinition[] CreateLetters() => new[]
        {
            new LetterDefinition { id = "S1-L01", category = MailCategory.Close,
                front = "To: Unknown\nAddress washed away", back = "No sender address remains",
                archive = "No valid recipient address, sender record, or further lead. Mark this letter UNDELIVERED." },
            new LetterDefinition { id = "S1-L02", category = MailCategory.Deliver,
                front = "To: Ada Vale\nOld district address", back = "From: Rowan Vale\nSealed three months ago",
                archive = "Recipient's new address is 14 Dock Street. Delivery remains possible." },
            new LetterDefinition { id = "S1-L03", category = MailCategory.Return,
                front = "To: Mira Holt\n8 Mill Lane\nBuilding 8", back = "From: Elias Holt\n22 Orchard Road",
                archive = "Building 8 was demolished. Sender's address is still valid." },
            new LetterDefinition { id = "S1-L05", category = MailCategory.Close,
                front = "To: J. Arlen\nUnknown street", back = "Sender: illegible\nNo return mark",
                archive = "No valid address, sender record, or further lead." },
            new LetterDefinition { id = "S1-L08", category = MailCategory.Hold,
                front = "To: L. Chen\n22 Market Road", back = "From: N. Chen",
                archive = "Recipient temporarily away. Check the address again in six months." }
        };

        public static void ValidateAuthoredLetters(IReadOnlyList<LetterDefinition> source)
        {
            if (source == null || source.Count != S1RunState.AuthoredCount)
                throw new ArgumentException("PostOffice needs the five selected authored letters.", nameof(source));
            for (int i = 0; i < source.Count; i++)
                if (source[i] == null || source[i].id != AuthoredIds[i] || source[i].category != AuthoredCategories[i])
                    throw new ArgumentException("Preserve the selected L01, L02, L03, L05, L08 ID/category/atlas order.", nameof(source));
        }

        // Serialized order matches the five chosen atlas pairs; there is no extra deck or shuffle.
        public static LetterDefinition[] CreateSessionLetters(IReadOnlyList<LetterDefinition> source)
        {
            ValidateAuthoredLetters(source);
            int authoredCount = S1RunState.AuthoredCount;
            var result = new LetterDefinition[authoredCount + S1RunState.AutomaticCount];
            for (int i = 0; i < authoredCount; i++)
                result[i] = Copy(source[i]);
            // Automatic visuals reuse L01-L03; their stamps and baskets must use those categories too.
            for (int i = 0; i < S1RunState.AutomaticCount; i++)
                result[authoredCount + i] = Automatic($"S1-A{i + 1:00}", source[i].category);
            return result;
        }

        private static LetterDefinition Copy(LetterDefinition letter) => new LetterDefinition
        {
            id = letter.id, front = letter.front, back = letter.back,
            archive = letter.archive, category = letter.category
        };

        private static LetterDefinition Automatic(string id, MailCategory category) => new LetterDefinition
        {
            id = id, front = string.Empty, back = string.Empty, archive = string.Empty, category = category
        };
    }
}
