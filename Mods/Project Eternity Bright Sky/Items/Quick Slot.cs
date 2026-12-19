namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the three quick-use slots: an item, how many copies of it, and the volume of the copy used next.
    /// </summary>
    public class QuickSlot
    {
        public Item Definition;
        public int Count;
        public int Volume;

        public bool IsEmpty
        {
            get
            {
                return Definition == null || Count <= 0;
            }
        }

        public void Clear()
        {
            Definition = null;
            Count = 0;
            Volume = 0;
        }

        public void Set(OwnedItem Copy)
        {
            Definition = Copy.Definition;
            Count = 1;
            Volume = Copy.Volume;
        }
    }
}
