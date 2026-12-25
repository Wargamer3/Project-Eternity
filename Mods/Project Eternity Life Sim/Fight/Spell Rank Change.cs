using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What makes the next spell of its user, when it is one of those named, a stronger or a weaker version than its level gives.
    public sealed class SpellRankChange
    {
        private readonly List<string> ListSpellPath;
        private readonly int Ranks;

        // SpellPaths: separated by |. Ranks: negative for a weaker version.
        public SpellRankChange(string SpellPaths, int Ranks)
        {
            ListSpellPath = new List<string>(SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            this.Ranks = Ranks;
        }

        public bool Changes(Spell ChangedSpell)
        {
            return ListSpellPath.Contains(ChangedSpell.RelativePath);
        }

        public int GetChangedRank(int CastRank)
        {
            return Math.Max(1, CastRank + Ranks);
        }
    }
}
