using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The seconds the pack's ice and fish live through (CMenuItemStep). They only pass while a menu is open or Toan walks in a town, never while
    /// a floor is played.
    /// </summary>
    public class ItemAging
    {
        private const int TicksPerSecond = 60;
        private const int CellsPerRow = 5;
        private const int FullFreshness = 100;

        private readonly ItemPack Pack;
        private int Ticks;

        public ItemAging(ItemPack Pack)
        {
            this.Pack = Pack;
            Ticks = 0;
        }

        /// <summary>
        /// LoopStep: one tick of a menu or of a town.
        /// </summary>
        public void Step()
        {
            ++Ticks;
            if (Ticks >= TicksPerSecond)
            {
                Ticks = 0;
                Age(1);
            }
        }

        /// <summary>
        /// CheckItemVolume: what melts loses its seconds first and keeps the four cells around it fresh, then the rest rots where nothing melts beside it.
        /// </summary>
        public void Age(int Seconds)
        {
            int[] ArrayFreshness = new int[ItemPack.MaximumSize];
            for (int C = 0; C < Pack.Size; ++C)
            {
                OwnedItem Copy = Pack.ArrayItem[C];
                if (Copy == null || Copy.Definition.AgingRule != Item.AgingRules.Melts)
                {
                    continue;
                }

                int Column = C % CellsPerRow;
                KeepFresh(ArrayFreshness, C - CellsPerRow);
                KeepFresh(ArrayFreshness, C + CellsPerRow);
                if (Column != 0)
                {
                    KeepFresh(ArrayFreshness, C - 1);
                }

                if (Column != CellsPerRow - 1)
                {
                    KeepFresh(ArrayFreshness, C + 1);
                }

                Wear(C, Seconds);
            }

            for (int C = 0; C < Pack.Size; ++C)
            {
                OwnedItem Copy = Pack.ArrayItem[C];
                if (Copy != null && Copy.Definition.AgingRule == Item.AgingRules.Rots)
                {
                    Wear(C, Seconds * (FullFreshness - ArrayFreshness[C]) / FullFreshness);
                }
            }
        }

        private static void KeepFresh(int[] ArrayFreshness, int Cell)
        {
            if (Cell >= 0 && Cell < ArrayFreshness.Length)
            {
                ArrayFreshness[Cell] = FullFreshness;
            }
        }

        private void Wear(int Cell, int Seconds)
        {
            OwnedItem Copy = Pack.ArrayItem[Cell];
            Copy.Volume -= Seconds;
            if (Copy.Volume > 0)
            {
                return;
            }

            Pack.ArrayItem[Cell] = null;
            string AgedItemPath = Copy.Definition.AgedItemPath;
            if (AgedItemPath.Length > 0 && File.Exists(Item.ContentPath + AgedItemPath + Item.FileExtension))
            {
                Item AgedItem = new Item(AgedItemPath);
                Pack.ArrayItem[Cell] = new OwnedItem(AgedItem, AgedItem.Amount);
            }
        }
    }
}
