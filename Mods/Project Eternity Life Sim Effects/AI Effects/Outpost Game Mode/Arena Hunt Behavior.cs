using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // With nothing better to do, a bot heads for the nearest enemy fighter anywhere on the map. The chase is short, so the
    // bot chooses again on the way.
    public class ArenaHuntBehavior : LifeSimBehavior
    {
        const int HuntWeight = 2;
        const double GiveUpSeconds = 4d;

        public ArenaHuntBehavior()
            : base("Arena Hunt", "Arena Hunt")
        {
        }

        public override AIBehavior Copy()
        {
            ArenaHuntBehavior Clone = new ArenaHuntBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            ArenaFighter Bot = ArenaBotAI.GetBotAI(Map, Params.Owner);
            if (Bot == null)
            {
                return ListSteps;
            }

            ArenaFighter Enemy = ArenaBotAI.GetNearestEnemyAI(Map.Arena.Match, Bot, float.MaxValue, false);
            if (Enemy != null)
            {
                ListSteps.Add(new ArenaChaseStep(Params.Owner, Bot, Enemy, GiveUpSeconds));
            }

            return ListSteps;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            ArenaFighter Bot = ArenaBotAI.GetBotAI(Map, Params.Owner);
            if (Bot == null || !MatchRole.Accepts(Params.Owner, BehaviorName) || ArenaBotAI.GetNearestEnemyAI(Map.Arena.Match, Bot, float.MaxValue, false) == null)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = HuntWeight;
            }
        }
    }
}
