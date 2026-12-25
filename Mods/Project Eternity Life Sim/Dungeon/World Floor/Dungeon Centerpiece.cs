namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something that stands in the open in the rooms of one kind, and that people walk around: a table, a nest, an altar.
    public sealed class DungeonCenterpiece
    {
        // Its name in the build catalog.
        public readonly string Name;
        // The ground it takes, seen from someone who looks the way the room faces.
        public readonly int CellsAcross;
        public readonly int CellsAlong;
        // Where it stands best: 1 against the wall the room faces, 0 in the middle, -1 against the wall behind.
        public readonly float Place;
        // Whether its front looks back into the room, rather than the way the room faces.
        public readonly bool LooksBack;
        public readonly int MostPerRoom;

        public DungeonCenterpiece(string Name, int CellsAcross, int CellsAlong, float Place, bool LooksBack, int MostPerRoom)
        {
            this.Name = Name;
            this.CellsAcross = CellsAcross;
            this.CellsAlong = CellsAlong;
            this.Place = Place;
            this.LooksBack = LooksBack;
            this.MostPerRoom = MostPerRoom;
        }
    }
}
