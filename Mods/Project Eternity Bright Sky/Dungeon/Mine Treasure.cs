namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The treasure boxes of the four dead ends of the Zelmite Mine: their rooms' scripts keep in a counter which ones the party has opened (program 1100).
    /// </summary>
    public static class MineTreasure
    {
        private const int OpenedCounter = 17;
        private const int LastRowBox = 6;
        private static readonly int[] ArrayItem = { 207, 198, 206, 199, 209, 203, 173, 189, 189 };

        /// <summary>
        /// The item of a box is the party's: its bit, the next one for the second box of the same item.
        /// </summary>
        public static void SetTaken(StoryEventPlayer StoryEvents, int ItemNumber)
        {
            int OpenedBits = StoryEvents.GetCounter(OpenedCounter);
            for (int I = 0; I < ArrayItem.Length; ++I)
            {
                int Bit = 1 << GetBit(I);
                if (ArrayItem[I] == ItemNumber && (OpenedBits & Bit) == 0)
                {
                    StoryEvents.SetCounter(OpenedCounter, OpenedBits | Bit);
                    return;
                }
            }
        }

        /// <summary>
        /// The bit after the first seven boxes' is not used.
        /// </summary>
        private static int GetBit(int BoxIndex)
        {
            if (BoxIndex > LastRowBox)
            {
                return BoxIndex + 1;
            }

            return BoxIndex;
        }
    }
}
