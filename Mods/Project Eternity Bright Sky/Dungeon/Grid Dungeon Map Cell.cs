namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A cell of a dungeon's map (GI): a floor with its rank and the floors beside it, or a passage between two of them with the way on it stands for.
    /// </summary>
    public class GridDungeonMapCell
    {
        public const int SideCount = 4;
        public const int NoFloor = -1;

        public readonly bool IsFloor;
        public readonly int Column;
        public readonly int Row;
        public int FloorNumber;

        /// <summary>
        /// The floors are gone through by rising ranks, whatever their numbers.
        /// </summary>
        public int Order;

        /// <summary>
        /// RT: which of the four ways on of a floor the passage is.
        /// </summary>
        public int Route;

        /// <summary>
        /// RI_LINK: the floor above, under, left and right of this one, NoFloor for none.
        /// </summary>
        public readonly int[] ArrayLinkedFloor;

        public GridDungeonMapCell(bool IsFloor, int Column, int Row)
        {
            this.IsFloor = IsFloor;
            this.Column = Column;
            this.Row = Row;
            FloorNumber = NoFloor;
            Order = 0;
            Route = 0;
            ArrayLinkedFloor = new int[SideCount];
            for (int S = 0; S < SideCount; ++S)
            {
                ArrayLinkedFloor[S] = NoFloor;
            }
        }
    }
}
