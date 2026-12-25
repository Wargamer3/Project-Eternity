using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The start of a Fly action: the combatants watching the flyer react first, then the zones of spells it begins the move in act on it, and the flight starts unless
    /// one of them interrupts the move. A barrier on the way
    /// that holds back flyers, as a wall of wind, has the flyer save first (BarrierFlightCrossing); the flight then ends where the saves let it, and a flyer that
    /// critically failed is pushed back once it gets there.
    /// </summary>
    public sealed class EncounterFlightStart : EncounterSequence
    {
        public enum Stages { OfferReactions, LeaveZones, SaveAgainstBarriers, PushBack }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Flyer;
        private readonly Vector3 Destination;
        // What the flight passes through, as the space of an enemy.
        private readonly SpaceCrossing Crossing;
        private readonly bool ProvokesReactions;
        private Stages Stage;
        private EncounterWatcherReactions OpeningReactions;
        // The zones of spells the flyer begins the move in, as a web that can hold it there.
        private readonly EncounterZoneMoveStart ZoneMoveStart;
        // The save against the barrier on the way that is being rolled. Null when none is.
        private DefensiveSave PendingSave;
        private SpellBarrier SavedBarrier;
        // The barrier that throws the flyer back once its flight stops at it.
        private SpellBarrier PushingBarrier;

        public EncounterFlightStart(OverworldEncounter Encounter, PlayerCharacter Flyer, Vector3 Destination, SpaceCrossing Crossing, bool ProvokesReactions)
        {
            this.Encounter = Encounter;
            this.Flyer = Flyer;
            this.Destination = Destination;
            this.Crossing = Crossing;
            this.ProvokesReactions = ProvokesReactions && !Flyer.Combat.JumpsWithoutOpening && !EncounterMovementStepStart.IsShortMove(Flyer, Vector3.Distance(Flyer.Position, Destination),
                PracticeMath.ToUnits(OverworldEncounter.GetFlySpeedFeet(Flyer)));
            ZoneMoveStart = new EncounterZoneMoveStart(Encounter.Fight, Flyer);
            Stage = Stages.OfferReactions;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferReactions)
            {
                Encounter.WatchMovement(Flyer, ProvokesReactions, false, false, out OpeningReactions);
                Stage = Stages.LeaveZones;
            }

            if (OpeningReactions != null)
            {
                OpeningReactions.PlayStages();
                if (!OpeningReactions.IsComplete)
                {
                    return;
                }

                if (OpeningReactions.IsInterrupted)
                {
                    Encounter.StopWatchingMovement(Flyer);
                    IsComplete = true;
                    return;
                }

                OpeningReactions = null;
            }

            if (Stage == Stages.LeaveZones)
            {
                ZoneMoveStart.PlayStages();
                if (!ZoneMoveStart.IsComplete)
                {
                    return;
                }

                if (ZoneMoveStart.StopsMove)
                {
                    Encounter.StopWatchingMovement(Flyer);
                    IsComplete = true;
                    return;
                }

                Stage = Stages.SaveAgainstBarriers;
            }

            if (Stage == Stages.SaveAgainstBarriers)
            {
                if (!SaveAgainstBarriers())
                {
                    return;
                }

                Encounter.StartFlightStep(Flyer, BarrierFlightCrossing.GetReachedDestination(Encounter.Fight, Flyer, Destination, out PushingBarrier), Crossing);
                if (PushingBarrier == null)
                {
                    IsComplete = true;
                    return;
                }

                Stage = Stages.PushBack;
            }

            if (Encounter.IsMoving(Flyer))
            {
                return;
            }

            BarrierFlightCrossing.PushBack(Encounter, Flyer, Destination, PushingBarrier);
            IsComplete = true;
        }

        // Rolls the flyer's save against each barrier on the way it has no save for this round, one after the other. False while one waits for its reactions.
        private bool SaveAgainstBarriers()
        {
            while (true)
            {
                if (PendingSave != null)
                {
                    if (!PendingSave.HasResult())
                    {
                        return false;
                    }

                    SavedBarrier.KeepFlightSave(Flyer, Encounter.Fight.Round, PendingSave.GetResult().Degree);
                    PendingSave = null;
                }

                SavedBarrier = BarrierFlightCrossing.GetUnsavedBarrier(Encounter.Fight, Flyer, Destination);
                if (SavedBarrier == null)
                {
                    return true;
                }

                PendingSave = BarrierFlightCrossing.RollSave(Encounter.Fight, Flyer, SavedBarrier);
            }
        }
    }
}
