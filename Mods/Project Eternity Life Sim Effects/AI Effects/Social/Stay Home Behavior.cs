using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Someone who agreed to stay out of the way goes home and stays there until the agreement ends.
    /// </summary>
    public sealed class StayHomeBehavior : LifeSimBehavior
    {
        private const string StayHomeGoalName = "Stay Home";
        public const string StayHomeBehaviorName = "Stay Home";
        private const double StaySeconds = 4d;
        // Above a shift.
        private const int AgreementWeight = 300;

        public StayHomeBehavior()
            : base(StayHomeGoalName, StayHomeBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            StayHomeBehavior Clone = new StayHomeBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Resident = Params.Owner;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            if (!HomeWalk.IsHome(Resident))
            {
                HomeWalk.AppendSteps(Resident, ListStep);
            }

            ListStep.Add(new WaitAction(Resident, StaySeconds));
            return StanceSequence.Splice(Resident.Movement.CurrentPose, ListStep);
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (Params.Owner.Agreement.IsBoundTo(BehaviorName) && HomeWalk.HasHome(Params.Owner))
            {
                EligibilityWeight = AgreementWeight;
            }
        }
    }
}
