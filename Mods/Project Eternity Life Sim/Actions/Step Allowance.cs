namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public readonly struct StepAllowance
    {
        public readonly int MinimumSpeedFeet;
        public readonly int DistanceFeet;

        public StepAllowance(int MinimumSpeedFeet, int DistanceFeet)
        {
            this.MinimumSpeedFeet = MinimumSpeedFeet;
            this.DistanceFeet = DistanceFeet;
        }
    }
}
