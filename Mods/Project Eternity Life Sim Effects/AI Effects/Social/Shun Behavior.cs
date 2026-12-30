using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A person turns away from someone they don't like, and goes home when they hate them.
    /// </summary>
    public sealed class ShunBehavior : ReactionBehavior
    {
        private const string ShunGoalName = "Shun";
        private const string ShunBehaviorName = "Shun Enemies";
        // How long someone who is scared stays at home.
        private const double HidingHours = 1d;

        public ShunBehavior()
            : base(ShunGoalName, ShunBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            ShunBehavior Clone = new ShunBehavior();
            CopyReaction(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            PlayerCharacter SeenPerson = GetSeenPerson();
            if (SeenPerson != null)
            {
                ListStep.Add(CreateReaction(SeenPerson));
                if (AttitudeRules.GetAttitude(Params.Owner, SeenPerson) == Attitudes.Hostile && HomeWalk.HasHome(Params.Owner))
                {
                    Params.Owner.Agreement.Agree(Params.Owner, StayHomeBehavior.StayHomeBehaviorName, HidingHours);
                }
            }

            return ListStep;
        }

        protected override bool ReactsTo(Attitudes Attitude)
        {
            return Attitude <= Attitudes.Unfriendly;
        }
    }
}
