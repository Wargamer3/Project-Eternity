using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the shops sell in a chapter, and what every item is bought and sold for then (shopusa1.cfg to shopusa8.cfg), read and written.
    /// </summary>
    public class DarkCloud2ShopFile
    {
        public const int FirstChapter = 1;
        public const int LastChapter = 8;

        private const string PriceTag = "PRICE";
        private const string ShopTag = "SHOP";

        private readonly DarkCloud2TableText ShopTable;

        /// <summary>
        /// The items of each shop, by its number.
        /// </summary>
        public readonly Dictionary<int, List<int>> DicItemByShop;

        /// <summary>
        /// The prices in their order: the item, what the shops ask for it and what they give for it. The last one an item has counts.
        /// </summary>
        public readonly List<int> ListPriceItem;
        public readonly List<int> ListBuyPrice;
        public readonly List<int> ListSellPrice;

        public DarkCloud2ShopFile(int Chapter, List<string> ListLoadError)
        {
            ShopTable = new DarkCloud2TableText(GetPath(Chapter), ListLoadError);
            DicItemByShop = new Dictionary<int, List<int>>();
            ListPriceItem = new List<int>();
            ListBuyPrice = new List<int>();
            ListSellPrice = new List<int>();
            for (int L = 0; L < ShopTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = ShopTable.GetStatement(L);
                if (ActiveStatement == null)
                {
                    continue;
                }

                if (ActiveStatement.Tag == ShopTag)
                {
                    List<int> ListItem = new List<int>();
                    for (int I = 1; I < ActiveStatement.ListArgument.Count; ++I)
                    {
                        ListItem.Add(ActiveStatement.GetInteger(I));
                    }

                    DicItemByShop[ActiveStatement.GetInteger(0)] = ListItem;
                }
                else if (ActiveStatement.Tag == PriceTag)
                {
                    ListPriceItem.Add(ActiveStatement.GetInteger(0));
                    ListBuyPrice.Add(ActiveStatement.GetInteger(1));
                    ListSellPrice.Add(ActiveStatement.GetInteger(2));
                }
            }
        }

        public static string GetPath(int Chapter)
        {
            return BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.ShopListFileStart + Chapter + ".cfg";
        }

        /// <summary>
        /// Writes the file again, the prices first as the game's files have them.
        /// </summary>
        public void Save()
        {
            for (int L = ShopTable.LineCount - 1; L >= 0; --L)
            {
                GridMapStatement ActiveStatement = ShopTable.GetStatement(L);
                if (ActiveStatement != null && ActiveStatement.Tag == PriceTag)
                {
                    ShopTable.RemoveLine(L);
                }
            }

            for (int P = 0; P < ListPriceItem.Count; ++P)
            {
                ShopTable.InsertLine(P, 0, PriceTag, new List<string> { ListPriceItem[P].ToString(), ListBuyPrice[P].ToString(), ListSellPrice[P].ToString() });
            }

            for (int L = ListPriceItem.Count; L < ShopTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = ShopTable.GetStatement(L);
                if (ActiveStatement != null && ActiveStatement.Tag == ShopTag)
                {
                    int ShopNumber = ActiveStatement.GetInteger(0);
                    List<string> ListArgument = new List<string> { ShopNumber.ToString() };
                    foreach (int SoldItem in DicItemByShop[ShopNumber])
                    {
                        ListArgument.Add(SoldItem.ToString());
                    }

                    ShopTable.SetLine(L, ShopTag, ListArgument);
                }
            }

            ShopTable.Save();
        }
    }
}
