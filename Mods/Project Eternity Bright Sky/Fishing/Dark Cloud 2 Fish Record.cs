namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The best catches of a kind of fish (FISH_RECORD): sizes in centimetres, weights in grams, and how many were caught.
    /// </summary>
    public class DarkCloud2FishRecord
    {
        private const int CountLimit = 999999;

        public readonly int ItemNumber;
        public float Size;
        public float PreviousSize;
        public float Weight;
        public float PreviousWeight;
        public int Count;

        public DarkCloud2FishRecord(int ItemNumber)
        {
            this.ItemNumber = ItemNumber;
            Size = 0f;
            PreviousSize = 0f;
            Weight = 0f;
            PreviousWeight = 0f;
            Count = 0;
        }

        /// <summary>
        /// CheckRecordFish.
        /// </summary>
        public void Add(float CaughtSize, float CaughtWeight)
        {
            if (Size < CaughtSize)
            {
                PreviousSize = Size;
                Size = CaughtSize;
            }

            if (Weight < CaughtWeight)
            {
                PreviousWeight = Weight;
                Weight = CaughtWeight;
            }

            if (Count < CountLimit)
            {
                ++Count;
            }
        }
    }
}
