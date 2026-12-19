using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A patron who has had its ale sits in its tavern and stays there.
    /// </summary>
    public class SitInTavernBehavior : TavernPatronBehavior
    {
        private const string SitInTavernBehaviorName = "Sit In Tavern";

        public SitInTavernBehavior()
            : base(SitInTavernBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            SitInTavernBehavior Clone = new SitInTavernBehavior();
            CopyTo(Clone);
            return Clone;
        }

        /// <summary>
        /// Takes a free seat of the tavern, or stays a moment longer on the seat the patron already has.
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

            if (!Patron.Movement.Seating.Active)
            {
                SeatMotion.Target SeatPlace;
                List<AutomatedAction> ListSeatStep = TavernLife.FindTavernSeatAI(Patron, TavernBuilding, -1, out SeatPlace);
                if (ListSeatStep != null)
                {
                    return StanceSequence.Splice(Patron.Movement.CurrentPose, ListSeatStep);
                }
            }

            ListStep.Add(new WaitAction(Patron, WaitSeconds));

            return ListStep;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            PlayerCharacter Patron = Params.Owner;
            if (GetPatronTavernBuilding() == null || GetClosedEntranceDoor() != null)
            {
                return;
            }

            if (!Patron.Inventory.IsCarrying(OrderAleAction.Ale) && TavernLife.HasBeenServed(Patron))
            {
                EligibilityWeight = PatronWeight;
            }
        }
    }
}
