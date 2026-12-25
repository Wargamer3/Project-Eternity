using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CardRewardPool
    {
        public List<Card> ListRewardCard;
        public Dictionary<BoardCardReward.RewardCategories, List<Card>> DicListRewardCardByCategory;

        public CardRewardPool(string CardSeries)
        {
            ListRewardCard = new List<Card>();
            DicListRewardCardByCategory = new Dictionary<BoardCardReward.RewardCategories, List<Card>>();

            foreach (CardInfo GlobalCard in CardBook.LoadCardsBook(CardSeries).ListCard)
            {
                if (GlobalCard.Card.Rarity == Card.CardRarities.Extra)
                {
                    continue;
                }

                ListRewardCard.Add(GlobalCard.Card);

                BoardCardReward.RewardCategories RewardCategory = GlobalCard.Card.GetRewardCategory();
                if (RewardCategory == BoardCardReward.RewardCategories.None)
                {
                    continue;
                }

                List<Card> ListCategoryCard;
                if (!DicListRewardCardByCategory.TryGetValue(RewardCategory, out ListCategoryCard))
                {
                    ListCategoryCard = new List<Card>();
                    DicListRewardCardByCategory.Add(RewardCategory, ListCategoryCard);
                }

                ListCategoryCard.Add(GlobalCard.Card);
            }
        }
    }
}
