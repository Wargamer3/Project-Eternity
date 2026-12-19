using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Goes after the nearest creature guarding an enemy outpost, to empty the outpost.
    public class KillCreatureBehavior : LifeSimBehavior
    {
        const int KillWeight = 3;
        const double GiveUpSeconds = 15d;

        public KillCreatureBehavior()
            : base("Kill Creature", "Kill Creature")
        {
        }

        public override AIBehavior Copy()
        {
            KillCreatureBehavior Clone = new KillCreatureBehavior();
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

            ArenaFighter Guardian = ArenaBotAI.GetNearestEnemyAI(Map.Arena.Match, Bot, float.MaxValue, true);
            if (Guardian != null)
            {
                ListSteps.Add(new ArenaChaseStep(Params.Owner, Bot, Guardian, GiveUpSeconds));
            }

            return ListSteps;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            ArenaFighter Bot = ArenaBotAI.GetBotAI(Map, Params.Owner);
            if (Bot == null || !MatchRole.Accepts(Params.Owner, BehaviorName) || ArenaBotAI.GetNearestEnemyAI(Map.Arena.Match, Bot, float.MaxValue, true) == null)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = KillWeight;
            }
        }
    }
}
