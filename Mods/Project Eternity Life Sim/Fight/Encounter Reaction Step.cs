namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The Step a reaction gives its creature, offered through the encounter, which plays it frame by frame. Complete once the creature has stepped or won't.
    /// </summary>
    public sealed class EncounterReactionStep : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly ReactionStepChoice Choice;
        private bool Offered;

        public EncounterReactionStep(OverworldEncounter Encounter, ReactionStepChoice Choice)
        {
            this.Encounter = Encounter;
            this.Choice = Choice;
        }

        public override void PlayStages()
        {
            if (!Offered)
            {
                Offered = true;
                Encounter.OfferReactionStep(Choice);
            }

            if (Choice.Completed)
            {
                IsComplete = true;
            }
        }
    }
}
