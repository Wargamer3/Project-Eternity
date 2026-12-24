using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The lasting casts its user shares with the allies a spell reaches (CastShare), as a hunter that hunts its prey with a friend. A spell shared as it is cast doesn't act on
    // those allies: it is cast at the others.
    public sealed class SpellCastShare : SpellTimedGift
    {
        public readonly string SpellPath;
        public readonly string TraitPaths;
        // The most allies it can be shared with. 0 for no limit.
        public readonly int MaximumAllies;

        public SpellCastShare(string When, SpellClock.ClockEnds ClockEnd, int TurnCount, string SpellPath, string TraitPaths, int MaximumAllies)
            : base(When, false, ClockEnd, TurnCount)
        {
            this.SpellPath = SpellPath;
            this.TraitPaths = TraitPaths;
            this.MaximumAllies = MaximumAllies;
        }

        public bool IsOf(Spell CastSpell)
        {
            return string.Equals(CastSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase);
        }
    }
}
