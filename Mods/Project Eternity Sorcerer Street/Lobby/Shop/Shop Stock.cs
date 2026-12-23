using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ShopStock
    {
        private const string PricesPath = "Content/Sorcerer Street Lobby Shop.ini";

        public readonly List<CardInfo> ListCard;
        public readonly List<StarterBook> ListStarterBook;
        public readonly List<PlayerCharacter> ListCharacter;
        private readonly Dictionary<Card.CardRarities, uint> DicCardPriceByRarity;
        private readonly Dictionary<string, uint> DicBookPriceByName;

        public ShopStock(Player ActivePlayer)
        {
            ListCard = new List<CardInfo>();
            ListStarterBook = new List<StarterBook>();
            ListCharacter = new List<PlayerCharacter>();
            DicCardPriceByRarity = new Dictionary<Card.CardRarities, uint>();
            DicBookPriceByName = new Dictionary<string, uint>();

            LoadPrices();
            LoadCards(ActivePlayer);
            LoadCharacters(ActivePlayer);
        }

        private void LoadPrices()
        {
            IniFile IniPrices = IniFile.ReadFromFile(PricesPath);
            foreach (Card.CardRarities Rarity in Enum.GetValues(typeof(Card.CardRarities)))
            {
                DicCardPriceByRarity.Add(Rarity, uint.Parse(IniPrices.ReadField("Card Prices", Rarity.ToString())));
            }

            foreach (KeyValuePair<string, string> BookPrice in IniPrices.ReadHeader("Book Prices"))
            {
                DicBookPriceByName.Add(BookPrice.Key, uint.Parse(BookPrice.Value));
                ListStarterBook.Add(new StarterBook(BookPrice.Key));
            }
        }

        private void LoadCards(Player ActivePlayer)
        {
            CardBook AllCardsBook = CardBook.LoadAllCardsBook();
            foreach (CardInfo AvailableCard in AllCardsBook.ListCard)
            {
                if (AvailableCard.Card.Rarity != Card.CardRarities.Extra)
                {
                    ListCard.Add(AvailableCard);
                }
            }

            foreach (UnlockableCard UnlockedCard in ActivePlayer.UnlockInventory.RootCardContainer.ListUnlockedCard)
            {
                if (!UnlockedCard.IsInShop)
                {
                    continue;
                }

                CardInfo SoldCard = GetCardByPath(AllCardsBook, UnlockedCard.Path);
                if (!ListCard.Contains(SoldCard))
                {
                    ListCard.Add(SoldCard);
                }
            }
        }

        private static CardInfo GetCardByPath(CardBook AllCardsBook, string UnlockPath)
        {
            Card UnlockedCard = Card.LoadCard(UnlockPath, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            return AllCardsBook.GetCard(UnlockedCard);
        }

        private void LoadCharacters(Player ActivePlayer)
        {
            foreach (UnlockablePlayerCharacter UnlockedCharacter in ActivePlayer.UnlockInventory.RootCharacterContainer.ListUnlockedCharacter)
            {
                if (UnlockedCharacter.IsInShop && !ActivePlayer.Inventory.DicOwnedCharacter.ContainsKey(UnlockedCharacter.Path))
                {
                    ListCharacter.Add(new PlayerCharacter(UnlockedCharacter.Path, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect,
                        PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget));
                }
            }
        }

        public uint GetPrice(Card SoldCard)
        {
            return DicCardPriceByRarity[SoldCard.Rarity];
        }

        public uint GetPrice(StarterBook SoldBook)
        {
            return DicBookPriceByName[SoldBook.Name];
        }

        public static byte GetOwnedQuantity(Player ActivePlayer, Card SoldCard)
        {
            CardInfo OwnedCard = ActivePlayer.Inventory.GlobalBook.GetCard(SoldCard);
            if (OwnedCard == null)
            {
                return 0;
            }

            return OwnedCard.QuantityOwned;
        }
    }
}
