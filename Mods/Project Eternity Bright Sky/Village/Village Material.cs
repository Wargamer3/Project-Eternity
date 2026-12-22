namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// PARTS_MATERIAL: an item a village part is made from, and how many of it.
    /// </summary>
    public class VillageMaterial
    {
        public readonly int ItemNumber;
        public readonly int Count;

        public VillageMaterial(int ItemNumber, int Count)
        {
            this.ItemNumber = ItemNumber;
            this.Count = Count;
        }
    }
}
