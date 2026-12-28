using System;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class CardCollection
    {
        private const string CardFolderEnd = " Cards/";

        private static readonly Dictionary<string, List<string>> DicListCardPathByFolder = new Dictionary<string, List<string>>();

        /// <summary>
        /// Stops at the first missing card, so an incomplete collection is known without loading all its cards.
        /// </summary>
        public static bool HasCompletedCollection(string Collection, Player CollectionOwner)
        {
            string[] ArrayCollectionPart = Collection.Split(';');
            bool HasRewardCategory = ArrayCollectionPart.Length > 1;
            BoardCardReward.RewardCategories RequiredRewardCategory = BoardCardReward.RewardCategories.None;
            if (HasRewardCategory)
            {
                RequiredRewardCategory = Enum.Parse<BoardCardReward.RewardCategories>(ArrayCollectionPart[1].Trim());
            }

            CardBook OwnedCardBook = CollectionOwner.Inventory.GlobalBook;
            foreach (string CardPath in GetCardPaths(ArrayCollectionPart[0].Trim()))
            {
                if (OwnsCard(OwnedCardBook, CardPath))
                {
                    continue;
                }

                Card MissingCard = Card.LoadCard(CardPath, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                bool IsRequiredCard = MissingCard.Rarity != Card.CardRarities.Extra && (!HasRewardCategory || MissingCard.GetRewardCategory() == RequiredRewardCategory);
                if (IsRequiredCard)
                {
                    return false;
                }
            }

            return true;
        }

        private static List<string> GetCardPaths(string CardSetFolder)
        {
            List<string> ListCardPath;
            if (!DicListCardPathByFolder.TryGetValue(CardSetFolder, out ListCardPath))
            {
                ListCardPath = CardBook.GetCardPaths(CardSetFolder);
                DicListCardPathByFolder.Add(CardSetFolder, ListCardPath);
            }

            return ListCardPath;
        }

        private static bool OwnsCard(CardBook OwnedCardBook, string CardPath)
        {
            int TypeLength = CardPath.IndexOf(CardFolderEnd, StringComparison.Ordinal);
            Dictionary<string, CardInfo> DicOwnedCardByPath;
            if (!OwnedCardBook.DicCardsByType.TryGetValue(CardPath.Substring(0, TypeLength), out DicOwnedCardByPath))
            {
                return false;
            }

            CardInfo OwnedCard;
            return DicOwnedCardByPath.TryGetValue(CardPath.Substring(TypeLength + CardFolderEnd.Length), out OwnedCard) && OwnedCard.QuantityOwned > 0;
        }
    }
}
