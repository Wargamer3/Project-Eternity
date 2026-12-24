using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature a spell or a weapon makes move in the direction its user chooses, as one that flees from a swarm of ants, once every creature of the spell saved, or
    /// one a polearm drags. It moves in a straight line and stops at the first creature or solid in its way.
    /// </summary>
    public sealed class EncounterChosenMovement : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter SpellUser;
        private readonly PlayerCharacter MovedCreature;
        private readonly int DistanceFeet;
        private readonly bool MovesUpToDistance;
        private readonly bool CannotMoveAway;
        private readonly CombatPushRule StopRule;
        private SpaceChoice DirectionChoice;

        public EncounterChosenMovement(OverworldEncounter Encounter, PlayerCharacter SpellUser, PlayerCharacter MovedCreature, int DistanceFeet, CombatPushRule StopRule)
            : this(Encounter, SpellUser, MovedCreature, DistanceFeet, false, false, StopRule)
        {
        }

        public EncounterChosenMovement(OverworldEncounter Encounter, PlayerCharacter SpellUser, PlayerCharacter MovedCreature, int DistanceFeet, bool MovesUpToDistance,
            bool CannotMoveAway, CombatPushRule StopRule)
        {
            this.Encounter = Encounter;
            this.SpellUser = SpellUser;
            this.MovedCreature = MovedCreature;
            this.DistanceFeet = DistanceFeet;
            this.MovesUpToDistance = MovesUpToDistance;
            this.CannotMoveAway = CannotMoveAway;
            this.StopRule = StopRule;
        }

        public override void PlayStages()
        {
            if (MovedCreature.CurrentHP <= 0 || MovedCreature.Combat.CombatEncounter != Encounter)
            {
                IsComplete = true;
                return;
            }

            if (DirectionChoice == null)
            {
                string DistanceText = DistanceFeet + " feet.";
                if (MovesUpToDistance)
                {
                    DistanceText = "up to " + DistanceText;
                }

                DirectionChoice = Encounter.Fight.AskSpace(new SpaceChoice(SpellUser, "Choose which way " + MovedCreature.Name + " moves, " + DistanceText,
                    CombatFrame.PositionSeenBy(SpellUser, MovedCreature), DistanceFeet, MovedCreature, MovesUpToDistance, CannotMoveAway));
            }

            if (!DirectionChoice.Answered)
            {
                return;
            }

            if (DirectionChoice.HasDestination)
            {
                Vector3 ChosenMovement = DirectionChoice.GetDestination(DirectionChoice.Destination) - DirectionChoice.Origin;
                int Steps = (int)MathF.Round(ChosenMovement.Length() / PracticeMath.ToUnits(5f));
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(MovedCreature).AddText(" moves the way ").AddCombatant(SpellUser).AddText(" chose."));
                Encounter.ForceCombatantMovement(SpellUser, MovedCreature, ChosenMovement, Steps, false, StopRule);
            }

            IsComplete = true;
        }
    }
}
