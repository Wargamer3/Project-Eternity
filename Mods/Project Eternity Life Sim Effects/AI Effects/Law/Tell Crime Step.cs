using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The witness tells what they saw.
    public sealed class TellCrimeStep : LifeSimStep
    {
        private const string StepName = "Tell";
        private const double TellSeconds = 3d;

        private readonly string Lines;
        private bool HasSpoken;

        public TellCrimeStep(PlayerCharacter Owner, string Lines)
            : base(StepName, Owner, TellSeconds)
        {
            this.Lines = Lines;
        }

        public override bool Update(GameTime gameTime)
        {
            if (!HasSpoken)
            {
                HasSpoken = true;
                SpokenLines.Say(Owner, Lines);
            }

            return base.Update(gameTime);
        }

        protected override void OnFinished()
        {
            Law.Tell(WorkSchedule.GetPerson(Owner));
        }

        public override void OnCancel()
        {
        }

        protected override AutomatedAction Copy()
        {
            return new TellCrimeStep(Owner, Lines);
        }
    }
}
