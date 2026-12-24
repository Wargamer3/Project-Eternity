namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Sustain whose cost is paid, of a spell that takes another of its options instead of acting again.
    public sealed class EncounterSpellOptionChange : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell SustainedSpell;
        private readonly string Choice;

        public EncounterSpellOptionChange(Skirmish Fight, ActiveSpell SustainedSpell, string Choice)
        {
            this.Fight = Fight;
            this.SustainedSpell = SustainedSpell;
            this.Choice = Choice;
        }

        public override void PlayStages()
        {
            SustainedSpell.SourceCastableSpell.ChangeOptions(Fight, SustainedSpell, Choice);
            IsComplete = true;
        }
    }
}
