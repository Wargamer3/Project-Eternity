using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The start of a move action made with a movement step: the combatants watching the mover react first, then the zones of spells it begins the move in act on it,
    /// and the step starts unless one of them interrupts the move.
    /// A Stride on the ground goes as the spells cast as it started leave it, as illusions that make every square difficult terrain, and a Stride or a Leap
    /// a spell propels carries on once it ends.
    /// </summary>
    public sealed class EncounterMovementStepStart : EncounterSequence
    {
        public enum Stages { OfferReactions, LeaveZones, StartStep }

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter Mover;
        private readonly List<AutomatedAction> ListMovementStep;
        private readonly bool ProvokesReactions;
        private readonly bool IsStride;
        private readonly bool IsLeap;
        // The path of a Stride on the ground, the first movement step. Null for another move.
        private readonly EncounterGroundMovement StridePath;
        private Stages Stage;
        private EncounterWatcherReactions OpeningReactions;
        // The zones of spells the mover begins the move in, as a web that can hold it there.
        private readonly EncounterZoneMoveStart ZoneMoveStart;

        public EncounterMovementStepStart(OverworldEncounter Encounter, PlayerCharacter Mover, AutomatedAction MovementStep, bool ProvokesReactions, bool IsStride)
        {
            this.Encounter = Encounter;
            this.Mover = Mover;
            ListMovementStep = new List<AutomatedAction>();
            ListMovementStep.Add(MovementStep);
            this.ProvokesReactions = ProvokesReactions;
            this.IsStride = IsStride;
            ZoneMoveStart = new EncounterZoneMoveStart(Encounter.Fight, Mover);
            Stage = Stages.OfferReactions;
        }

        // A Stride on the ground, whose path a spell cast as it starts can change.
        public EncounterMovementStepStart(OverworldEncounter Encounter, PlayerCharacter Mover, EncounterGroundMovement StridePath, bool ProvokesReactions)
        {
            this.Encounter = Encounter;
            this.Mover = Mover;
            ListMovementStep = new List<AutomatedAction>();
            ListMovementStep.Add(StridePath);
            this.StridePath = StridePath;
            this.ProvokesReactions = ProvokesReactions && !IsShortMove(Mover, StridePath.GetPlannedLength(), PracticeMath.StrideUnits(Mover));
            IsStride = true;
            ZoneMoveStart = new EncounterZoneMoveStart(Encounter.Fight, Mover);
            Stage = Stages.OfferReactions;
        }

        // A Leap, which a spell cast as it starts can propel.
        public EncounterMovementStepStart(OverworldEncounter Encounter, PlayerCharacter Mover, EncounterJumpStep Leap, bool ProvokesReactions)
        {
            this.Encounter = Encounter;
            this.Mover = Mover;
            ListMovementStep = new List<AutomatedAction>();
            ListMovementStep.Add(Leap);
            this.ProvokesReactions = ProvokesReactions;
            IsLeap = true;
            ZoneMoveStart = new EncounterZoneMoveStart(Encounter.Fight, Mover);
            Stage = Stages.OfferReactions;
        }

        // A move action whose movement is followed by more steps, such as the check that ends a Sneak.
        public EncounterMovementStepStart(OverworldEncounter Encounter, PlayerCharacter Mover, List<AutomatedAction> ListMovementStep, bool ProvokesReactions)
        {
            this.Encounter = Encounter;
            this.Mover = Mover;
            this.ListMovementStep = ListMovementStep;
            this.ProvokesReactions = ProvokesReactions;
            ZoneMoveStart = new EncounterZoneMoveStart(Encounter.Fight, Mover);
            Stage = Stages.OfferReactions;
        }

        // Half the Speed of the mover or less, for one whose short moves leave no opening.
        public static bool IsShortMove(PlayerCharacter Mover, float LengthUnits, float SpeedUnits)
        {
            return Mover.Combat.MovesShortWithoutOpening && LengthUnits <= SpeedUnits / 2f + .01f;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferReactions)
            {
                Encounter.WatchMovement(Mover, ProvokesReactions, IsStride, IsLeap, out OpeningReactions);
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
                    Encounter.StopWatchingMovement(Mover);
                    IsComplete = true;
                    return;
                }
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
                    Encounter.StopWatchingMovement(Mover);
                    IsComplete = true;
                    return;
                }

                Stage = Stages.StartStep;
            }

            if (StridePath != null)
            {
                if (Encounter.IsChoosingStrideDestination(Mover, StridePath))
                {
                    return;
                }

                EncounterGroundMovement HinderedPath = Encounter.GetHinderedStridePath(Mover, StridePath);
                ListMovementStep[0] = HinderedPath;
                Encounter.AddPropelledMovement(Mover, ListMovementStep, HinderedPath);
            }
            else if (IsLeap)
            {
                Encounter.AddPropelledMovement(Mover, ListMovementStep, null);
            }

            Encounter.StartMovementSteps(Mover, ListMovementStep);
            IsComplete = true;
        }
    }
}
