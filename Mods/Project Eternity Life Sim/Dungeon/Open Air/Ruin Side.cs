using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Tells which cells the walls of a ruin stand on, side after side, from the corner a side starts at to the one it ends at.
    public static class RuinSide
    {
        public static int CountCells(Rectangle Ring, DungeonSides.Sides Side)
        {
            if (DungeonSides.GetAlong(Side).X != 0)
            {
                return Ring.Width;
            }

            return Ring.Height;
        }

        public static Point GetCell(Rectangle Ring, DungeonSides.Sides Side, int CellIndex)
        {
            Point Along = DungeonSides.GetAlong(Side);
            Point Start = DungeonSides.GetStart(Point.Zero, Side);
            return new Point(Ring.X + Start.X * (Ring.Width - 1) + Along.X * CellIndex, Ring.Y + Start.Y * (Ring.Height - 1) + Along.Y * CellIndex);
        }
    }
}
