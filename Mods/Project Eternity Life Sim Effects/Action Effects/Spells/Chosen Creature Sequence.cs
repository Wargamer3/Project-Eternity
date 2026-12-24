namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of a spell chooses one of the creatures it can act on, or none, then the spell acts on that one.
    public abstract class ChosenCreatureSequence : EncounterSequence
    {
        private readonly Skirmish Fight;
        private SpellTargetChoice Choice;
        private bool IsAsked;
        // What the spell does to the creature. Null until it is chosen.
        private EncounterSequence ChosenSequence;

        protected ChosenCreatureSequence(Skirmish Fight, SpellTargetChoice Choice)
        {
            this.Fight = Fight;
            this.Choice = Choice;
        }

        public override void PlayStages()
        {
            if (!IsAsked)
            {
                IsAsked = true;
                Choice = Fight.AskTarget(Choice);
            }

            if (!Choice.Answered)
            {
                return;
            }

            if (Choice.ChosenTarget == null)
            {
                IsComplete = true;
                return;
            }

            if (ChosenSequence == null)
            {
                ChosenSequence = CreateSequenceFor(Choice.ChosenTarget);
            }

            ChosenSequence.PlayStages();
            IsComplete = ChosenSequence.IsComplete;
        }

        protected abstract EncounterSequence CreateSequenceFor(PlayerCharacter ChosenCreature);
    }
}
