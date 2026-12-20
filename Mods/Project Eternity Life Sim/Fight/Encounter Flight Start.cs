using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The start of a Fly action: the combatants watching the flyer react first, and the flight starts unless one of them interrupts the move.
    /// </summary>
    public sealed class EncounterFlightStart : EncounterSequence
    {
        public enum Stages { OfferReactions, StartFlight }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Flyer;
        private readonly Vector3 Destination;
        private Stages Stage;
        private EncounterMovementReactions OpeningReactions;

        public EncounterFlightStart(OverworldEncounter Encounter, PlayerCharacter Flyer, Vector3 Destination)
        {
            this.Encounter = Encounter;
            this.Flyer = Flyer;
            this.Destination = Destination;
            Stage = Stages.OfferReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferReactions)
            {
                Encounter.WatchMovement(Flyer, true, false, false, out OpeningReactions);
                Stage = Stages.StartFlight;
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
                    Encounter.StopWatchingMovement(Flyer);
                    IsComplete = true;
                    return;
                }
            }

            Encounter.StartFlightStep(Flyer, Destination);
            IsComplete = true;
        }
    }
}
