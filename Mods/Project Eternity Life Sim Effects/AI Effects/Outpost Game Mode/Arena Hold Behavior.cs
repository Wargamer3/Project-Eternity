using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A bot in a match with nothing to do waits a second and chooses again, instead of the long idle wait of town life.
    public class ArenaHoldBehavior : LifeSimBehavior
    {
        const int HoldWeight = 1;
        const double HoldSeconds = 1d;

        public ArenaHoldBehavior()
            : base("Arena Hold", "Arena Hold")
        {
        }

        public override AIBehavior Copy()
        {
            ArenaHoldBehavior Clone = new ArenaHoldBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            ListSteps.Add(new WaitAction(Params.Owner, HoldSeconds));
            return ListSteps;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (ArenaBotAI.GetBotAI(Map, Params.Owner) == null)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = HoldWeight;
            }
        }
    }
}
