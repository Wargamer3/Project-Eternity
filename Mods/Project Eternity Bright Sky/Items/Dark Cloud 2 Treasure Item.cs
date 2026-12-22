namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// TRESURE_BOX_ITEM: an item a treasure box may hold, its rank (the common items have the high ones) and how many come at once.
    /// </summary>
    public class DarkCloud2TreasureItem
    {
        public readonly int ItemNumber;
        public readonly int Rank;
        public readonly int Count;

        public DarkCloud2TreasureItem(int ItemNumber, int Rank, int Count)
        {
            this.ItemNumber = ItemNumber;
            this.Rank = Rank;
            this.Count = Count;
        }
    }
}
