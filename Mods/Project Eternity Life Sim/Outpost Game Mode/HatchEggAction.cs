using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class HatchEggBehavior : LifeSimBehavior
    {
        public MatchFacts Match;

        public HatchEggBehavior()
            : base("Hatch Egg", "Hatch Egg")
        {
        }

        public override AIBehavior Copy()
        {
            HatchEggBehavior Clone = new HatchEggBehavior();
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
            Outpost Empty = Target();
            if (Empty == null)
            {
                return new List<AutomatedAction>();
            }

            List<AutomatedAction> ListSteps = LifePlan.GoTo(Params.Owner, Empty.Chunk, Empty.Position);
            ListSteps.Add(new HatchEggStep(Params.Owner, Match, Empty));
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
            if (Params == null || Params.Owner == null || Match == null || Match.Eggs <= 0)
            {
                return null;
            }

            return Match.Nearest(Params.Owner.Position, OutpostSide.Empty, false);
        }
    }
}
