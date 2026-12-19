using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One copy of an item in the pack. Its volume is what is left of it: uses for an amulet, ticks for the feather,
    /// otherwise the item's amount (ItemDataToHaveCopy). Heal and drink amounts always come from the item itself.
    /// </summary>
    public class OwnedItem
    {
        private const int AmuletMinimumUses = 3;
        private const int AmuletUseRange = 5;
        private const int FeatherTicksPerDegree = 60;

        public readonly Item Definition;
        public int Volume;

        public OwnedItem(Item Definition, int Volume)
        {
            this.Definition = Definition;
            this.Volume = Volume;
        }

        /// <summary>
        /// A fresh copy: an amulet gets 3 to 7 uses, the feather an angle of 180 to 359 times 60 ticks.
        /// </summary>
        public static OwnedItem CreateFresh(Item Definition, Random ItemRandom)
        {
            int Volume = Definition.Amount;

            if (Definition.IsAmulet())
            {
                Volume = ItemRandom.Next(AmuletUseRange) + AmuletMinimumUses;
            }
            else if (Definition.SpecialEffect == Item.SpecialEffects.SpeedBoost)
            {
                int Angle = ItemRandom.Next(360);
                if (Angle < 180)
                {
                    Angle += 180;
                }

                Volume = Angle * FeatherTicksPerDegree;
            }

            return new OwnedItem(Definition, Volume);
        }
    }
}
