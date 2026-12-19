using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Turns on an enemy fighter close by: nothing matters more to a bot than the enemy within SightMeters.
    public class ArenaFightBehavior : LifeSimBehavior
    {
        const int FightWeight = 5;
        const float SightMeters = 12f;
        const double GiveUpSeconds = 6d;

        public ArenaFightBehavior()
            : base("Arena Fight", "Arena Fight")
        {
        }

        public override AIBehavior Copy()
        {
            ArenaFightBehavior Clone = new ArenaFightBehavior();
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

            ArenaFighter Enemy = ArenaBotAI.GetNearestEnemyAI(Map.Arena.Match, Bot, SightMeters * PracticeMath.UnitsPerMeter, false);
            if (Enemy != null)
            {
                ListSteps.Add(new ArenaChaseStep(Params.Owner, Bot, Enemy, GiveUpSeconds));
            }

            return ListSteps;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            ArenaFighter Bot = ArenaBotAI.GetBotAI(Map, Params.Owner);
            if (Bot == null || !MatchRole.Accepts(Params.Owner, BehaviorName) || ArenaBotAI.GetNearestEnemyAI(Map.Arena.Match, Bot, SightMeters * PracticeMath.UnitsPerMeter, false) == null)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = FightWeight;
            }
        }
    }
}
