namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A mark a lasting spell puts on a creature, or takes from it, which the spell's own skills read later (CreatureMark), as a creature its flash blinded already.
    public sealed class SpellCreatureMark : SpellTimedGift
    {
        public readonly string MarkName;
        public readonly bool Removes;
        public readonly bool BarsAttacks;

        public SpellCreatureMark(string When, bool GoesToSpellUser, SpellClock.ClockEnds ClockEnd, int TurnCount, string MarkName, bool Removes, bool BarsAttacks)
            : base(When, GoesToSpellUser, ClockEnd, TurnCount)
        {
            this.MarkName = MarkName;
            this.Removes = Removes;
            this.BarsAttacks = BarsAttacks;
        }
    }
}
