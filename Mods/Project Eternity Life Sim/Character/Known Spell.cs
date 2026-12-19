using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell a character knows from one of its sources of spells, such as a spell in the repertoire of a sorcerer or a focus spell a feat teaches.
    public sealed class KnownSpell
    {
        public readonly Spell LearnedSpell;
        // The source the character casts the spell from, as a Spellcasting unlockable names it. Empty for the source the character casts its slot spells from.
        public readonly string SourceName;
        // The ranks the character knows the spell at in a repertoire. It casts the spell only with slots of these ranks, unless it is a signature spell.
        // Empty for a spell known without a rank, such as a cantrip or a focus spell, which is heightened automatically.
        public readonly List<int> ListKnownRank;
        // A signature spell is heightened freely: it can be cast with any slot from its own rank.
        public bool IsSignature;
        // An innate spell is cast without slots, at its innate rank, a number of times a day.
        public bool IsInnate;
        // The rank an innate spell is cast at. 0 casts a cantrip heightened to half the level rounded up and another spell at its own rank.
        public int InnateRank;
        // How many times a day an innate spell can be cast. 0 for a spell cast at will.
        public int InnateUsesPerDay;
        // A psi cantrip can be amped: cast with its amp for 1 Focus Point. The effects meant for psi cantrips, such as a longer range, apply to it.
        public bool IsPsiCantrip;

        public KnownSpell(Spell LearnedSpell, string SourceName)
        {
            this.LearnedSpell = LearnedSpell;
            this.SourceName = SourceName;
            ListKnownRank = new List<int>();
        }

        public bool IsKnownAtRank(int Rank)
        {
            return ListKnownRank.Contains(Rank);
        }
    }
}
