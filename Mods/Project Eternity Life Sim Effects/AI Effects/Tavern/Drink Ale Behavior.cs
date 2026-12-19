using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A patron carrying its ale sits down in its tavern and drinks it.
    /// </summary>
    public class DrinkAleBehavior : TavernPatronBehavior
    {
        private const string DrinkAleBehaviorName = "Drink Ale";
        private const string DrinkAleCapabilityName = "Drink Ale";

        public DrinkAleBehavior()
            : base(DrinkAleBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            DrinkAleBehavior Clone = new DrinkAleBehavior();
            CopyTo(Clone);
            return Clone;
        }

        /// <summary>
        /// Takes a free seat of the tavern when the patron has none, then activates the Drink Ale capability on the seat.
        /// </summary>
        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Patron = Params.Owner;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            Structure TavernBuilding = GetPatronTavernBuilding();
            if (TavernBuilding == null)
            {
                return ListStep;
            }

            if (Patron.Movement.CurrentPose == Pose.Sit && Patron.Movement.Seating.Chair != null)
            {
                ActivateLifeCapabilityOnTavernFurniture(DrinkAleCapabilityName, Patron.Movement.Seating.Chair.Furniture, ListStep);
                return StanceSequence.Splice(Patron.Movement.CurrentPose, ListStep);
            }

            SeatMotion.Target SeatPlace;
            List<AutomatedAction> ListSeatStep = TavernLife.FindTavernSeatAI(Patron, TavernBuilding, -1, out SeatPlace);
            if (ListSeatStep == null)
            {
                ListStep.Add(new WaitAction(Patron, WaitSeconds));
                return ListStep;
            }

            ActivateLifeCapabilityOnTavernFurniture(DrinkAleCapabilityName, SeatPlace.Furniture, ListSeatStep);

            return StanceSequence.Splice(Patron.Movement.CurrentPose, ListSeatStep);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (GetPatronTavernBuilding() == null || GetClosedEntranceDoor() != null)
            {
                return;
            }

            if (Params.Owner.Inventory.IsCarrying(OrderAleAction.Ale))
            {
                EligibilityWeight = PatronWeight;
            }
        }
    }
}
