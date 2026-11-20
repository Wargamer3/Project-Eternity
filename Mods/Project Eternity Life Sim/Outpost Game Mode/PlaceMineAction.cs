namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PlaceMineBehavior : SpendBehavior
    {
        protected override WorldMarkerKind MarkerKind
        {
            get
            {
                return WorldMarkerKind.Object;
            }
        }
        public PlaceMineBehavior()
            : base("Place Mine", "Mine")
        {
        }
        protected override int CostOf(MatchFacts Match)
        {
            return Match.MineCost;
        }
    }
}
