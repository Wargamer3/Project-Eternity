namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Has a go at lifting a gate.
    public sealed class ForceGateStep : DungeonFurnitureStep
    {
        private const string StepName = "Force Gate";

        public ForceGateStep(PlayerCharacter Owner, MapInfo Area, FurnitureItem Gate)
            : base(StepName, Owner, Area, Gate)
        {
        }

        protected override void UseFurniture(DungeonGroup Group)
        {
            Group.LiftGate(Furniture, Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new ForceGateStep(Owner, Area, Furniture);
        }
    }
}
