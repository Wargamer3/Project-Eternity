namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A kind of Dark Cloud 2's fish: its row of the fishing game (FISH_PARAM), sizes in centimetres, and its row of fishdat.cfg
    /// (CDataBreedFish), what it is worth in the aquarium and in the races.
    /// </summary>
    public class DarkCloud2FishKind
    {
        /// <summary>
        /// FISH_AFFINITY: how much the kind likes a bait or an hour of the day.
        /// </summary>
        public enum Affinities { None, Low, Normal, High }

        public readonly string FileName;
        public readonly int ItemNumber;

        /// <summary>
        /// The size its model is made at.
        /// </summary>
        public readonly float BaseSize;
        public readonly float MinimumSize;
        public readonly float MaximumSize;
        public readonly float WeightRate;
        public readonly float PointRate;
        public readonly float PullRate;
        private readonly string BaitAffinities;
        private readonly string TimeAffinities;

        /// <summary>
        /// CDataBreedFish: the size, then what the fish starts with in each racing ability, in the order of DarkCloud2Fish.Stats.
        /// </summary>
        public readonly int BreedSize;
        public readonly int[] ArrayStat;

        public DarkCloud2FishKind(string FileName, int ItemNumber, float BaseSize, float MinimumSize, float MaximumSize, float WeightRate, float PointRate,
            float PullRate, string BaitAffinities, string TimeAffinities, int BreedSize, int[] ArrayStat)
        {
            this.FileName = FileName;
            this.ItemNumber = ItemNumber;
            this.BaseSize = BaseSize;
            this.MinimumSize = MinimumSize;
            this.MaximumSize = MaximumSize;
            this.WeightRate = WeightRate;
            this.PointRate = PointRate;
            this.PullRate = PullRate;
            this.BaitAffinities = BaitAffinities;
            this.TimeAffinities = TimeAffinities;
            this.BreedSize = BreedSize;
            this.ArrayStat = ArrayStat;
        }

        public Affinities GetBaitAffinity(int Bait)
        {
            return (Affinities)(BaitAffinities[Bait] - '0');
        }

        public Affinities GetTimeAffinity(int TimeBand)
        {
            return (Affinities)(TimeAffinities[TimeBand] - '0');
        }
    }
}
