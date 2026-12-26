namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action that fools a magic item (ItemTrick).
    public sealed class ItemTrickManeuver : EncounterManeuver
    {
        private readonly ItemTrick Trick;

        public ItemTrickManeuver(ItemTrick Trick)
            : base(false)
        {
            this.Trick = Trick;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return Trick.CanStillTry();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return false;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Trick.Attempt(Natural);
        }
    }
}
