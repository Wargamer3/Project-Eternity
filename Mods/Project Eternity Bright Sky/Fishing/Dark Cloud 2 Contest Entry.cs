namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish entered in the fishing contest (FISH_TOURNAMENT_ENTRY): what it is, its size in tenths of a millimetre and its weight in grams.
    /// </summary>
    public class DarkCloud2ContestEntry
    {
        public readonly int ItemNumber;
        public readonly int Size;
        public readonly int Weight;

        public DarkCloud2ContestEntry(int ItemNumber, int Size, int Weight)
        {
            this.ItemNumber = ItemNumber;
            this.Size = Size;
            this.Weight = Weight;
        }
    }
}
