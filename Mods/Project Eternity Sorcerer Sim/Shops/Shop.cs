using System;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A shop of the world: what its merchant asks for each kind of card, what they give back for one, and the cards of the day. Read from Content/Sorcerer Sim/Shops.
    /// </summary>
    public sealed class Shop
    {
        private const string FolderPath = "Content/Sorcerer Sim/Shops/";
        private const string FileExtension = ".ini";
        private const string ShopHeader = "Shop";
        private const string PricesHeader = "Prices";
        private const string DailyCardsHeader = "Daily Cards";
        private const string RankCardsHeader = "Cards Per Rank";
        private const string BlankCardField = "Blank Card";
        private const string ResaleShareField = "Resale Percent";
        private const double HoursPerDay = 24d;

        // What the player reads over the cards.
        public readonly string Title;
        public readonly uint BlankCardPrice;
        public readonly List<Card> ListDailyCard;
        private readonly uint ResalePercent;
        private readonly Dictionary<Card.CardRarities, uint> DicPriceByRarity;

        // Name: a file of the folder of the shops, without its extension. PlayedHours: the hours of the world the sorcerer lived, which choose the cards of the day.
        // CustomerRank: the merchant shows more to someone who is well known.
        public Shop(string Name, double PlayedHours, CepterRank.Ranks CustomerRank)
        {
            CardResources.Prepare();
            IniFile IniShop = IniFile.ReadFromFile(FolderPath + Name + FileExtension);
            Title = IniShop.ReadField(ShopHeader, "Title");
            BlankCardPrice = uint.Parse(IniShop.ReadField(PricesHeader, BlankCardField));
            ResalePercent = uint.Parse(IniShop.ReadField(PricesHeader, ResaleShareField));
            DicPriceByRarity = new Dictionary<Card.CardRarities, uint>();
            ListDailyCard = new List<Card>();
            CardRewardPool SoldPool = new CardRewardPool(IniShop.ReadField(ShopHeader, "Series"));
            int DailySeed = GetSeed(Name, Convert.ToInt32(Math.Floor(PlayedHours / HoursPerDay)));
            foreach (Card.CardRarities SoldRarity in new Card.CardRarities[] { Card.CardRarities.Normal, Card.CardRarities.Strange, Card.CardRarities.Rare })
            {
                DicPriceByRarity.Add(SoldRarity, uint.Parse(IniShop.ReadField(PricesHeader, SoldRarity.ToString())));
                int CardCount = int.Parse(IniShop.ReadField(DailyCardsHeader, SoldRarity.ToString())) + int.Parse(IniShop.ReadField(RankCardsHeader, SoldRarity.ToString())) * Convert.ToInt32(CustomerRank);
                // The same cards all day long, whenever they come back. A better rank only adds to them.
                AddDailyCards(SoldPool, SoldRarity, CardCount, new Random(DailySeed + Convert.ToInt32(SoldRarity)));
            }
        }

        // The hash of a text changes from one run of the game to the next: not this one.
        private static int GetSeed(string Name, int Day)
        {
            int Seed = Day;
            foreach (char Letter in Name)
            {
                Seed = unchecked(Seed * 31 + Letter);
            }

            return Seed;
        }

        private void AddDailyCards(CardRewardPool SoldPool, Card.CardRarities SoldRarity, int CardCount, Random DailyDice)
        {
            List<Card> ListPoolCard = new List<Card>();
            foreach (Card PoolCard in SoldPool.ListRewardCard)
            {
                if (PoolCard.Rarity == SoldRarity)
                {
                    ListPoolCard.Add(PoolCard);
                }
            }

            for (int C = 0; C < CardCount && ListPoolCard.Count > 0; C++)
            {
                int CardIndex = DailyDice.Next(ListPoolCard.Count);
                ListDailyCard.Add(ListPoolCard[CardIndex]);
                ListPoolCard.RemoveAt(CardIndex);
            }
        }

        // 0 for a card no merchant deals in.
        public uint GetPrice(Card SoldCard)
        {
            uint Price;
            DicPriceByRarity.TryGetValue(SoldCard.Rarity, out Price);
            return Price;
        }

        public uint GetResalePrice(Card ResoldCard)
        {
            return GetPrice(ResoldCard) * ResalePercent / 100u;
        }
    }
}
