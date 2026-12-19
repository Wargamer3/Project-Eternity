using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A patron who has not been served yet orders an ale at the counter of its tavern.
    /// </summary>
    public class OrderAleBehavior : TavernPatronBehavior
    {
        private const string OrderAleBehaviorName = "Order Ale";
        private const string OrderAleCapabilityName = "Order Ale";

        public OrderAleBehavior()
            : base(OrderAleBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            OrderAleBehavior Clone = new OrderAleBehavior();
            CopyTo(Clone);
            return Clone;
        }

        /// <summary>
        /// Activates the Order Ale capability on the counter, or waits while nobody can serve there.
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

            FurnitureItem Counter = TavernLife.FindCounter(TavernBuilding);
            if (Counter != null && FurnitureUse.Available(Counter, Patron, Counter.Position))
            {
                ActivateLifeCapabilityOnTavernFurniture(OrderAleCapabilityName, Counter, ListStep);
            }

            if (ListStep.Count == 0)
            {
                ListStep.Add(new WaitAction(Patron, WaitSeconds));
                return ListStep;
            }

            return StanceSequence.Splice(Patron.Movement.CurrentPose, ListStep);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            PlayerCharacter Patron = Params.Owner;
            if (GetPatronTavernBuilding() == null || GetClosedEntranceDoor() != null)
            {
                return;
            }

            if (!Patron.Inventory.IsCarrying(OrderAleAction.Ale) && !TavernLife.HasBeenServed(Patron))
            {
                EligibilityWeight = PatronWeight;
            }
        }
    }
}
