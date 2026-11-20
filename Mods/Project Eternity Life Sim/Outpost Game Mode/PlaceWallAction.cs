using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PlaceWallBehavior : LifeSimBehavior
    {
        public MatchFacts Match;
        public Vector3 Place;

        public PlaceWallBehavior()
            : base("Place Wall", "Place Wall")
        {
        }

        public override AIBehavior Copy()
        {
            PlaceWallBehavior Clone = new PlaceWallBehavior();
            CopyTo(Clone);
            Clone.Match = Match;
            Clone.Place = Place;
            return Clone;
        }

        public override bool Execute(GameTime gameTime, NavMapGameManager Map)
        {
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (!CanAfford())
            {
                return new List<AutomatedAction>();
            }

            List<AutomatedAction> ListSteps = LifePlan.GoTo(Params.Owner, Params.CurrentMapInfo, Place);
            ListSteps.Add(new PlaceDeployableStep(Params.Owner, Match, Params.CurrentMapInfo, Place, "Wall", WorldMarkerKind.Obstacle, Match.WallCost, NavCut.DefaultRadius));
            return StanceSequence.Splice(Params.Owner.Movement.CurrentPose, ListSteps);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (CanAfford() && MatchRole.Accepts(Params.Owner, BehaviorName))
            {
                EligibilityWeight = 1;
            }
            else
            {
                EligibilityWeight = 0;
            }
        }

        bool CanAfford()
        {
            return Params != null && Params.Owner != null && Match != null && Match.Points >= Match.WallCost;
        }
    }
}
