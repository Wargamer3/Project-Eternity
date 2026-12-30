using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell that stands in for any common one its user names, up to a rank, higher for those of the tradition it is cast from. The duplicate is cast at that rank with the actions
    // and the slot of the spell that duplicates it.
    public sealed class SpellDuplication
    {
        private readonly int OwnTraditionRank;
        private readonly int OtherRank;
        // Those the computer picks from.
        public readonly List<string> ListAISpellPath;

        public SpellDuplication(int OwnTraditionRank, int OtherRank, string AISpellPaths)
        {
            this.OwnTraditionRank = OwnTraditionRank;
            this.OtherRank = OtherRank;
            ListAISpellPath = new List<string>(AISpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        public int GetHighestRank()
        {
            return Math.Max(OwnTraditionRank, OtherRank);
        }

        // The rank the duplicate is cast at. 0 for a spell that can't be duplicated.
        private int GetDuplicateRank(CastableSpell DuplicatingSpell, Spell OfferedSpell)
        {
            int DuplicateRank = OtherRank;
            if (OfferedSpell.IsInTradition(DuplicatingSpell.GetTradition()))
            {
                DuplicateRank = OwnTraditionRank;
            }

            if (OfferedSpell.Rank > DuplicateRank)
            {
                return 0;
            }

            return DuplicateRank;
        }

        // The spells whose own rank is that one.
        public List<Spell> GetSpells(CastableSpell DuplicatingSpell, int SpellRank)
        {
            List<Spell> ListOfferedSpell = new List<Spell>();
            foreach (Spell ListedSpell in LifeSimCharacterParams.SpellCatalog.GetSpells())
            {
                bool IsCastable = ListedSpell.SpellType == Spell.SpellTypes.Spell && ListedSpell.CastingTime == Spell.CastingTimes.Actions && ListedSpell.HasSkills();
                if (ListedSpell.Rank == SpellRank && IsCastable && SpellRecognition.GetRarityAdjustment(ListedSpell) == 0 && GetDuplicateRank(DuplicatingSpell, ListedSpell) > 0)
                {
                    ListOfferedSpell.Add(ListedSpell);
                }
            }

            return ListOfferedSpell;
        }

        // The spell as the other one casts it. The one listed is shared: the duplicate reads its own.
        public CastableSpell CreateDuplicate(CastableSpell DuplicatingSpell, Spell OfferedSpell)
        {
            CastableSpell Duplicate = new CastableSpell(DuplicatingSpell.SpellUser, new Spell(OfferedSpell.RelativePath));
            // Nothing to duplicate it with once the other one can't be cast anymore today.
            int SpentRank = DuplicatingSpell.GetCastRank();
            int DuplicateRank = 0;
            if (SpentRank > 0)
            {
                DuplicateRank = GetDuplicateRank(DuplicatingSpell, OfferedSpell);
            }

            Duplicate.Part = new SpellCastPart(DuplicateRank, DuplicatingSpell.CastSpell.RelativePath, false);
            Duplicate.Part.SpentRank = SpentRank;
            Duplicate.Part.SourceName = DuplicatingSpell.GetSourceName();
            return Duplicate;
        }
    }
}
