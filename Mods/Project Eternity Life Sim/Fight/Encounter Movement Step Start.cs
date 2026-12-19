namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The start of a move action made with a movement step: the combatants watching the mover react first, and the step starts unless one of them interrupts the move.
    /// </summary>
    public sealed class EncounterMovementStepStart : EncounterSequence
    {
        public enum Stages { OfferReactions, StartStep }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Mover;
        private readonly AutomatedAction MovementStep;
        private readonly bool ProvokesReactions;
        private Stages Stage;
        private EncounterMovementReactions OpeningReactions;

        public EncounterMovementStepStart(OverworldEncounter Encounter, PlayerCharacter Mover, AutomatedAction MovementStep, bool ProvokesReactions)
        {
            this.Encounter = Encounter;
            this.Mover = Mover;
            this.MovementStep = MovementStep;
            this.ProvokesReactions = ProvokesReactions;
            Stage = Stages.OfferReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferReactions)
            {
                Encounter.WatchMovement(Mover, ProvokesReactions, out OpeningReactions);
                Stage = Stages.StartStep;
            }

            if (OpeningReactions != null)
            {
                OpeningReactions.PlayStages();
                if (!OpeningReactions.IsComplete)
                {
                    return;
                }

                if (OpeningReactions.MovementInterrupted)
                {
                    Encounter.StopWatchingMovement(Mover);
                    IsComplete = true;
                    return;
                }
            }

            Encounter.StartMovementStep(Mover, MovementStep);
            IsComplete = true;
        }
    }
}
