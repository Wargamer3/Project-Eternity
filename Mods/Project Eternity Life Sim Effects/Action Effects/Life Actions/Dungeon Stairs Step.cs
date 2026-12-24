namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Takes the stairs of a dungeon floor, with the whole group.
    public sealed class DungeonStairsStep : DungeonFurnitureStep
    {
        private const string StepName = "Take Stairs";

        private readonly DungeonStairs.Destinations Destination;

        public DungeonStairsStep(PlayerCharacter Owner, MapInfo Area, FurnitureItem Stairs, DungeonStairs.Destinations Destination)
            : base(StepName, Owner, Area, Stairs)
        {
            this.Destination = Destination;
        }

        protected override void UseFurniture(DungeonGroup Group)
        {
            Group.TakeStairs(Destination);
        }

        protected override AutomatedAction Copy()
        {
            return new DungeonStairsStep(Owner, Area, Furniture, Destination);
        }
    }
}
