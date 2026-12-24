using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Follows the marked sides of a floor and joins the ones in a line into wall runs, so a wall is built from corner to corner.
    public sealed class DungeonOutline
    {
        readonly DungeonFloorPlan Plan;
        readonly DungeonSides Marks;

        public DungeonOutline(DungeonFloorPlan Plan, DungeonSides Marks)
        {
            this.Plan = Plan;
            this.Marks = Marks;
        }

        public List<DungeonWallRun> GetRuns()
        {
            List<DungeonWallRun> ListRun = new List<DungeonWallRun>();
            for (int Y = 0; Y < Marks.Height; Y++)
            {
                for (int X = 0; X < Marks.Width; X++)
                {
                    foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                    {
                        Point Cell = new Point(X, Y);
                        if (Marks.IsMarked(Cell, Side) && !Continues(Cell - DungeonSides.GetAlong(Side), Cell, Side))
                        {
                            ListRun.Add(FollowRun(Cell, Side));
                        }
                    }
                }
            }

            return ListRun;
        }

        DungeonWallRun FollowRun(Point FirstCell, DungeonSides.Sides Side)
        {
            Point Along = DungeonSides.GetAlong(Side);
            Point LastCell = FirstCell;
            while (Continues(LastCell, LastCell + Along, Side))
            {
                LastCell += Along;
            }

            Point Start = DungeonSides.GetStart(FirstCell, Side);
            Point End = DungeonSides.GetStart(LastCell, Side) + Along;
            DungeonCell First = Plan.Ground.GetGroundCell(FirstCell);

            return new DungeonWallRun(Plan.GetGroupIndex(First), First.RoomId, Start.ToVector2() * DungeonKit.CellSize, End.ToVector2() * DungeonKit.CellSize,
                Marks.GetBase(FirstCell, Side), Marks.GetTop(FirstCell, Side), 0f, DungeonWallRun.GetEndReach(GetEndTurn(LastCell, Side), false));
        }

        // The wall along a cell's side goes straight on along the next cell's: same room, same group and same levels.
        bool Continues(Point Cell, Point NextCell, DungeonSides.Sides Side)
        {
            if (!Marks.IsMarked(Cell, Side) || !Marks.IsMarked(NextCell, Side) || Marks.IsMarked(Cell, DungeonSides.GetNext(Side)))
            {
                return false;
            }

            DungeonCell Here = Plan.Ground.GetGroundCell(Cell);
            DungeonCell Next = Plan.Ground.GetGroundCell(NextCell);

            return Here.RoomId == Next.RoomId && Plan.GetGroupIndex(Here) == Plan.GetGroupIndex(Next)
                && Marks.GetBase(Cell, Side) == Marks.GetBase(NextCell, Side) && Marks.GetTop(Cell, Side) == Marks.GetTop(NextCell, Side);
        }

        // How much the line turns after the cell, in radians.
        float GetEndTurn(Point Cell, DungeonSides.Sides Side)
        {
            if (Marks.IsMarked(Cell, DungeonSides.GetNext(Side)))
            {
                return MathHelper.PiOver2;
            }

            Point Ahead = Cell + DungeonSides.GetAlong(Side);
            if (!Marks.IsMarked(Ahead, Side) && Marks.IsMarked(Ahead + DungeonSides.GetOutward(Side), DungeonSides.GetPrevious(Side)))
            {
                return -MathHelper.PiOver2;
            }

            return 0f;
        }
    }
}
