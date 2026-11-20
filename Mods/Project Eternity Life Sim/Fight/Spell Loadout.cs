using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class SpellLoadout
    {
        public static List<SpellCard> Load(string CharacterFilePath)
        {
            string SpellFilePath = Path.ChangeExtension(CharacterFilePath, ".pfs");
            if (!File.Exists(SpellFilePath))
            {
                return new List<SpellCard>();
            }

            LifeSimCharacterParams.Init();
            List<SpellCard> ListCards = Parse(File.ReadAllLines(SpellFilePath));
            foreach (SpellCard ActiveCard in ListCards)
            {
                ActiveCard.Spell = new Trait(ActiveCard.TraitRelativePath);
                ActiveCard.Name = ActiveCard.Spell.Name;
            }

            return ListCards;
        }

        public static List<SpellCard> Parse(IEnumerable<string> Lines)
        {
            if (Lines == null)
            {
                throw new ArgumentNullException(nameof(Lines));
            }

            List<SpellCard> ListCards = new List<SpellCard>();
            int LineNumber = 0;
            foreach (string ActiveLine in Lines)
            {
                LineNumber++;
                if (string.IsNullOrWhiteSpace(ActiveLine) || ActiveLine.TrimStart().StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] ArrayValues = ActiveLine.Split('|');
                if (ArrayValues.Length != 5 && ArrayValues.Length != 6)
                {
                    throw new FormatException("Spell loadout line " + LineNumber + " must contain a trait path, action cost, rank, range, cantrip flag, and optional stationary casting flag.");
                }

                SpellCard Card = new SpellCard();
                Card.TraitRelativePath = ValidateTraitPath(ArrayValues[0]);
                if (!int.TryParse(ArrayValues[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out Card.Actions)
                    || !int.TryParse(ArrayValues[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out Card.BaseRank)
                    || !float.TryParse(ArrayValues[3], NumberStyles.Float, CultureInfo.InvariantCulture, out Card.RangeFeet) || !bool.TryParse(ArrayValues[4], out Card.Cantrip)
                    || ArrayValues.Length == 6 && !bool.TryParse(ArrayValues[5], out Card.StationaryCasting))
                {
                    throw new FormatException("Spell loadout line " + LineNumber + " contains an invalid action cost, rank, range, or casting flag.");
                }

                ValidateCard(Card, LineNumber);
                ListCards.Add(Card);
            }

            return ListCards;
        }

        public static void Save(string SpellFilePath, IEnumerable<SpellCard> Cards)
        {
            if (Cards == null)
            {
                throw new ArgumentNullException(nameof(Cards));
            }

            List<string> ListLines = new List<string> { "# Trait path|Action cost|Base rank|Range in feet|Cantrip|Stationary casting" };
            foreach (SpellCard ActiveCard in Cards)
            {
                ValidateCard(ActiveCard, ListLines.Count + 1);
                ListLines.Add(string.Join("|", ActiveCard.TraitRelativePath, ActiveCard.Actions.ToString(CultureInfo.InvariantCulture), ActiveCard.BaseRank.ToString(CultureInfo.InvariantCulture), ActiveCard.RangeFeet.ToString(CultureInfo.InvariantCulture), ActiveCard.Cantrip.ToString(),
                    ActiveCard.StationaryCasting.ToString()));
            }

            string DirectoryPath = Path.GetDirectoryName(SpellFilePath);
            if (!string.IsNullOrEmpty(DirectoryPath))
            {
                Directory.CreateDirectory(DirectoryPath);
            }

            File.WriteAllLines(SpellFilePath, ListLines);
        }

        private static string ValidateTraitPath(string TraitPath)
        {
            string NormalizedPath;
            if (TraitPath == null)
            {
                NormalizedPath = string.Empty;
            }
            else
            {
                NormalizedPath = TraitPath.Trim();
            }
            if (string.IsNullOrWhiteSpace(NormalizedPath) || Path.IsPathRooted(NormalizedPath)
                || NormalizedPath.IndexOfAny(new[] { '|', '\r', '\n' }) >= 0)
            {
                throw new FormatException("Spell trait paths must be non-empty relative paths without loadout delimiters.");
            }

            string[] ArraySegments = NormalizedPath.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string ActiveSegment in ArraySegments)
            {
                if (ActiveSegment == "." || ActiveSegment == "..")
                {
                    throw new FormatException("Spell trait paths cannot contain relative directory traversal.");
                }
            }

            return NormalizedPath;
        }

        private static void ValidateCard(SpellCard Card, int LineNumber)
        {
            if (Card == null)
            {
                throw new ArgumentException("Spell loadout line " + LineNumber + " cannot be empty.");
            }

            Card.TraitRelativePath = ValidateTraitPath(Card.TraitRelativePath);
            if (Card.Actions < 1 || Card.Actions > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(Card.Actions), "Spell action cost must be between one and three actions.");
            }

            if (Card.BaseRank < 1 || Card.BaseRank >= 11)
            {
                throw new ArgumentOutOfRangeException(nameof(Card.BaseRank), "Spell rank must be between one and ten.");
            }

            if (float.IsNaN(Card.RangeFeet) || float.IsInfinity(Card.RangeFeet) || Card.RangeFeet < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(Card.RangeFeet), "Spell range must be a non-negative number of feet.");
            }
        }
    }
}
