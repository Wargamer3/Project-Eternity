using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Stands by someone until they move away, or until nothing is owed to them anymore.
    public sealed class StayBesideStep : LifeSimStep
    {
        private const string StepName = "Stay beside";
        private const double LongestSeconds = 3600d;

        private readonly PlayerCharacter Leader;
        private readonly float LongestMeters;

        public override Pose PoseNeeded => Owner.Movement.CurrentPose;

        public override Pose PoseLeft => Owner.Movement.CurrentPose;

        public StayBesideStep(PlayerCharacter Owner, PlayerCharacter Leader, float LongestMeters)
            : base(StepName, Owner, LongestSeconds)
        {
            this.Leader = Leader;
            this.LongestMeters = LongestMeters;
        }

        public override bool Update(GameTime gameTime)
        {
            if (!Owner.Agreement.IsOwedTo(Leader) || Leader.SharedMapContex.CurrentMapInfo == null || GuardRules.GetDistance(Owner, Leader) > LongestMeters * PracticeMath.UnitsPerMeter)
            {
                return false;
            }

            return base.Update(gameTime);
        }

        protected override AutomatedAction Copy()
        {
            return new StayBesideStep(Owner, Leader, LongestMeters);
        }
    }
}
