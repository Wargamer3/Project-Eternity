namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A zone a spell leaves once the result of its attack or of the save against a target is known, such as acid that splashes around the target on a hit.
    public sealed class SpellZonePlacement
    {
        // The result that places the zone, as a spell condition names it, such as Hit.
        public readonly string When;
        public readonly SpellZone PlacedZone;

        public SpellZonePlacement(string When, SpellZone PlacedZone)
        {
            this.When = When;
            this.PlacedZone = PlacedZone;
        }
    }
}
