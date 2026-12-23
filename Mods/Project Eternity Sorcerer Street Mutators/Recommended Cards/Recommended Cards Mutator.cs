namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RecommendedCardsMutator : SorcererStreetMutator
    {
        public RecommendedCardsMutator()
            : base("Recommended Cards", "Every card of a book must come from the series of the map. Remove this mutator to play with the cards of every series.")
        {
        }

        public override bool IsCardAllowed(SorcererStreetRoomInformations Room, Card BookCard)
        {
            return Room.CardSeries.Length == 0 || BookCard.Category == Room.CardSeries;
        }

        public override string GetAllowedCardsText(SorcererStreetRoomInformations Room)
        {
            return "This map only allows " + Room.CardSeries + " cards.";
        }
    }
}
