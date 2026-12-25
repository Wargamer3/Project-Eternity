namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Has a go at the lock of a gate, one pin at a time.
    public sealed class PickGateLockStep : DungeonFurnitureStep
    {
        private const string StepName = "Pick Gate Lock";

        public PickGateLockStep(PlayerCharacter Owner, MapInfo Area, FurnitureItem Gate)
            : base(StepName, Owner, Area, Gate)
        {
        }

        protected override void UseFurniture(DungeonGroup Group)
        {
            Group.PickGateLock(Furniture, Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new PickGateLockStep(Owner, Area, Furniture);
        }
    }
}
