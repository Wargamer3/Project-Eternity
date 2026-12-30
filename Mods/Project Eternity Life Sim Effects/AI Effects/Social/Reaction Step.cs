using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Someone turns to a person who comes near and says a word to them.
    public sealed class ReactionStep : LifeSimStep
    {
        private const double ReactionSeconds = 2d;

        private readonly PlayerCharacter SeenPerson;
        private readonly string MemoryName;
        private readonly double HoursBetween;
        private readonly string Lines;
        private bool HasSpoken;

        public override Pose PoseNeeded => Owner.Movement.CurrentPose;

        public override Pose PoseLeft => Owner.Movement.CurrentPose;

        public ReactionStep(PlayerCharacter Owner, PlayerCharacter SeenPerson, string MemoryName, double HoursBetween, string Lines)
            : base(MemoryName, Owner, ReactionSeconds)
        {
            this.SeenPerson = SeenPerson;
            this.MemoryName = MemoryName;
            this.HoursBetween = HoursBetween;
            this.Lines = Lines;
        }

        public override bool Update(GameTime gameTime)
        {
            if (!HasSpoken)
            {
                HasSpoken = true;
                Owner.Combat.RememberedCreatures.Remember(MemoryName, SeenPerson, Owner.SimHour + HoursBetween);
                SpokenLines.Say(Owner, Lines);
            }

            if (!SocialStep.CanMeet(Owner, SeenPerson))
            {
                return false;
            }

            Conversation.TurnTo(Owner, SeenPerson, gameTime.ElapsedGameTime.TotalSeconds);
            return base.Update(gameTime);
        }

        protected override AutomatedAction Copy()
        {
            return new ReactionStep(Owner, SeenPerson, MemoryName, HoursBetween, Lines);
        }
    }
}
