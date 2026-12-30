using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature the user of a spell can teleport a short way, as one it struck: it chooses the free space, or leaves the creature where it is. A creature that flies stays at
    /// its height, and another one stays on the ground.
    /// </summary>
    public sealed class EncounterChosenTeleport : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter SpellUser;
        private readonly PlayerCharacter MovedCreature;
        private readonly int DistanceFeet;
        private readonly ActiveSpell SourceSpell;
        private SpaceChoice DestinationChoice;

        public EncounterChosenTeleport(OverworldEncounter Encounter, PlayerCharacter SpellUser, PlayerCharacter MovedCreature, int DistanceFeet, ActiveSpell SourceSpell)
        {
            this.Encounter = Encounter;
            this.SpellUser = SpellUser;
            this.MovedCreature = MovedCreature;
            this.DistanceFeet = DistanceFeet;
            this.SourceSpell = SourceSpell;
        }

        public override void PlayStages()
        {
            if (MovedCreature.CurrentHP <= 0 || MovedCreature.Combat.CombatEncounter != Encounter)
            {
                IsComplete = true;
                return;
            }

            if (DestinationChoice == null)
            {
                DestinationChoice = Encounter.Fight.AskSpace(new SpaceChoice(SpellUser, "Choose where " + MovedCreature.Name + " teleports, up to " + DistanceFeet + " feet away.",
                    CombatFrame.PositionSeenBy(SpellUser, MovedCreature), DistanceFeet, MovedCreature));
            }

            if (!DestinationChoice.Answered)
            {
                return;
            }

            if (DestinationChoice.HasDestination)
            {
                Vector3 Point = CombatFrame.PointForCreature(MovedCreature, DestinationChoice.Destination, CombatFrame.FrameOf(SpellUser));
                if (OverworldEncounter.IsHoldingFlight(MovedCreature))
                {
                    Point.Z = MovedCreature.Position.Z;
                }

                Vector3 Arrival;
                if (LandingSpace.GetArrival(Encounter.Fight, MovedCreature, Point, out Arrival))
                {
                    GrantedTeleport.Teleport(Encounter, MovedCreature, Arrival, SourceSpell);
                }
            }

            IsComplete = true;
        }
    }
}
