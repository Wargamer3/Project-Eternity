using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A card of a collection, while its sorcerer chooses how many of its copies go in their book.
    /// </summary>
    public sealed class CollectionCard
    {
        // The one of a favorite creature is made again when its sorcerer changes it.
        public Card Card;
        // Null for a common card.
        public readonly FavoriteCreature Favorite;
        public readonly BoardCardReward.RewardCategories Category;
        public readonly int OwnedCount;
        public int BookCount;

        public CollectionCard(Card Card, int OwnedCount, int BookCount)
        {
            this.Card = Card;
            this.OwnedCount = OwnedCount;
            this.BookCount = BookCount;
            Category = Card.GetRewardCategory();
        }

        public CollectionCard(FavoriteCreatureCard FavoriteCard)
        {
            Card = FavoriteCard;
            Favorite = FavoriteCard.Favorite;
            OwnedCount = 1;
            if (Favorite.IsInBook)
            {
                BookCount = 1;
            }

            Category = Card.GetRewardCategory();
        }

        public bool IsCreature()
        {
            switch (Category)
            {
                case BoardCardReward.RewardCategories.NeutralCreature:
                case BoardCardReward.RewardCategories.FireCreature:
                case BoardCardReward.RewardCategories.WaterCreature:
                case BoardCardReward.RewardCategories.EarthCreature:
                case BoardCardReward.RewardCategories.AirCreature:
                case BoardCardReward.RewardCategories.MultiElementCreature:
                    return true;

                default:
                    return false;
            }
        }

        public bool IsItem()
        {
            switch (Category)
            {
                case BoardCardReward.RewardCategories.Weapon:
                case BoardCardReward.RewardCategories.Armor:
                case BoardCardReward.RewardCategories.Tool:
                case BoardCardReward.RewardCategories.Scroll:
                    return true;

                default:
                    return false;
            }
        }

        public bool IsSpell()
        {
            return !IsCreature() && !IsItem();
        }
    }
}
