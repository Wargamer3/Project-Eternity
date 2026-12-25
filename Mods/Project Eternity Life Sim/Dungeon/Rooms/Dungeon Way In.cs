using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a hall can come into a room drawn by hand: a few cells of rock side by side, between the room and the open.
    public sealed class DungeonWayIn
    {
        public readonly List<Point> ListCell;
        // From the room to the hall.
        public readonly Point Outward;

        public DungeonWayIn(List<Point> ListCell, Point Outward)
        {
            this.ListCell = ListCell;
            this.Outward = Outward;
        }

        // The cell of the hall before its first cell.
        public Point GetHallEnd()
        {
            return ListCell[0] + Outward;
        }

        public DungeonWayIn GetMoved(Point Shift)
        {
            List<Point> ListMovedCell = new List<Point>();
            foreach (Point WayCell in ListCell)
            {
                ListMovedCell.Add(WayCell + Shift);
            }

            return new DungeonWayIn(ListMovedCell, Outward);
        }
    }
}
