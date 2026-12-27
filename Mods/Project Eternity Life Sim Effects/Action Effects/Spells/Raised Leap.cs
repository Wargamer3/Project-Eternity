namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A vertical Leap that takes more time than usual, which goes several times as high.
    /// </summary>
    public sealed class RaisedLeap : EncounterJump
    {
        private readonly int HeightMultiplier;

        public RaisedLeap(int HeightMultiplier)
            : base(false, false, false)
        {
            this.HeightMultiplier = HeightMultiplier;
        }

        public override JumpOutcome GetOutcome(PlayerCharacter Character, bool Vertical, float RunUpFeet, int Natural)
        {
            JumpOutcome UsualLeap = new JumpRules(EncounterJumpEffect.Jumps.Leap).GetOutcome(Character, true, RunUpFeet, Natural);
            return new JumpOutcome(UsualLeap.HorizontalFeet, UsualLeap.VerticalFeet * HeightMultiplier, false, UsualLeap.Result);
        }
    }
}
