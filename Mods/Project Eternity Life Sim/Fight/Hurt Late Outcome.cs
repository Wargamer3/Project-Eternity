namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell gives a creature for a time once a hurt is over, as the temporary Hit Points of one it left standing, which the hurt must not take.
    public sealed class HurtLateOutcome
    {
        private readonly ActiveSpell SourceSpell;
        private readonly SpellTimedOutcome LateOutcome;
        private readonly PlayerCharacter Creature;
        private readonly StrikeDegree Degree;

        public HurtLateOutcome(ActiveSpell SourceSpell, SpellTimedOutcome LateOutcome, PlayerCharacter Creature, StrikeDegree Degree)
        {
            this.SourceSpell = SourceSpell;
            this.LateOutcome = LateOutcome;
            this.Creature = Creature;
            this.Degree = Degree;
        }

        public void Give(Skirmish Fight)
        {
            LateOutcome.Apply(SourceSpell, Creature, Degree, Fight);
        }
    }
}
