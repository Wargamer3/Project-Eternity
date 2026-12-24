namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Opens a chest of a dungeon floor.
    public sealed class OpenChestStep : DungeonFurnitureStep
    {
        private const string StepName = "Open Chest";

        public OpenChestStep(PlayerCharacter Owner, MapInfo Area, FurnitureItem Chest)
            : base(StepName, Owner, Area, Chest)
        {
        }

        protected override void UseFurniture(DungeonGroup Group)
        {
            Group.OpenChest(Furniture, Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new OpenChestStep(Owner, Area, Furniture);
        }
    }
}
