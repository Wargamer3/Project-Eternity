using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature a spell makes move in the direction the spell user chooses, as one that flees from a swarm of ants, once every creature of the spell saved. It moves
    /// in a straight line and stops at the first creature or solid in its way.
    /// </summary>
    public sealed class EncounterChosenMovement : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter SpellUser;
        private readonly PlayerCharacter MovedCreature;
        private readonly int DistanceFeet;
        private readonly CombatPushRule StopRule;
        private SpaceChoice DirectionChoice;

        public EncounterChosenMovement(OverworldEncounter Encounter, PlayerCharacter SpellUser, PlayerCharacter MovedCreature, int DistanceFeet, CombatPushRule StopRule)
        {
            this.Encounter = Encounter;
            this.SpellUser = SpellUser;
            this.MovedCreature = MovedCreature;
            this.DistanceFeet = DistanceFeet;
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
                string Prompt = "Choose which way " + MovedCreature.Name + " moves, " + DistanceFeet + " feet.";
                DirectionChoice = Encounter.Fight.AskSpace(new SpaceChoice(SpellUser, Prompt, CombatFrame.PositionSeenBy(SpellUser, MovedCreature), DistanceFeet, MovedCreature));
            }

            if (!DirectionChoice.Answered)
            {
                return;
            }

            if (DirectionChoice.HasDestination)
            {
                Vector3 Direction = DirectionChoice.Destination - DirectionChoice.Origin;
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(MovedCreature).AddText(" moves the way ").AddCombatant(SpellUser).AddText(" chose."));
                Encounter.ForceCombatantMovement(SpellUser, MovedCreature, Direction, DistanceFeet / 5, false, StopRule);
            }

            IsComplete = true;
        }
    }
}
