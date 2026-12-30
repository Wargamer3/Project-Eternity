namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A guard on duty walks from door to door instead of waiting at the post.
    /// </summary>
    public sealed class PatrolBehavior : StrollBehavior
    {
        private const string PatrolGoalName = "Patrol";
        private const string PatrolBehaviorName = "Patrol";
        // Above the shift of the others, who stay at their post.
        private const int PatrolWeight = 210;

        public PatrolBehavior()
            : base(PatrolGoalName, PatrolBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            PatrolBehavior Clone = new PatrolBehavior();
            CopyStroll(Clone);
            return Clone;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (GuardRules.IsGuardOnDuty(Params.Owner))
            {
                EligibilityWeight = PatrolWeight;
            }
        }
    }
}
