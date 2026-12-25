namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something that only stands along the walls of the rooms of a dungeon, for its look.
    public sealed class DungeonOrnament
    {
        // Its name in the build catalog.
        public readonly string Name;
        // How many cells of ground it takes along a wall.
        public readonly int WallCells;
        // Whether its back goes against a straight wall. The others stand anywhere along the edge of a room, turned any way.
        public readonly bool HasBack;
        // Whether it stands at the middle of the wall the room faces, and nowhere else.
        public readonly bool IsFaced;
        public readonly int MostPerRoom;

        public DungeonOrnament(string Name, int WallCells, bool HasBack, bool IsFaced, int MostPerRoom)
        {
            this.Name = Name;
            this.WallCells = WallCells;
            this.HasBack = HasBack;
            this.IsFaced = IsFaced;
            this.MostPerRoom = MostPerRoom;
        }
    }
}
