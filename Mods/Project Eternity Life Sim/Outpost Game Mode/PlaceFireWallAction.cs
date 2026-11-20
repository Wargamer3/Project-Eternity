namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class PlaceFireWallBehavior : SpendBehavior
    {
        protected override WorldMarkerKind MarkerKind
        {
            get
            {
                return WorldMarkerKind.Obstacle;
            }
        }
        protected override float Radius
        {
            get
            {
                return NavCut.DefaultRadius;
            }
        }
        public PlaceFireWallBehavior()
            : base("Place Fire Wall", "Fire Wall")
        {
        }
        protected override int CostOf(MatchFacts Match)
        {
            return Match.FireWallCost;
        }
    }
}
