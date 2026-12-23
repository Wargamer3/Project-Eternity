namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A typed bonus or penalty a spell gives for a time (TimedModifier), as a status bonus for 1 round.
    public sealed class SpellTimedModifier : SpellTimedGift
    {
        public readonly ActiveSpellModifier Modifier;
        // It counts only against the creature the spell acts on, as a ward against the foe that was struck.
        public readonly bool OnlyAgainstCreature;
        public readonly bool EndsWithSpell;

        public SpellTimedModifier(string When, bool GoesToSpellUser, SpellClock.ClockEnds ClockEnd, int TurnCount, ActiveSpellModifier Modifier, bool OnlyAgainstCreature, bool EndsWithSpell)
            : base(When, GoesToSpellUser, ClockEnd, TurnCount)
        {
            this.Modifier = Modifier;
            this.OnlyAgainstCreature = OnlyAgainstCreature;
            this.EndsWithSpell = EndsWithSpell || ClockEnd == SpellClock.ClockEnds.SpellEnd;
        }
    }
}
