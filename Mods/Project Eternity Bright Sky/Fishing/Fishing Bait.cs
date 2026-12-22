namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The thirteen baits (esa_info of fishing.cpp), in the order of the fish's tastes: the item's number and how far away a fish notices it.
    /// </summary>
    public class FishingBait
    {
        public const int BaitCount = 13;
        public const int NoBait = -1;
        private const float UsualRadius = 25f;
        private const float EvyRadius = 50f;
        private const float PetiteFishRadius = 40f;

        public static readonly FishingBait[] ArrayBait =
        {
            new FishingBait(193, EvyRadius),
            new FishingBait(197, UsualRadius),
            new FishingBait(199, UsualRadius),
            new FishingBait(166, UsualRadius),
            new FishingBait(167, UsualRadius),
            new FishingBait(168, UsualRadius),
            new FishingBait(169, UsualRadius),
            new FishingBait(170, UsualRadius),
            new FishingBait(186, UsualRadius),
            new FishingBait(187, UsualRadius),
            new FishingBait(188, UsualRadius),
            new FishingBait(189, UsualRadius),
            new FishingBait(190, PetiteFishRadius)
        };

        public readonly int ItemNumber;
        public readonly float Radius;

        public FishingBait(int ItemNumber, float Radius)
        {
            this.ItemNumber = ItemNumber;
            this.Radius = Radius;
        }

        /// <summary>
        /// The bait of that item; NoBait for any other item.
        /// </summary>
        public static int Find(int ItemNumber)
        {
            for (int B = 0; B < ArrayBait.Length; ++B)
            {
                if (ArrayBait[B].ItemNumber == ItemNumber)
                {
                    return B;
                }
            }

            return NoBait;
        }
    }
}
