namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Drinks from a fountain of a dungeon floor, for the whole group.
    public sealed class DrinkWaterStep : DungeonFurnitureStep
    {
        private const string StepName = "Drink Water";

        public DrinkWaterStep(PlayerCharacter Owner, MapInfo Area, FurnitureItem Fountain)
            : base(StepName, Owner, Area, Fountain)
        {
        }

        protected override void UseFurniture(DungeonGroup Group)
        {
            Group.DrinkWater(Furniture, Owner);
        }

        protected override AutomatedAction Copy()
        {
            return new DrinkWaterStep(Owner, Area, Furniture);
        }
    }
}
