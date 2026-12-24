namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature is asked about the movement another one forces on it (Would Be Moved), as one that anchors itself in place, then it moves as far as it still goes.
    /// </summary>
    public sealed class EncounterForcedMovement : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly ForcedMovement Movement;
        // Null for a creature that moves itself.
        private readonly EncounterCreatureReactionOffer ReactionOffer;

        public EncounterForcedMovement(OverworldEncounter Encounter, ForcedMovement Movement)
        {
            this.Encounter = Encounter;
            this.Movement = Movement;
            if (Movement.Mover != Movement.MovedCreature)
            {
                ReactionOffer = new EncounterCreatureReactionOffer(Encounter.Fight, Movement);
            }
        }

        public override void PlayStages()
        {
            if (ReactionOffer != null)
            {
                ReactionOffer.PlayStages();
                if (!ReactionOffer.IsComplete)
                {
                    return;
                }
            }

            Movement.Finish(Encounter);
            IsComplete = true;
        }
    }
}
