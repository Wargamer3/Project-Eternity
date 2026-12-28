using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The way a room faces: toward the side with the most wall before its middle, where nobody comes in. What stands in the room is set after it.
    public sealed class DungeonRoomFacing
    {
        // How far from its middle, in cells, the middle part of a side goes, and how much more than the rest its wall counts.
        const float MiddleReach = 1.5f;
        const int MiddleShare = 10;
        // A hash of the rooms' own.
        const int SideShift = 4001;

        public readonly DungeonSides.Sides Side;
        readonly Vector2 Middle;
        readonly Vector2 Along;
        readonly Vector2 Across;
        // From the middle of the room to the side it faces, in cells.
        readonly float Reach;

        public DungeonRoomFacing(DungeonFloorPlan Plan, int RoomId)
        {
            Rectangle Room = Plan.Floor.Rooms[RoomId];
            Middle = Room.Location.ToVector2() + Room.Size.ToVector2() * 0.5f;
            int MostWall = -1;
            if (Plan.Floor.GetLand() != null)
            {
                // Any side is as good as another in the open.
                MostWall = 0;
                Side = Enum.GetValues<DungeonSides.Sides>()[Plan.Floor.VisualHash(RoomId, SideShift) % DungeonSides.SideCount];
            }

            foreach (DungeonSides.Sides RoomSide in Enum.GetValues<DungeonSides.Sides>())
            {
                int Wall = CountWall(Plan, RoomId, RoomSide);
                if (Wall > MostWall)
                {
                    MostWall = Wall;
                    Side = RoomSide;
                }
            }

            Along = DungeonSides.GetOutward(Side).ToVector2();
            Across = DungeonSides.GetAlong(Side).ToVector2();
            Reach = MathF.Abs(Vector2.Dot(Room.Size.ToVector2(), Along)) * 0.5f;
        }

        public Vector2 GetDirection()
        {
            return Along;
        }

        // Whether the cell is before the middle of the side the room faces, however far from it.
        public bool IsBeforeMiddle(DungeonCell RoomCell)
        {
            Vector2 Offset = new Vector2(RoomCell.X + 0.5f, RoomCell.Y + 0.5f) - Middle;
            return Vector2.Dot(Offset, Along) > 0f && MathF.Abs(Vector2.Dot(Offset, Across)) <= MiddleReach;
        }

        // The ground a centerpiece takes from this cell on.
        public Rectangle GetBlock(Point FirstCell, DungeonCenterpiece Centerpiece)
        {
            if (Along.X == 0f)
            {
                return new Rectangle(FirstCell.X, FirstCell.Y, Centerpiece.CellsAcross, Centerpiece.CellsAlong);
            }

            return new Rectangle(FirstCell.X, FirstCell.Y, Centerpiece.CellsAlong, Centerpiece.CellsAcross);
        }

        // How far the point, in cells, is from the place, which goes from -1 at the wall behind to 1 at the wall the room faces. Rows fill up before new ones start.
        public float GetDistance(Vector2 Point, float Place)
        {
            Vector2 Offset = Point - Middle;
            return MathF.Abs(Vector2.Dot(Offset, Along) - Place * Reach) * 2f + MathF.Abs(Vector2.Dot(Offset, Across));
        }

        static int CountWall(DungeonFloorPlan Plan, int RoomId, DungeonSides.Sides RoomSide)
        {
            Rectangle Room = Plan.Floor.Rooms[RoomId];
            Vector2 RoomMiddle = Room.Location.ToVector2() + Room.Size.ToVector2() * 0.5f;
            Vector2 SideAlong = DungeonSides.GetAlong(RoomSide).ToVector2();
            int Wall = 0;
            foreach (DungeonCell RoomCell in Plan.Floor.Cells)
            {
                Point Cell = new Point(RoomCell.X, RoomCell.Y);
                if (RoomCell.RoomId != RoomId || !RoomCell.Walkable() || Plan.IsOpen(Cell, RoomSide))
                {
                    continue;
                }

                Wall++;
                Vector2 Offset = Cell.ToVector2() + new Vector2(0.5f) - RoomMiddle;
                if (MathF.Abs(Vector2.Dot(Offset, SideAlong)) <= MiddleReach)
                {
                    Wall += MiddleShare;
                }
            }

            return Wall;
        }
    }
}
