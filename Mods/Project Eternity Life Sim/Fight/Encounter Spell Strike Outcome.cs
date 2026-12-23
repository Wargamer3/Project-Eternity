namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a spell gives for a time on the degree of the melee Strike it had its user make, once that Strike is over, as a ward against the foe.
    /// </summary>
    public sealed class EncounterSpellStrikeOutcome : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly EncounterStrike SpellStrike;
        private readonly ActiveSpell StrikingSpell;
        private readonly SpellTimedOutcome StrikeOutcome;

        public EncounterSpellStrikeOutcome(Skirmish Fight, EncounterStrike SpellStrike, ActiveSpell StrikingSpell, SpellTimedOutcome StrikeOutcome)
        {
            this.Fight = Fight;
            this.SpellStrike = SpellStrike;
            this.StrikingSpell = StrikingSpell;
            this.StrikeOutcome = StrikeOutcome;
        }

        public override void PlayStages()
        {
            if (!SpellStrike.IsComplete)
            {
                return;
            }

            StrikeOutcome.Apply(StrikingSpell, SpellStrike.Context.Target, SpellStrike.Context.Degree, Fight);
            IsComplete = true;
        }
    }
}
