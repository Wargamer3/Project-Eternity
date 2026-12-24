namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A Leap a spell sets the distance of, in any direction, without a run-up or a check.
    /// </summary>
    public sealed class FixedLeap : EncounterJump
    {
        private readonly int DistanceFeet;

        public FixedLeap(int DistanceFeet)
            : base(false, false, false)
        {
            this.DistanceFeet = DistanceFeet;
        }

        public override JumpOutcome GetOutcome(PlayerCharacter Character, bool Vertical, float RunUpFeet, int Natural)
        {
            return new JumpOutcome(DistanceFeet, DistanceFeet, false, "lands.");
        }
    }
}
