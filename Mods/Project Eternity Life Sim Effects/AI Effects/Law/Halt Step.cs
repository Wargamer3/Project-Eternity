using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The guard stands in front of someone and waits for what they choose. Someone who walks away, or who won't answer, refuses.
    public sealed class HaltStep : LifeSimStep
    {
        private const string StepName = "Halt";
        private const double LongestSeconds = 60d;
        private const float LeaveMeters = 5f;

        private readonly PlayerCharacter Suspect;
        private readonly string HaltLines;
        private ArrestQuestion Question;

        public override Pose PoseNeeded => Owner.Movement.CurrentPose;

        public override Pose PoseLeft => Owner.Movement.CurrentPose;

        public HaltStep(PlayerCharacter Owner, PlayerCharacter Suspect, string HaltLines)
            : base(StepName, Owner, LongestSeconds)
        {
            this.Suspect = Suspect;
            this.HaltLines = HaltLines;
        }

        public override bool Update(GameTime gameTime)
        {
            if (Question == null)
            {
                SpokenLines.Say(Owner, HaltLines);
                Question = new ArrestQuestion(Owner, Suspect);
                Question.Ask();
            }

            if (Question.IsAnswered || Owner.Combat.CombatEncounter != null)
            {
                return false;
            }

            if (GuardRules.GetDistance(Owner, Suspect) > PracticeMath.UnitsPerMeter * LeaveMeters || !Question.IsShown())
            {
                Question.Refuse();
                return false;
            }

            Conversation.TurnTo(Owner, Suspect, gameTime.ElapsedGameTime.TotalSeconds);
            return base.Update(gameTime);
        }

        protected override void OnFinished()
        {
            Question.Refuse();
        }

        public override void OnCancel()
        {
        }

        protected override AutomatedAction Copy()
        {
            return new HaltStep(Owner, Suspect, HaltLines);
        }
    }
}
