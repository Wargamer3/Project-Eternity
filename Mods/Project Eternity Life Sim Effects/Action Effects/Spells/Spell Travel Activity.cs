namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The minutes a character spends to cast a spell that takes it to a town. The spell is paid for at their end.
    /// </summary>
    public sealed class SpellTravelActivity : TimedActivity
    {
        private readonly NavMapGameManager MapManager;
        private readonly CastableSpell SpellToCast;
        private readonly TownRecord DestinationTown;

        public SpellTravelActivity(NavMapGameManager MapManager, CastableSpell SpellToCast, TownRecord DestinationTown)
            : base("Casting " + SpellToCast.CastSpell.Name, SpellToCast.GetTravelHours(DestinationTown))
        {
            this.MapManager = MapManager;
            this.SpellToCast = SpellToCast;
            this.DestinationTown = DestinationTown;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return SpellToCast.CanCast();
        }

        public override void Complete(PlayerCharacter Character)
        {
            SpellToCast.CastTravel(MapManager, DestinationTown);
        }
    }
}
