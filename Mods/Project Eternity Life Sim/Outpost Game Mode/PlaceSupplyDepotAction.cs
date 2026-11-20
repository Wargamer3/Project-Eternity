namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PlaceSupplyDepotBehavior : SpendBehavior
    {
        protected override WorldMarkerKind MarkerKind
        {
            get
            {
                return WorldMarkerKind.Object;
            }
        }
        public PlaceSupplyDepotBehavior()
            : base("Place Supply Depot", "Supply Depot")
        {
        }
        protected override int CostOf(MatchFacts Match)
        {
            return Match.DepotCost;
        }
    }
}
