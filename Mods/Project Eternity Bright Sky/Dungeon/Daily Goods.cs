using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The one more thing each item shop sells, after the fan patch Dark Cloud Enhanced (DailyShopItem.cs): it changes with the town's day, over a round of
    /// five days that begins elsewhere in each shop.
    /// </summary>
    public static class DailyGoods
    {
        private enum GoodsKinds { Keys, Gems, Food, Remedies, Weapons }

        private const int KindCount = 5;
        private const int SeedPerDay = 31;

        private static readonly string[] ArrayGem = { "Garnet", "Amethyst", "Aquamarine", "Diamond", "Emerald", "Pearl", "Ruby", "Peridot", "Sapphire", "Opal", "Topaz",
            "Turquoise" };

        private static readonly string[] ArrayFood = { "Carrot", "Minon", "Battan", "Mimi", "Prickly", "Evy", "Poisonous Apple", "Potato cake" };

        private static readonly string[] ArrayRemedy = { "Anti-Freeze Amulet", "Anti-Curse Amulet", "Anti-Goo Amulet", "Antidote Amulet", "Stamina Drink", "Mighty Healing" };
        private const string KeyName = "Treasure Chest Key";

        /// <summary>
        /// The shop with the goods of the day at its end. The one the dungeon file holds is left as it is, as is a shop with no room or that already sells
        /// it. LastFloor is the deepest of the dungeon whose weapons are sold.
        /// </summary>
        public static DungeonShop Add(DungeonShop Shop, int Day, DungeonDefinition Dungeon, int LastFloor)
        {
            if (Shop == null || Shop.ListGoods.Count == 0 || Shop.ListGoods.Count >= ItemShop.StockCellCount)
            {
                return Shop;
            }

            DungeonBoxItem NewGoods = Choose((GoodsKinds)((Day + Shop.Number) % KindCount), new Random(Day * SeedPerDay + Shop.Number), Dungeon, LastFloor);
            DungeonShop DayShop = new DungeonShop(Shop.Number);
            DayShop.ListGoods.AddRange(Shop.ListGoods);
            foreach (DungeonBoxItem SoldGoods in Shop.ListGoods)
            {
                if (SoldGoods.Kind == NewGoods.Kind && SoldGoods.Path == NewGoods.Path)
                {
                    return DayShop;
                }
            }

            DayShop.ListGoods.Add(NewGoods);
            return DayShop;
        }

        private static DungeonBoxItem Choose(GoodsKinds Kind, Random DayRandom, DungeonDefinition Dungeon, int LastFloor)
        {
            switch (Kind)
            {
                case GoodsKinds.Gems:
                    return new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Attachment, ArrayGem[DayRandom.Next(ArrayGem.Length)], 0);

                case GoodsKinds.Food:
                    return new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Item, ArrayFood[DayRandom.Next(ArrayFood.Length)], 0);

                case GoodsKinds.Remedies:
                    return new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Item, ArrayRemedy[DayRandom.Next(ArrayRemedy.Length)], 0);

                case GoodsKinds.Weapons:
                    List<DungeonBoxItem> ListWeapon = DungeonChampion.GetWeapons(Dungeon.GetBoxItemSet(LastFloor));
                    if (ListWeapon.Count > 0)
                    {
                        return ListWeapon[DayRandom.Next(ListWeapon.Count)];
                    }
                    break;
            }

            return new DungeonBoxItem(DungeonBoxItem.BoxItemKinds.Item, KeyName, 0);
        }
    }
}
