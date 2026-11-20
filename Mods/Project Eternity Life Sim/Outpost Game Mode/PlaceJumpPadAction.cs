using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PlaceJumpPadBehavior : SpendBehavior
    {
        public Vector3 LinkEnd;
        protected override WorldMarkerKind MarkerKind
        {
            get
            {
                return WorldMarkerKind.Object;
            }
        }

        public PlaceJumpPadBehavior()
            : base("Place Jump Pad", "Jump Pad")
        {
        }

        public override AIBehavior Copy()
        {
            PlaceJumpPadBehavior Clone = new PlaceJumpPadBehavior();
            CopyTo(Clone);
            Clone.Match = Match;
            Clone.Place = Place;
            Clone.LinkEnd = LinkEnd;
            return Clone;
        }

        protected override int CostOf(MatchFacts Match)
        {
            return Match.JumpPadCost;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            if (!CanAfford())
            {
                return new List<AutomatedAction>();
            }

            return DeployablePlan.Build(Params.Owner, Match, Place, TagName, MarkerKind, CostOf(Match), 0f, true, Traversal.JumpPad, LinkEnd);
        }
    }
}
