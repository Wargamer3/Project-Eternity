namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where a villager of a town belongs (EditCharaData, which overwrites the cfg's): the plot of its house (character_no), the element of
    /// that part that is the villager (model_no, the element whose number is 40 plus the villager's), and whether it keeps off the town while
    /// its house is whole and the house's completion event has not run (hide_when_complete).
    /// </summary>
    public class GeoramaVillagerHome
    {
        public const int NoHouse = -1;

        public readonly int Plot;
        public readonly int ElementSlot;
        public readonly bool IsHiddenWhenComplete;

        public GeoramaVillagerHome(int Plot, int ElementSlot, bool IsHiddenWhenComplete)
        {
            this.Plot = Plot;
            this.ElementSlot = ElementSlot;
            this.IsHiddenWhenComplete = IsHiddenWhenComplete;
        }
    }
}
