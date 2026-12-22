namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The edge of a spell's zone that stands lower than the ground around it, as a trench: entering or leaving it costs more feet of movement on the ground, and a
    // creature on one side of the edge has cover from those on the other.
    public sealed class SpellZoneEdge
    {
        public readonly int CrossingFeet;
        public readonly int CoverBonus;

        public SpellZoneEdge(int CrossingFeet, int CoverBonus)
        {
            this.CrossingFeet = CrossingFeet;
            this.CoverBonus = CoverBonus;
        }
    }
}
