using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class KillCreatureBehavior : LifeSimBehavior
    {
        public MatchFacts Match;

        public KillCreatureBehavior()
            : base("Kill Creature", "Kill Creature")
        {
        }

        public override AIBehavior Copy()
        {
            KillCreatureBehavior Clone = new KillCreatureBehavior();
            CopyTo(Clone);
            Clone.Match = Match;
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            Outpost Enemy = Target();
            if (Enemy == null)
            {
                return new List<AutomatedAction>();
            }

            List<AutomatedAction> ListSteps = LifePlan.GoTo(Params.Owner, Enemy.Chunk, Enemy.Position);
            ListSteps.Add(new KillCreatureStep(Params.Owner, Enemy));
            return StanceSequence.Splice(Params.Owner.Movement.CurrentPose, ListSteps);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Target() == null || !MatchRole.Accepts(Params.Owner, BehaviorName))
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = 1;
            }
        }

        Outpost Target()
        {
            if (Params == null || Params.Owner == null || Match == null)
            {
                return null;
            }

            return Match.Nearest(Params.Owner.Position, OutpostSide.Enemy, true);
        }
    }
}
