namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The rows of the executable's FishParam and EsaInfo: the fish by their number in fishing.cfg, 0 standing for no fish at all, and the baits
    /// and lures in the order of a kind's affinities.
    /// </summary>
    public static class DarkCloud2FishTable
    {
        public const int KindNothing = 0;

        /// <summary>
        /// The sword fish the Emperor of the swamp eats, which only the scene uses, and the bait that lures the Emperor.
        /// </summary>
        public const int KindMardanGarayan = 7;
        public const int BaitCount = 18;
        public const int FirstLure = 14;

        /// <summary>
        /// GetTimeBand: the hour each part of the day starts at.
        /// </summary>
        private const float MorningStart = 6f;
        private const float DayStart = 9f;
        private const float EveningStart = 17f;
        private const float NightStart = 21f;
        private const int BandMorning = 0;
        private const int BandDay = 1;
        private const int BandEvening = 2;
        private const int BandNight = 3;

        private static readonly DarkCloud2FishKind[] ArrayKind =
            {
                new DarkCloud2FishKind("f00", 0, 0f, 0f, 0f, 0f, 0f, 0f, "000000000000000000", "0000", 0, new int[] { 0, 0, 0, 0, 0 }),
                new DarkCloud2FishKind("f19", 310, 145f, 50f, 80f, 60f, 0.8f, 0.8f, "111101120011100000", "2212", 1450, new int[] { 12, 8, 8, 7, 6 }),
                new DarkCloud2FishKind("f01", 320, 89f, 50f, 106f, 60f, 1f, 1f, "111101222011000000", "1222", 890, new int[] { 6, 6, 5, 13, 4 }),
                new DarkCloud2FishKind("f02", 321, 98f, 60f, 120f, 50f, 1.2f, 1.2f, "111101111001122120", "1212", 980, new int[] { 5, 4, 6, 10, 9 }),
                new DarkCloud2FishKind("f03", 322, 130f, 50f, 130f, 45f, 1.1f, 1.1f, "111101220022200000", "2112", 1300, new int[] { 3, 4, 13, 20, 3 }),
                new DarkCloud2FishKind("f04", 323, 175f, 80f, 145f, 60f, 1.5f, 1.5f, "111101002000020020", "2100", 1750, new int[] { 7, 6, 5, 9, 10 }),
                new DarkCloud2FishKind("f05", 324, 145f, 60f, 100f, 50f, 1.3f, 1.3f, "111101010000022220", "1212", 1450, new int[] { 6, 7, 6, 11, 5 }),
                new DarkCloud2FishKind("f06", 325, 105f, 40f, 80f, 80f, 4f, 1.5f, "000020000000000000", "0311", 1050, new int[] { 8, 6, 11, 15, 7 }),
                new DarkCloud2FishKind("f07", 326, 100f, 40f, 50f, 30f, 0.5f, 0.5f, "111101220022200000", "2222", 1000, new int[] { 11, 5, 6, 10, 6 }),
                new DarkCloud2FishKind("f08", 327, 100f, 40f, 65f, 40f, 1f, 1f, "111101222002220000", "2222", 1000, new int[] { 10, 6, 6, 10, 9 }),
                new DarkCloud2FishKind("f10", 328, 105f, 60f, 90f, 60f, 1.4f, 1.4f, "000000000200000000", "1013", 1050, new int[] { 13, 8, 5, 10, 6 }),
                new DarkCloud2FishKind("f11", 329, 100f, 40f, 80f, 60f, 0.9f, 0.9f, "111101212012200000", "1212", 1000, new int[] { 8, 10, 8, 10, 6 }),
                new DarkCloud2FishKind("f12", 330, 100f, 40f, 50f, 20f, 0.7f, 0.7f, "111101200001000000", "2200", 1000, new int[] { 12, 6, 9, 11, 5 }),
                new DarkCloud2FishKind("f13", 331, 80f, 50f, 80f, 40f, 0.8f, 0.8f, "111101222022220000", "2222", 800, new int[] { 6, 10, 12, 10, 4 }),
                new DarkCloud2FishKind("f14", 332, 105f, 50f, 106f, 50f, 1.4f, 1.4f, "111101000000020120", "2020", 1050, new int[] { 12, 7, 8, 9, 6 }),
                new DarkCloud2FishKind("f15", 333, 100f, 40f, 50f, 30f, 0.8f, 0.8f, "000000000000002120", "2221", 1000, new int[] { 9, 8, 8, 10, 7 }),
                new DarkCloud2FishKind("f16", 334, 100f, 50f, 80f, 60f, 1f, 1f, "111101000012220000", "1222", 1000, new int[] { 9, 11, 8, 12, 8 }),
                new DarkCloud2FishKind("f17", 335, 100f, 40f, 50f, 30f, 0.7f, 0.7f, "111101121011100000", "2122", 1000, new int[] { 10, 7, 7, 9, 6 }),
                new DarkCloud2FishKind("f18", 336, 105f, 80f, 90f, 70f, 2f, 2f, "000000000000000002", "3101", 1050, new int[] { 13, 8, 9, 13, 6 })
            };

        private static readonly int[] ArrayBaitItem = { 0x11F, 0x120, 0x121, 0x122, 0x123, 0x124, 0x138, 0x139, 0x13A, 0x13B, 0x13C, 0x13D, 0x13E, 0x13F,
            0x179, 0x17A, 0x17B, 0x17C };

        /// <summary>
        /// The kind of a number, or null.
        /// </summary>
        public static DarkCloud2FishKind GetKind(int KindNumber)
        {
            if (KindNumber <= KindNothing || KindNumber >= ArrayKind.Length)
            {
                return null;
            }

            return ArrayKind[KindNumber];
        }

        /// <summary>
        /// GetBreedFishInfoData: the kind of a fish item, or null.
        /// </summary>
        public static DarkCloud2FishKind GetKindOfItem(int ItemNumber)
        {
            return GetKind(GetKindNumberOfItem(ItemNumber));
        }

        public static int GetKindNumberOfItem(int ItemNumber)
        {
            for (int K = KindNothing + 1; K < ArrayKind.Length; ++K)
            {
                if (ArrayKind[K].ItemNumber == ItemNumber)
                {
                    return K;
                }
            }

            return KindNothing;
        }

        /// <summary>
        /// The place of a bait or a lure among the affinities, or -1.
        /// </summary>
        public static int GetBait(int ItemNumber)
        {
            for (int B = 0; B < ArrayBaitItem.Length; ++B)
            {
                if (ArrayBaitItem[B] == ItemNumber)
                {
                    return B;
                }
            }

            return -1;
        }

        public static int GetTimeBand(float Hour)
        {
            if (Hour < MorningStart || Hour >= NightStart)
            {
                return BandNight;
            }

            if (Hour < DayStart)
            {
                return BandMorning;
            }

            if (Hour < EveningStart)
            {
                return BandDay;
            }

            return BandEvening;
        }
    }
}
