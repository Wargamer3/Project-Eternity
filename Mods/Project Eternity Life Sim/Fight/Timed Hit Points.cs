namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The temporary Hit Points a creature has for a time from a spell. It loses what is left of them once the time is over, unless it gained more since.
    public sealed class TimedHitPoints
    {
        public readonly int Amount;
        // The spell they end with. Null for ones that last their time whatever becomes of the spell.
        public readonly ActiveSpell EndingSpell;
        public readonly SpellClock Clock;

        public TimedHitPoints(int Amount, ActiveSpell EndingSpell, SpellClock Clock)
        {
            this.Amount = Amount;
            this.EndingSpell = EndingSpell;
            this.Clock = Clock;
        }
    }
}
