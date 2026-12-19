using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A PARTS template of a Dark Cloud 2 map file: the pieces one floor cell places, by the name the parts table gives it, and its event boxes.
    /// </summary>
    public class GridMapTemplate
    {
        /// <summary>
        /// The walls of MOVE_FLAG, the sides the mini map's sight does not pass (AUTOMAP_WALL_*).
        /// </summary>
        public const int WallNegativeX = 0x1;
        public const int WallNegativeZ = 0x2;
        public const int WallPositiveX = 0x4;
        public const int WallPositiveZ = 0x8;

        public readonly string Name;
        public readonly List<GridMapPiece> ListPiece;
        public readonly List<GridMapEvent> ListEvent;
        public int MoveFlag;

        public GridMapTemplate(string Name)
        {
            this.Name = Name;
            ListPiece = new List<GridMapPiece>();
            ListEvent = new List<GridMapEvent>();
            MoveFlag = 0;
        }
    }
}
