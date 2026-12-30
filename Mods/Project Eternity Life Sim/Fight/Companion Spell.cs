using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell cast together with another one that keeps it until its trigger comes, as a contingency. It is one of an action or more that its user can cast on itself alone. The option
    // of the cast says it all, and lasts with it: the trigger, the path of the spell, the rank of the slot it spent and its own option, as "When you are hurt: Resist Energy (rank 4), Fire".
    public sealed class CompanionSpell
    {
        private const string RankText = " (rank ";
        private const string OptionText = "), ";

        private readonly string SpellPath;
        private readonly int Rank;
        private readonly string SpellChoice;

        public CompanionSpell(string CastChoice)
        {
            string SpellText = CastChoiceText.GetOption(CastChoice);
            int RankIndex = SpellText.LastIndexOf(RankText, StringComparison.Ordinal);
            int EndIndex = SpellText.IndexOf(')', RankIndex);
            SpellPath = SpellText.Substring(0, RankIndex);
            Rank = Convert.ToInt32(SpellText.Substring(RankIndex + RankText.Length, EndIndex - RankIndex - RankText.Length));
            SpellChoice = string.Empty;
            if (EndIndex + OptionText.Length <= SpellText.Length)
            {
                SpellChoice = SpellText.Substring(EndIndex + OptionText.Length);
            }
        }

        // An option for each spell the spell user can cast with a slot of that rank or less, and for each of its own.
        public static List<string> GetSpellTexts(PlayerCharacter SpellUser, int MaximumRank)
        {
            List<string> ListSpellText = new List<string>();
            foreach (Spell OwnSpell in SpellUser.GetKnownAndPreparedSpells())
            {
                int SlotRank = GetSlotRank(SpellUser, OwnSpell, MaximumRank);
                if (SlotRank == 0 || OwnSpell.CastingTime != Spell.CastingTimes.Actions || OwnSpell.Defense != Spell.Defenses.None || OwnSpell.Area != Spell.Areas.None)
                {
                    continue;
                }

                CastableSpell KeptSpell = Create(SpellUser, OwnSpell, SlotRank, string.Empty);
                if (!KeptSpell.CanBeKeptForUser())
                {
                    continue;
                }

                string SpellText = OwnSpell.RelativePath + RankText + SlotRank;
                List<string> ListSpellChoice = KeptSpell.GetReactionCastChoices();
                foreach (string SpellChoice in ListSpellChoice)
                {
                    ListSpellText.Add(SpellText + OptionText + SpellChoice);
                }

                if (ListSpellChoice.Count == 0)
                {
                    ListSpellText.Add(SpellText + ")");
                }
            }

            return ListSpellText;
        }

        // The highest rank up to that one of a slot left for the spell. 0 when it has none.
        private static int GetSlotRank(PlayerCharacter SpellUser, Spell OwnSpell, int MaximumRank)
        {
            int SlotRank = 0;
            if (OwnSpell.SpellType != Spell.SpellTypes.Spell)
            {
                return SlotRank;
            }

            if (SpellUser.Combat.PreparedSlots.PreparesSlotSpells())
            {
                foreach (PreparedSpellSlot ActiveSlot in SpellUser.Combat.PreparedSlots.GetSlots())
                {
                    bool HasSpell = !ActiveSlot.IsSpent && string.Equals(ActiveSlot.SpellPath, OwnSpell.RelativePath, StringComparison.OrdinalIgnoreCase);
                    if (HasSpell && ActiveSlot.Rank <= MaximumRank && ActiveSlot.Rank > SlotRank)
                    {
                        SlotRank = ActiveSlot.Rank;
                    }
                }

                return SlotRank;
            }

            KnownSpell LearnedSpell = SpellUser.Spells.GetKnownSpell(OwnSpell.RelativePath);
            if (LearnedSpell == null)
            {
                return SlotRank;
            }

            for (int R = OwnSpell.Rank; R <= MaximumRank; R++)
            {
                bool IsKnownAtRank = LearnedSpell.IsSignature || LearnedSpell.ListKnownRank.Count == 0 || LearnedSpell.ListKnownRank.Contains(R);
                if (IsKnownAtRank && SpellUser.Combat.HasSpellSlot(OwnSpell.RelativePath, R))
                {
                    SlotRank = R;
                }
            }

            return SlotRank;
        }

        private static CastableSpell Create(PlayerCharacter SpellUser, Spell KeptSpell, int Rank, string SpellChoice)
        {
            CastableSpell CompanionCast = new CastableSpell(SpellUser, KeptSpell);
            CompanionCast.Part = new SpellCastPart(Rank, string.Empty, true);
            return CompanionCast.CreateWithChoice(SpellChoice);
        }

        // The spell as its trigger comes: its slot was spent with the cast that keeps it.
        public CastableSpell CreateCast(PlayerCharacter SpellUser)
        {
            return Create(SpellUser, new Spell(SpellPath), Rank, SpellChoice);
        }

        public void SpendSlot(PlayerCharacter SpellUser)
        {
            if (SpellUser.Combat.PreparedSlots.PreparesSlotSpells())
            {
                SpellUser.Combat.PreparedSlots.Spend(SpellPath, Rank);
                return;
            }

            SpellUser.Combat.SpendSpellSlot(SpellPath, Rank);
        }
    }
}
