namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AISpellWideEstimates
    {
        private int TargetPoints;
        private int MinimumTargetPoints;
        private long SourceLossGoldEstimate;

        public void AddTargetPoints(int Points)
        {
            TargetPoints += Points;
        }

        public void RequireTargetPoints(int MinimumPoints)
        {
            MinimumTargetPoints = MinimumPoints;
        }

        public void SetSourceLossGoldEstimate(long GoldEstimate)
        {
            SourceLossGoldEstimate = GoldEstimate;
        }

        public bool HasEnoughTargetPoints()
        {
            return TargetPoints >= MinimumTargetPoints;
        }

        public long GetSourceLossGoldEstimate()
        {
            return SourceLossGoldEstimate;
        }
    }
}
