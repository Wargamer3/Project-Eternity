using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class CardCollection
    {
        private static readonly Dictionary<string, List<Card>> DicListRequiredCardByCollection = new Dictionary<string, List<Card>>();

        public static bool HasCompletedCollection(string Collection, Player CollectionOwner)
        {
            List<Card> ListRequiredCard;
            if (!DicListRequiredCardByCollection.TryGetValue(Collection, out ListRequiredCard))
            {
                ListRequiredCard = GetRequiredCards(Collection);
                DicListRequiredCardByCollection.Add(Collection, ListRequiredCard);
            }

            foreach (Card RequiredCard in ListRequiredCard)
            {
                if (!OwnsCard(CollectionOwner.Inventory.GlobalBook, RequiredCard))
                {
                    return false;
                }
            }

            return true;
        }

        private static List<Card> GetRequiredCards(string Collection)
        {
            string[] ArrayCollectionPart = Collection.Split(';');
            string CardSetPath = ArrayCollectionPart[0].Trim() + "/";
            bool HasRewardCategory = ArrayCollectionPart.Length > 1;
            BoardCardReward.RewardCategories RequiredRewardCategory = BoardCardReward.RewardCategories.None;
            if (HasRewardCategory)
            {
                RequiredRewardCategory = Enum.Parse<BoardCardReward.RewardCategories>(ArrayCollectionPart[1].Trim());
            }

            List<Card> ListRequiredCard = new List<Card>();
            foreach (CardInfo CatalogCard in CardBook.LoadAllCardsBook(null).ListCard)
            {
                if (CatalogCard.Card.Rarity == Card.CardRarities.Extra || !CatalogCard.Card.Path.StartsWith(CardSetPath, StringComparison.Ordinal))
                {
                    continue;
                }

                if (HasRewardCategory && CatalogCard.Card.GetRewardCategory() != RequiredRewardCategory)
                {
                    continue;
                }

                ListRequiredCard.Add(CatalogCard.Card);
            }

            return ListRequiredCard;
        }

        private static bool OwnsCard(CardBook Collection, Card RequiredCard)
        {
            Dictionary<string, CardInfo> DicOwnedCardByPath;
            if (!Collection.DicCardsByType.TryGetValue(RequiredCard.CardType, out DicOwnedCardByPath))
            {
                return false;
            }

            CardInfo OwnedCard;
            if (!DicOwnedCardByPath.TryGetValue(RequiredCard.Path, out OwnedCard))
            {
                return false;
            }

            return OwnedCard.QuantityOwned > 0;
        }
    }
}
