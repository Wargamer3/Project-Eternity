namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PlaceSpeedStripBehavior : SpendBehavior
    {
        protected override WorldMarkerKind MarkerKind
        {
            get
            {
                return WorldMarkerKind.Object;
            }
        }
        public PlaceSpeedStripBehavior()
            : base("Place Speed Strip", "Speed Strip")
        {
        }
        protected override int CostOf(MatchFacts Match)
        {
            return Match.SpeedStripCost;
        }
    }
}
