using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell makes of the d20 of the creatures it affects: it never counts for less, or never for more, than a number.
    public sealed class SpellRollLimit
    {
        // The rolls it counts for, separated by commas (RollNames).
        public readonly string Rolls;
        private readonly int LowestNatural;
        private readonly int HighestNatural;

        public SpellRollLimit(string Rolls, int LowestNatural, int HighestNatural)
        {
            this.Rolls = Rolls;
            this.LowestNatural = LowestNatural;
            this.HighestNatural = HighestNatural;
        }

        public int GetNatural(int Natural)
        {
            return Math.Min(HighestNatural, Math.Max(LowestNatural, Natural));
        }
    }
}
