using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One shop (CShop) as its chapter's list has it (shopusa1.cfg to shopusa8.cfg): the items it sells and what every item is bought and sold for.
    /// Two shops take the ridepod's ABS and one takes medals, the others take gilda and buy the party's items.
    /// </summary>
    public class DarkCloud2Shop
    {
        public enum Currencies { Gilda, RidepodAbs, Medals }

        private const int PartShop = 0x17;
        private const int SecondPartShop = 0x1C;
        private const int MedalShop = 0x20;
        private const int FirstChapter = 1;
        private const int LastChapter = 8;

        /// <summary>
        /// GetPrice: each Shield Kit bought raises the next one's price by a tenth, and a weapon's level and synth points raise what it sells for.
        /// </summary>
        private const float ShieldKitPriceRate = 1.1f;
        private const int WeaponLevelPrice = 20;
        private const int SynthPointPrice = 5;

        public readonly int Number;
        public readonly Currencies Currency;

        /// <summary>
        /// SHOP_SELL_MODE_DONY: a reward costs nothing.
        /// </summary>
        public readonly bool IsGift;
        private readonly DonnyPrizes Prizes;
        private readonly List<int> ListShopItem;
        private readonly Dictionary<int, int> DicBuyPrice;
        private readonly Dictionary<int, int> DicSellPrice;

        public DarkCloud2Shop(int Number, int Chapter, DonnyPrizes Prizes, List<string> ListLoadError)
        {
            this.Number = Number;
            this.Prizes = Prizes;
            IsGift = Number == DonnyPrizes.ShopNumber;
            ListShopItem = new List<int>();
            DicBuyPrice = new Dictionary<int, int>();
            DicSellPrice = new Dictionary<int, int>();
            Currency = Currencies.Gilda;
            if (Number == PartShop || Number == SecondPartShop)
            {
                Currency = Currencies.RidepodAbs;
            }
            else if (Number == MedalShop)
            {
                Currency = Currencies.Medals;
            }

            if (Chapter < FirstChapter || Chapter > LastChapter)
            {
                Chapter = FirstChapter;
            }

            string ListPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.ShopListFileStart + Chapter + ".cfg";
            if (!File.Exists(ListPath))
            {
                ListLoadError.Add("Missing " + ListPath);
                return;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(ListPath))))
            {
                int FirstArgument = ActiveStatement.GetInteger(0);
                if (ActiveStatement.Tag == "SHOP" && FirstArgument == Number)
                {
                    for (int I = 1; I < ActiveStatement.ListArgument.Count; ++I)
                    {
                        ListShopItem.Add(ActiveStatement.GetInteger(I));
                    }
                }
                else if (ActiveStatement.Tag == "PRICE")
                {
                    DicBuyPrice[FirstArgument] = ActiveStatement.GetInteger(1);
                    DicSellPrice[FirstArgument] = ActiveStatement.GetInteger(2);
                }
            }
        }

        /// <summary>
        /// CheckEventItem: what the shop has for the party now. The items the party can have only once are gone when it has them, the Shield Kit once one was
        /// chosen this visit, and the ridepod's core is the one after the party's. Donny's goods go by the photographer's level.
        /// </summary>
        public List<int> GetGoods(DarkCloud2PartyGoods Party, bool IsShieldKitChosen)
        {
            if (IsGift)
            {
                return Prizes.GetGoods();
            }

            List<int> ListGoods = new List<int>();
            foreach (int ShopItem in ListShopItem)
            {
                int SoldItem = ShopItem;
                if (Party.IsRidepodCore(ShopItem))
                {
                    SoldItem = Party.GetNextCore();
                }
                else if (Party.IsSoldOut(ShopItem) || (ShopItem == DarkCloud2ItemTable.ItemShieldKit && IsShieldKitChosen))
                {
                    SoldItem = 0;
                }

                if (SoldItem > 0)
                {
                    ListGoods.Add(SoldItem);
                }
            }

            return ListGoods;
        }

        /// <summary>
        /// GetGhobi: Donny has a reward no more once the party took it.
        /// </summary>
        public void EndPurchase(int ItemNumber)
        {
            if (IsGift)
            {
                Prizes.Take(ItemNumber);
            }
        }

        public int GetBuyPrice(int ItemNumber, PartyBag Bag)
        {
            int Price;
            if (IsGift || !DicBuyPrice.TryGetValue(ItemNumber, out Price))
            {
                return 0;
            }

            if (ItemNumber == DarkCloud2ItemTable.ItemShieldKit)
            {
                for (int K = 0; K < Bag.ShieldKitsBought; ++K)
                {
                    Price = (int)(Price * ShieldKitPriceRate);
                }
            }

            return Price;
        }

        /// <summary>
        /// 0 for what the shops do not buy.
        /// </summary>
        private int GetSellPrice(int ItemNumber)
        {
            int Price;
            if (DicSellPrice.TryGetValue(ItemNumber, out Price))
            {
                return Price;
            }

            return 0;
        }

        /// <summary>
        /// What the shop gives for one item of the pile; a Gift Capsule is worth the items in it too.
        /// </summary>
        public int GetSellPrice(PartyBagSlot Slot)
        {
            int Price = GetSellPrice(Slot.ItemNumber);
            foreach (int GiftItem in Slot.ArrayGiftItem)
            {
                Price += GetSellPrice(GiftItem);
            }

            if (Slot.ItemNumber == DarkCloud2ItemTable.ItemBoiledFish)
            {
                Price += Slot.Fish.GetRoastedValue();
            }

            return Price;
        }

        public int GetSellPrice(OwnedWeapon SoldWeapon, int ItemNumber)
        {
            int Price = GetSellPrice(ItemNumber);
            if (Price > 0 && SoldWeapon.Level > 0)
            {
                Price += SoldWeapon.Level * WeaponLevelPrice + SoldWeapon.SynthPoints * SynthPointPrice;
            }

            return Price;
        }
    }
}
