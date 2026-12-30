namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One storey of the survey grid: which cells walls cover, which cells have a floor to stand on, and the room of each cell.
    public sealed class InteriorStorey
    {
        public readonly int Index;
        // The absolute height the storey's floor is expected at.
        public readonly float Surface;
        public readonly bool[] ArrayWall;
        public readonly bool[] ArrayWalkable;
        // The room index of each cell, or -1 for walls, holes and scraps too small to be a room.
        public readonly int[] ArrayRoomByCell;

        public InteriorStorey(int Index, float Surface, int CellCount)
        {
            this.Index = Index;
            this.Surface = Surface;
            ArrayWall = new bool[CellCount];
            ArrayWalkable = new bool[CellCount];
            ArrayRoomByCell = new int[CellCount];
            for (int C = 0; C < CellCount; C++)
            {
                ArrayRoomByCell[C] = -1;
                ArrayWalkable[C] = Index == 0;
            }
        }
    }
}
