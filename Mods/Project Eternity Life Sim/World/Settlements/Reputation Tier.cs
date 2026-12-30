namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the seven opinions a group can have of the household, and what still changes it: a lesser favor or disservice counts for nothing.
    public sealed class ReputationTier
    {
        public enum Tiers { Hunted, Hated, Disliked, Ignored, Liked, Admired, Revered }

        public readonly Tiers Tier;
        public readonly int LowestPoints;
        public readonly int SmallestFavorPoints;
        public readonly int SmallestDisservicePoints;
        // How many steps better or worse the attitude of the people of the group is.
        public readonly int AttitudeSteps;

        public ReputationTier(Tiers Tier, int LowestPoints, int SmallestFavorPoints, int SmallestDisservicePoints, int AttitudeSteps)
        {
            this.Tier = Tier;
            this.LowestPoints = LowestPoints;
            this.SmallestFavorPoints = SmallestFavorPoints;
            this.SmallestDisservicePoints = SmallestDisservicePoints;
            this.AttitudeSteps = AttitudeSteps;
        }

        public bool IsChangedBy(int DeedPoints)
        {
            if (DeedPoints > 0)
            {
                return DeedPoints >= SmallestFavorPoints;
            }

            return -DeedPoints >= SmallestDisservicePoints;
        }
    }
}
