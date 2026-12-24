namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A cell of a dungeon's map (GI): a floor with its rank and the floors beside it, or a passage between two of them with the way on it stands for.
    /// </summary>
    public class GridDungeonMapCell
    {
        /// <summary>
        /// RI_OP: the way in and the way out of the dungeon, a floor of its own and the one of a boss.
        /// </summary>
        public enum FloorKinds { Plain, Start, Exit, Boss, Special }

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
        /// The lines a passage is drawn with, and whether it shows which way on it is.
        /// </summary>
        public int Shape;
        public bool IsMarkShown;

        /// <summary>
        /// The floor's picture (RI_TEX) and its kind (RI_OP).
        /// </summary>
        public int PictureNumber;
        public FloorKinds FloorKind;

        /// <summary>
        /// RI_LINK: the floor above, under, left and right of this one, NoFloor for none.
        /// </summary>
        public readonly int[] ArrayLinkedFloor;

        /// <summary>
        /// RI_KEYROOM: the floor each arrow goes to on the dungeon's map.
        /// </summary>
        public readonly int[] ArrayKeyFloor;

        public GridDungeonMapCell(bool IsFloor, int Column, int Row)
        {
            this.IsFloor = IsFloor;
            this.Column = Column;
            this.Row = Row;
            FloorNumber = NoFloor;
            Order = 0;
            Route = 0;
            Shape = 0;
            IsMarkShown = false;
            PictureNumber = 0;
            FloorKind = FloorKinds.Plain;
            ArrayLinkedFloor = new int[SideCount];
            ArrayKeyFloor = new int[SideCount];
            for (int S = 0; S < SideCount; ++S)
            {
                ArrayLinkedFloor[S] = NoFloor;
                ArrayKeyFloor[S] = NoFloor;
            }
        }

        /// <summary>
        /// Whether the floor has a name on the map's questions, and its big picture.
        /// </summary>
        public bool IsNamed()
        {
            return FloorKind != FloorKinds.Plain;
        }

        public bool HasBigPicture()
        {
            return FloorKind == FloorKinds.Boss || FloorKind == FloorKinds.Special;
        }
    }
}
