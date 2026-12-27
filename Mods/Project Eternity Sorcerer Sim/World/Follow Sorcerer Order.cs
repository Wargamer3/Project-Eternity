using System.Collections.Generic;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The standing order of a favorite creature in the world: it has nothing to do but walk with its sorcerer.
    /// </summary>
    public sealed class FollowSorcererOrder : LifeSimBehavior
    {
        public const string FollowGoal = "Follow Sorcerer";
        private const string BehaviorName = "Follow Sorcerer";

        private readonly WalkingFavorite Follower;

        public FollowSorcererOrder(WalkingFavorite Follower)
            : base(FollowGoal, BehaviorName)
        {
            this.Follower = Follower;
        }

        public override AIBehavior Copy()
        {
            FollowSorcererOrder Clone = new FollowSorcererOrder(Follower);
            CopyTo(Clone);
            return Clone;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 1;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            ListStep.Add(new WalkWithSorcerer(Follower.Body, Follower.Way));
            return ListStep;
        }
    }
}
