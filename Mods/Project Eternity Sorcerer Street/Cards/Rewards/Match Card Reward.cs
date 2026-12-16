using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Gives a human player the cards earned at the end of a match.
    /// The rank's quota sets how many Normal, Strange and Rare cards are given. Each card comes from a category drawn with the board's weights.
    /// A card is given once per match. A drawn card whose rarity has already met its quota gives nothing, and the drawing goes on.
    /// After two matches without a new card, the next reward starts with a card the player doesn't own.
    /// </summary>
    public class MatchCardReward
    {
        private const byte MatchesBeforeUnownedCard = 2;
        private const byte MaximumCopyCount = 99;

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

            //A match without a new card adds one. Only the draw of a card the player doesn't own sets it back to zero.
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

            //Weights under 100 leave the rest to the last category, the neutral creatures.
            return BoardCardReward.RewardCategories.NeutralCreature;
        }

        private void GiveCategoryCard(BoardCardReward.RewardCategories RewardCategory)
        {
            List<Card> ListCategoryCard = RewardPool.DicListRewardCardByCategory[RewardCategory];
            Card RewardCard = ListCategoryCard[RandomHelper.Next(ListCategoryCard.Count)];
            while (ListGivenCard.Contains(RewardCard))
            {
                RewardCard = ListCategoryCard[RandomHelper.Next(ListCategoryCard.Count)];
            }

            GiveCardWithinQuota(RewardCard);
        }

        /// <summary>Looks through every card from a random one and gives the first the player doesn't own. Its rarity must still be under its quota, or nothing is given.</summary>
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
                Collection.AddCard(new CardInfo(RewardCard.Copy(PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget), 1));
                ListNewCard.Add(RewardCard);
                return;
            }

            CardInfo OwnedCard = Collection.DicCardsByType[RewardCard.CardType][RewardCard.Path];
            if (OwnedCard.QuantityOwned >= MaximumCopyCount)
            {
                return;
            }

            ++OwnedCard.QuantityOwned;
            ++Collection.TotalCards;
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
