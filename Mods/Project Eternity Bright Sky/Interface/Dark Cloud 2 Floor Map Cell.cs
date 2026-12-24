namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A floor or a passage on the dungeon's map, with what the party did there.
    /// </summary>
    public class DarkCloud2FloorMapCell
    {
        public readonly GridDungeonMapCell Cell;

        /// <summary>
        /// Null for a passage.
        /// </summary>
        public readonly ActionFloorRecord Record;

        /// <summary>
        /// A passage between two floors the party may go to, and one that starts at the side of a big picture.
        /// </summary>
        public bool IsOpened;
        public bool IsShortened;

        public DarkCloud2FloorMapCell(GridDungeonMapCell Cell, ActionFloorRecord Record)
        {
            this.Cell = Cell;
            this.Record = Record;
            IsOpened = false;
            IsShortened = false;
        }

        public bool IsVisited()
        {
            return Record.VisitCount > 0;
        }

        /// <summary>
        /// A floor the party may go to and has not yet left by its way on.
        /// </summary>
        public bool IsMarked()
        {
            return Record.IsOpen && !Record.IsCleared;
        }
    }
}
