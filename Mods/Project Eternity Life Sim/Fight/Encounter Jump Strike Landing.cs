namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>Waits for the Strike made at the landing of a jump, then ends the jump.</summary>
    public sealed class EncounterJumpStrikeLanding : EncounterSequence
    {
        private readonly EncounterJumpStep JumpStep;
        private readonly EncounterStrike LandingStrike;

        public EncounterJumpStrikeLanding(EncounterJumpStep JumpStep, EncounterStrike LandingStrike)
        {
            this.JumpStep = JumpStep;
            this.LandingStrike = LandingStrike;
        }

        public override void PlayStages()
        {
            if (LandingStrike.IsComplete)
            {
                JumpStep.FinishJumpAfterStrike();
                IsComplete = true;
            }
            else
            {
                JumpStep.HoldLanding();
            }
        }
    }
}
