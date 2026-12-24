using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How a creature is lifted, carried over what is in the way and set down, with those carried along keeping their places around it. All of them land, or none leaves.
    /// </summary>
    public sealed class CarryPlan
    {
        // Heights to pass at, in feet: over creatures and furniture, over a wall, and under a low ceiling.
        private static readonly int[] ArrayLiftFeet = new int[] { 10, 20, 5 };

        // The mover is the first.
        public readonly List<CarriedCreature> ListCarriedCreature;

        private CarryPlan()
        {
            ListCarriedCreature = new List<CarriedCreature>();
        }

        // Null, with the reason in the fight's last result, when they can't be carried there. The destination is in the frame of the mover's chunk.
        public static CarryPlan Create(OverworldEncounter Encounter, GrantedMove Move, Vector3 Destination)
        {
            PlayerCharacter Mover = Move.Mover;
            Vector3 Way = Destination - Mover.Position;
            if (new Vector2(Way.X, Way.Y).Length() > Move.GetDistanceUnits(GrantedMoveRules.Moves.Carry) + .01f)
            {
                Encounter.Fight.ShowPrompt("Choose a space within " + Move.GetDistanceFeet(GrantedMoveRules.Moves.Carry) + " feet.");
                return null;
            }

            // The end of the area of the spell was already checked, and nothing stops the wind that goes along it.
            int LiftFeet = ArrayLiftFeet[0];
            if (!GrantedMoveDestination.IsSet(Move.Rules) && !GetClearLift(Mover, Destination, out LiftFeet))
            {
                Encounter.Fight.ShowPrompt("Something is in the way.");
                return null;
            }

            CarryPlan Plan = new CarryPlan();
            Plan.ListCarriedCreature.Add(new CarriedCreature(Mover, Destination, LiftFeet));
            List<PlayerCharacter> ListLeavingCreature = new List<PlayerCharacter>(Move.ListCarriedCreature);
            ListLeavingCreature.Add(Mover);
            foreach (PlayerCharacter Passenger in Move.ListCarriedCreature)
            {
                Vector3 Landing;
                if (!LandingSpace.GetGround(Passenger, Passenger.Position + Way, out Landing))
                {
                    Encounter.Fight.ShowPrompt("There isn't enough room there for everyone.");
                    return null;
                }

                Plan.ListCarriedCreature.Add(new CarriedCreature(Passenger, Landing, LiftFeet));
            }

            foreach (CarriedCreature LandingCreature in Plan.ListCarriedCreature)
            {
                PlayerCharacter Creature = LandingCreature.Creature;
                if (!Encounter.Fight.Spells.IsSpaceFree(LandingCreature.Landing, CombatFrame.FrameOf(Creature), Creature, ListLeavingCreature))
                {
                    Encounter.Fight.ShowPrompt("There isn't enough room there for everyone.");
                    return null;
                }
            }

            return Plan;
        }

        // The first height the mover can rise to, cross at and come down from. The chunks share their directions, so the way is the same for each of those carried.
        private static bool GetClearLift(PlayerCharacter Mover, Vector3 Destination, out int LiftFeet)
        {
            foreach (int ActiveLiftFeet in ArrayLiftFeet)
            {
                LiftFeet = ActiveLiftFeet;
                if (!Mover.Movement.PhysicsDriven)
                {
                    return true;
                }

                Vector3 Rise = Vector3.UnitZ * PracticeMath.ToUnits(ActiveLiftFeet);
                PhysicsManager Physics = Mover.Movement.Physics;
                if (Physics.IsTraversalStepClear(Mover, Mover.Position, Mover.Position + Rise) && Physics.IsTraversalStepClear(Mover, Mover.Position + Rise, Destination + Rise)
                    && Physics.IsTraversalStepClear(Mover, Destination + Rise, Destination))
                {
                    return true;
                }
            }

            LiftFeet = 0;
            return false;
        }
    }
}
