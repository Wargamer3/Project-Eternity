using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The standing order of a character taken through a dungeon: it stays behind the one its group follows.
    public sealed class DungeonFollowOrder : LifeSimBehavior
    {
        const string FollowGoal = "Follow";
        // From how far it runs.
        const float RunDistance = 5f * PracticeMath.UnitsPerMeter;

        readonly DungeonMember Follower;

        public DungeonFollowOrder(DungeonMember Follower)
            : base(FollowGoal, "Follow Dungeon Group")
        {
            this.Follower = Follower;
        }

        public override AIBehavior Copy()
        {
            DungeonFollowOrder Clone = new DungeonFollowOrder(Follower);
            CopyTo(Clone);
            return Clone;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 1;
        }

        public override bool Tracks(out Vector3 Point)
        {
            Point = Vector3.Zero;
            if (!Follower.HasStandPoint)
            {
                return false;
            }

            Point = ArenaGround.GetLocalPosition(Follower.Body, Follower.StandPoint);
            return true;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            Vector3 Point;
            if (!Tracks(out Point))
            {
                return ListStep;
            }

            PlayerCharacter Body = Follower.Body;
            MapInfo Here = Body.SharedMapContex.CurrentMapInfo;
            List<PathSegment> ListWay = WorldStream.DungeonPlaces.GetWay(Body, Here, Point);
            if (ListWay.Count > 0)
            {
                GroundGait.Apply(ListWay, Vector3.Distance(Body.Position, Point) > RunDistance, Body.Movement.Body);
                ListStep.Add(new FollowPath(Body, ListWay, Here));
            }

            return ListStep;
        }
    }
}
