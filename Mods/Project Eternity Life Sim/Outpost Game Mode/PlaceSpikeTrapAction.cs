namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PlaceSpikeTrapBehavior : SpendBehavior
    {
        protected override WorldMarkerKind MarkerKind
        {
            get
            {
                return WorldMarkerKind.Object;
            }
        }
        public PlaceSpikeTrapBehavior()
            : base("Place Spike Trap", "Spike Trap")
        {
        }
        protected override int CostOf(MatchFacts Match)
        {
            return Match.SpikeCost;
        }
    }
}
