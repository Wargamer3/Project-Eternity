namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PlaceRadarBehavior : SpendBehavior
    {
        protected override WorldMarkerKind MarkerKind
        {
            get
            {
                return WorldMarkerKind.Object;
            }
        }
        public PlaceRadarBehavior()
            : base("Place Radar", "Radar")
        {
        }
        protected override int CostOf(MatchFacts Match)
        {
            return Match.RadarCost;
        }
    }
}
