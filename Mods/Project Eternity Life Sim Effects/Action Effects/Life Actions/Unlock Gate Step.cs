namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Turns a key found on the floor in the lock of a gate.
    public sealed class UnlockGateStep : DungeonFurnitureStep
    {
        private const string StepName = "Unlock Gate";

        public UnlockGateStep(PlayerCharacter Owner, MapInfo Area, FurnitureItem Gate)
            : base(StepName, Owner, Area, Gate)
        {
        }

        protected override void UseFurniture(DungeonGroup Group)
        {
            Group.UnlockGate(Furniture, Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new UnlockGateStep(Owner, Area, Furniture);
        }
    }
}
