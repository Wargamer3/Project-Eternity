using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// The shops of Dark Cloud 2 and the prices of its items as the editor shows them. The game keeps them once for each chapter; here a line tells the
    /// chapters it is for.
    /// </summary>
    public class DarkCloud2ShopList
    {
        public readonly List<DarkCloud2ShopEntry> ListShop;
        public readonly List<DarkCloud2ItemPrice> ListPrice;

        /// <summary>
        /// The files of the chapters, from the first.
        /// </summary>
        private readonly List<DarkCloud2ShopFile> ListFile;
        private readonly string NamePath;
        private readonly MenuMessageFile Names;

        public DarkCloud2ShopList(List<string> ListLoadError)
        {
            ListShop = new List<DarkCloud2ShopEntry>();
            ListPrice = new List<DarkCloud2ItemPrice>();
            ListFile = new List<DarkCloud2ShopFile>();
            for (int C = DarkCloud2ShopFile.FirstChapter; C <= DarkCloud2ShopFile.LastChapter; ++C)
            {
                ListFile.Add(new DarkCloud2ShopFile(C, ListLoadError));
            }

            NamePath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.ShopNameFile;
            Names = DarkCloud2MessageFiles.Load(NamePath, ListLoadError);
            MessageGlyphTable Glyphs = new MessageGlyphTable(ListLoadError);
            foreach (int ShopNumber in ListFile[0].DicItemByShop.Keys)
            {
                // Donny's rewards are not from the list of his shop.
                if (ShopNumber != DonnyPrizes.ShopNumber)
                {
                    ListShop.Add(CreateShop(ShopNumber, Glyphs));
                }
            }

            ReadPrices();
        }

        private DarkCloud2ShopEntry CreateShop(int ShopNumber, MessageGlyphTable Glyphs)
        {
            DarkCloud2ChapterLines Goods = new DarkCloud2ChapterLines();
            for (int F = 0; F < ListFile.Count; ++F)
            {
                List<int[]> ListLine = new List<int[]>();
                List<int> ListItem;
                if (ListFile[F].DicItemByShop.TryGetValue(ShopNumber, out ListItem))
                {
                    foreach (int SoldItem in ListItem)
                    {
                        ListLine.Add(new int[] { SoldItem });
                    }
                }

                Goods.AddChapter(DarkCloud2ShopFile.FirstChapter + F, ListLine);
            }

            DarkCloud2ShopEntry NewShop = new DarkCloud2ShopEntry(ShopNumber, Names, Glyphs);
            foreach (DarkCloud2ChapterRange ActiveRange in Goods.ListRange)
            {
                NewShop.ListGood.Add(new DarkCloud2ShopGood(ActiveRange.ArrayValue[0], ActiveRange.FirstChapter, ActiveRange.LastChapter));
            }

            return NewShop;
        }

        private void ReadPrices()
        {
            DarkCloud2ChapterLines Prices = new DarkCloud2ChapterLines();
            for (int F = 0; F < ListFile.Count; ++F)
            {
                List<int[]> ListLine = new List<int[]>();
                for (int P = 0; P < ListFile[F].ListPriceItem.Count; ++P)
                {
                    ListLine.Add(new int[] { ListFile[F].ListPriceItem[P], ListFile[F].ListBuyPrice[P], ListFile[F].ListSellPrice[P] });
                }

                Prices.AddChapter(DarkCloud2ShopFile.FirstChapter + F, ListLine);
            }

            foreach (DarkCloud2ChapterRange ActiveRange in Prices.ListRange)
            {
                ListPrice.Add(new DarkCloud2ItemPrice(ActiveRange.ArrayValue[0], ActiveRange.ArrayValue[1], ActiveRange.ArrayValue[2], ActiveRange.FirstChapter,
                    ActiveRange.LastChapter));
            }
        }

        /// <summary>
        /// Writes the file of every chapter again, and the names.
        /// </summary>
        public void Save()
        {
            for (int F = 0; F < ListFile.Count; ++F)
            {
                WriteChapter(ListFile[F], DarkCloud2ShopFile.FirstChapter + F);
                ListFile[F].Save();
            }

            Names.Save(NamePath);
        }

        private void WriteChapter(DarkCloud2ShopFile ChapterFile, int Chapter)
        {
            foreach (DarkCloud2ShopEntry ActiveShop in ListShop)
            {
                List<int> ListItem = new List<int>();
                foreach (DarkCloud2ShopGood ActiveGood in ActiveShop.ListGood)
                {
                    if (ActiveGood.IsSold(Chapter))
                    {
                        ListItem.Add(ActiveGood.ItemNumber);
                    }
                }

                ChapterFile.DicItemByShop[ActiveShop.Number] = ListItem;
            }

            ChapterFile.ListPriceItem.Clear();
            ChapterFile.ListBuyPrice.Clear();
            ChapterFile.ListSellPrice.Clear();
            foreach (DarkCloud2ItemPrice ActivePrice in ListPrice)
            {
                if (ActivePrice.IsAsked(Chapter))
                {
                    ChapterFile.ListPriceItem.Add(ActivePrice.ItemNumber);
                    ChapterFile.ListBuyPrice.Add(ActivePrice.BuyPrice);
                    ChapterFile.ListSellPrice.Add(ActivePrice.SellPrice);
                }
            }
        }
    }
}
