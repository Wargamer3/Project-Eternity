using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class MatchCardReward
    {
        private const byte MatchesBeforeUnownedCard = 2;

        private readonly SorcererStreetInventory RewardedInventory;
        private readonly BoardCardReward BoardReward;
        private readonly CardRewardPool RewardPool;
        private readonly RankCardQuota RankQuota;
        private readonly Dictionary<Card.CardRarities, int> DicGivenCountByRarity;

        public readonly List<Card> ListGivenCard;
        public readonly List<Card> ListNewCard;

        public MatchCardReward(SorcererStreetInventory RewardedInventory, BoardCardReward BoardReward, CardRewardPool RewardPool, int Rank)
        {
            this.RewardedInventory = RewardedInventory;
            this.BoardReward = BoardReward;
            this.RewardPool = RewardPool;
            RankQuota = BoardReward.ListRankQuota[Rank - 1];

            DicGivenCountByRarity = new Dictionary<Card.CardRarities, int>();
            DicGivenCountByRarity.Add(Card.CardRarities.Normal, 0);
            DicGivenCountByRarity.Add(Card.CardRarities.Strange, 0);
            DicGivenCountByRarity.Add(Card.CardRarities.Rare, 0);

            ListGivenCard = new List<Card>();
            ListNewCard = new List<Card>();
        }

        public void GiveCards()
        {
            int RewardCardCount = RankQuota.GetTotalCount();
            while (ListGivenCard.Count < RewardCardCount)
            {
                if (RewardedInventory.MatchesWithoutNewCard >= MatchesBeforeUnownedCard)
                {
                    RewardedInventory.MatchesWithoutNewCard = 0;
                    GiveUnownedCard();
                }
                else
                {
                    GiveCategoryCard(DrawCategory());
                }
            }

            if (ListNewCard.Count == 0)
            {
                ++RewardedInventory.MatchesWithoutNewCard;
            }
        }

        private BoardCardReward.RewardCategories DrawCategory()
        {
            int CategoryRoll = RandomHelper.Next(BoardCardReward.TotalWeight);
            foreach (KeyValuePair<BoardCardReward.RewardCategories, byte> ActiveCategoryWeight in BoardReward.DicWeightByCategory)
            {
                CategoryRoll -= ActiveCategoryWeight.Value;
                if (CategoryRoll < 0)
                {
                    return ActiveCategoryWeight.Key;
                }
            }

            return BoardCardReward.RewardCategories.NeutralCreature;
        }

        private void GiveCategoryCard(BoardCardReward.RewardCategories RewardCategory)
        {
            List<Card> ListCategoryCard;
            if (!RewardPool.DicListRewardCardByCategory.TryGetValue(RewardCategory, out ListCategoryCard))
            {//The series of the board has no such card, GiveCards draws another category.
                return;
            }

            Card RewardCard = ListCategoryCard[RandomHelper.Next(ListCategoryCard.Count)];
            while (ListGivenCard.Contains(RewardCard))
            {
                RewardCard = ListCategoryCard[RandomHelper.Next(ListCategoryCard.Count)];
            }

            GiveCardWithinQuota(RewardCard);
        }

        private void GiveUnownedCard()
        {
            int FirstCardIndex = RandomHelper.Next(RewardPool.ListRewardCard.Count);
            for (int C = 0; C < RewardPool.ListRewardCard.Count; C++)
            {
                Card RewardCard = RewardPool.ListRewardCard[(FirstCardIndex + C) % RewardPool.ListRewardCard.Count];
                if (!HasCopy(RewardCard) && !ListGivenCard.Contains(RewardCard))
                {
                    GiveCardWithinQuota(RewardCard);
                    return;
                }
            }
        }

        private void GiveCardWithinQuota(Card RewardCard)
        {
            int GivenCount = DicGivenCountByRarity[RewardCard.Rarity];
            if (GivenCount >= RankQuota.GetCount(RewardCard.Rarity))
            {
                return;
            }

            DicGivenCountByRarity[RewardCard.Rarity] = GivenCount + 1;
            ListGivenCard.Add(RewardCard);

            CardBook Collection = RewardedInventory.GlobalBook;
            if (!HasEntry(RewardCard))
            {
                Card NewOwnedCard = Card.FromType(RewardCard.CardType, RewardCard.Path, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                Collection.AddCopies(NewOwnedCard, 1);
                ListNewCard.Add(RewardCard);
                return;
            }

            CardInfo OwnedCard = Collection.DicCardsByType[RewardCard.CardType][RewardCard.Path];
            if (OwnedCard.QuantityOwned >= CardBook.MaximumCopyCount)
            {
                return;
            }

            Collection.AddCopies(OwnedCard.Card, 1);
            if (OwnedCard.QuantityOwned == 1)
            {
                ListNewCard.Add(RewardCard);
            }
        }

        private bool HasEntry(Card RewardCard)
        {
            Dictionary<string, CardInfo> DicOwnedCardByPath;
            if (!RewardedInventory.GlobalBook.DicCardsByType.TryGetValue(RewardCard.CardType, out DicOwnedCardByPath))
            {
                return false;
            }

            return DicOwnedCardByPath.ContainsKey(RewardCard.Path);
        }

        private bool HasCopy(Card RewardCard)
        {
            if (!HasEntry(RewardCard))
            {
                return false;
            }

            return RewardedInventory.GlobalBook.DicCardsByType[RewardCard.CardType][RewardCard.Path].QuantityOwned > 0;
        }
    }
}
