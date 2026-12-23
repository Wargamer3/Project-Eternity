namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A typed bonus or penalty a creature has for a time from a spell, against every creature or against one.
    public sealed class TimedModifier
    {
        public readonly ActiveSpellModifier Modifier;
        // The only creature it counts against. Null for all of them.
        public readonly PlayerCharacter Opponent;
        // The spell it ends with. Null for one that lasts its time whatever becomes of the spell.
        public readonly ActiveSpell EndingSpell;
        public readonly SpellClock Clock;

        public TimedModifier(ActiveSpellModifier Modifier, PlayerCharacter Opponent, ActiveSpell EndingSpell, SpellClock Clock)
        {
            this.Modifier = Modifier;
            this.Opponent = Opponent;
            this.EndingSpell = EndingSpell;
            this.Clock = Clock;
        }
    }
}
