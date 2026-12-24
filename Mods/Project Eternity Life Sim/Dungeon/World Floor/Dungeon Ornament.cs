namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something that only stands in the rooms of a dungeon, for its look.
    public sealed class DungeonOrnament
    {
        // Its name in the build catalog.
        public readonly string Name;
        // How many cells of ground it takes along a wall.
        public readonly int WallCells;
        // Whether its back goes against a straight wall. The others stand anywhere along the edge of a room, turned any way.
        public readonly bool HasBack;

        public DungeonOrnament(string Name, int WallCells, bool HasBack)
        {
            this.Name = Name;
            this.WallCells = WallCells;
            this.HasBack = HasBack;
        }
    }
}
