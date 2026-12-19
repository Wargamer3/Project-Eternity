using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A patron kept out by the closed entrance of its tavern opens the door.
    /// </summary>
    public class EnterTavernBehavior : TavernPatronBehavior
    {
        private const string EnterTavernBehaviorName = "Enter Tavern";

        public EnterTavernBehavior()
            : base(EnterTavernBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            EnterTavernBehavior Clone = new EnterTavernBehavior();
            CopyTo(Clone);
            return Clone;
        }

        /// <summary>
        /// Walks to the door and swings it open, or waits while the door cannot be used.
        /// </summary>
        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Patron = Params.Owner;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            if (GetPatronTavernBuilding() == null)
            {
                return ListStep;
            }

            FurnitureItem EntranceDoor = GetClosedEntranceDoor();
            if (EntranceDoor == null)
            {
                return ListStep;
            }

            bool IsDoorFree = EntranceDoor.DoorSwing < 0f && FurnitureUse.Available(EntranceDoor, Patron, EntranceDoor.Position);
            if (IsDoorFree && TavernLife.PlanEntry(Patron, Patron.SharedMapContex.CurrentMapInfo, EntranceDoor, ListStep))
            {
                return StanceSequence.Splice(Patron.Movement.CurrentPose, ListStep);
            }

            List<AutomatedAction> ListWaitStep = new List<AutomatedAction>();

            ListWaitStep.Add(new WaitAction(Patron, WaitSeconds));

            return ListWaitStep;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (GetPatronTavernBuilding() == null || GetClosedEntranceDoor() == null)
            {
                return;
            }

            EligibilityWeight = PatronWeight;
        }
    }
}
