using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// A card on the counter, bought or sold back at its price.
    /// </summary>
    public sealed class ShopOffer
    {
        // Null for a blank card.
        public readonly Card OfferedCard;
        public readonly uint Price;
        // How many the sorcerer has, or can sell.
        public int CopyCount;

        public ShopOffer(Card OfferedCard, uint Price, int CopyCount)
        {
            this.OfferedCard = OfferedCard;
            this.Price = Price;
            this.CopyCount = CopyCount;
        }

        public bool IsBlankCard()
        {
            return OfferedCard == null;
        }
    }
}
