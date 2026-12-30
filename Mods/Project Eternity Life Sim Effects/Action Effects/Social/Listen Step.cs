using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Someone waits for the person who called them, then listens to what they say.
    public sealed class ListenStep : LifeSimStep
    {
        private const string StepName = "Listen";

        private readonly Conversation Talk;
        private readonly double LongestSeconds;

        public override Pose PoseNeeded => Owner.Movement.CurrentPose;

        public override Pose PoseLeft => Owner.Movement.CurrentPose;

        public ListenStep(PlayerCharacter Owner, Conversation Talk, double LongestSeconds)
            : base(StepName, Owner, LongestSeconds)
        {
            this.Talk = Talk;
            this.LongestSeconds = LongestSeconds;
        }

        public override bool Update(GameTime gameTime)
        {
            if (!Talk.GoesOn())
            {
                return false;
            }

            Conversation.TurnTo(Owner, Talk.Speaker, gameTime.ElapsedGameTime.TotalSeconds);
            return base.Update(gameTime);
        }

        protected override void OnFinished()
        {
            Talk.End();
        }

        public override void OnCancel()
        {
            Talk.End();
        }

        protected override AutomatedAction Copy()
        {
            return new ListenStep(Owner, Talk, LongestSeconds);
        }
    }
}
