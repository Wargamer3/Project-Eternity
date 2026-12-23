namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Temporary Hit Points a spell gives for a time (TimedHitPoints), as 50 of them for 1 minute.
    public sealed class SpellTimedHitPoints : SpellTimedGift
    {
        public readonly int Amount;
        public readonly bool EndsWithSpell;

        public SpellTimedHitPoints(string When, bool GoesToSpellUser, SpellClock.ClockEnds ClockEnd, int TurnCount, int Amount, bool EndsWithSpell)
            : base(When, GoesToSpellUser, ClockEnd, TurnCount)
        {
            this.Amount = Amount;
            this.EndsWithSpell = EndsWithSpell || ClockEnd == SpellClock.ClockEnds.SpellEnd;
        }
    }
}
