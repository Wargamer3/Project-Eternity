using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The line of the walls of a floor. It starts along the sides of its open cells, and only ever moves into the rock from there: an open cell stays open all over.
    public sealed class DungeonWallOutline
    {
        // How much rock stays between two walls that stand back to back.
        const float RockThickness = DungeonKit.WallThickness * 2.5f;
        // Two walls that look about the same way have no rock between them.
        const float SameWay = 0.2f;

        public readonly List<DungeonWallLoop> ListLoop;
        // The single cells of rock that stand in the open: pillars, without a wall of their own.
        public readonly List<Point> ListPillar;
        readonly DungeonFloorPlan Plan;
        readonly DungeonSides Marks;

        public DungeonWallOutline(DungeonFloorPlan Plan)
        {
            this.Plan = Plan;
            Marks = Plan.GetWallSides();
            ListLoop = new List<DungeonWallLoop>();
            ListPillar = new List<Point>();
            DungeonSides Followed = new DungeonSides(Marks.Width, Marks.Height);
            foreach (DungeonCell OpenCell in Plan.Floor.Cells)
            {
                Point Cell = new Point(OpenCell.X, OpenCell.Y);
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (Marks.IsMarked(Cell, Side) && !Followed.IsMarked(Cell, Side))
                    {
                        FollowWalls(Cell, Side, Followed);
                    }
                }
            }
        }

        // The height of the ceiling the walls of the room go up to, or those of the halls for -1.
        public float GetCeiling(int RoomId)
        {
            return Plan.GetRoomCeiling(RoomId);
        }

        // Whether two open cells touch by that corner only. The stones of one would go on into the other.
        public bool IsPinched(Point CellCorner)
        {
            bool IsOpen = IsWalkable(CellCorner);
            bool IsOpenBeside = IsWalkable(CellCorner - new Point(1, 0));
            return IsOpen != IsOpenBeside && IsOpen == IsWalkable(CellCorner - new Point(1, 1)) && IsOpenBeside == IsWalkable(CellCorner - new Point(0, 1));
        }

        bool IsWalkable(Point Cell)
        {
            DungeonCell LookedCell = Plan.Floor.At(Cell.X, Cell.Y);
            return LookedCell != null && LookedCell.Walkable();
        }

        // Whether a wall can stand from one point to the other without piercing the back of any but the loop's walls from the first index to the last.
        public bool HasRockBehind(Vector2 Start, Vector2 End, DungeonWallLoop MovedLoop, int FirstMoved, int LastMoved)
        {
            Vector2 Facing = DungeonWallLoop.GetFacing(Start, End);
            Vector2 Min = Vector2.Min(Start, End) - new Vector2(RockThickness);
            Vector2 Max = Vector2.Max(Start, End) + new Vector2(RockThickness);
            foreach (DungeonWallLoop OtherLoop in ListLoop)
            {
                for (int C = 0; C < OtherLoop.ListCorner.Count; C++)
                {
                    if (IsPast(OtherLoop.GetCorner(C).Position, OtherLoop.GetCorner(C + 1).Position, Min, Max))
                    {
                        continue;
                    }

                    bool IsMoved = OtherLoop == MovedLoop && MovedLoop.GetWrapped(C - FirstMoved + MovedLoop.ListCorner.Count) <= LastMoved - FirstMoved;
                    if (!IsMoved && Vector2.Dot(OtherLoop.GetFacing(C), Facing) < SameWay
                        && GetDistance(Start, End, OtherLoop.GetCorner(C).Position, OtherLoop.GetCorner(C + 1).Position) < RockThickness)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Whether a wall stands all on one side of the bounds.
        static bool IsPast(Vector2 Start, Vector2 End, Vector2 Min, Vector2 Max)
        {
            return (Start.X < Min.X && End.X < Min.X) || (Start.Y < Min.Y && End.Y < Min.Y) || (Start.X > Max.X && End.X > Max.X) || (Start.Y > Max.Y && End.Y > Max.Y);
        }

        // Follows the walls from one side all the way around to it.
        void FollowWalls(Point FirstCell, DungeonSides.Sides FirstSide, DungeonSides Followed)
        {
            List<Point> ListCell = new List<Point>();
            List<DungeonSides.Sides> ListSide = new List<DungeonSides.Sides>();
            Point Cell = FirstCell;
            DungeonSides.Sides Side = FirstSide;
            while (!Followed.IsMarked(Cell, Side))
            {
                Followed.Mark(Cell, Side, 0f, 0f);
                ListCell.Add(Cell);
                ListSide.Add(Side);
                Point Ahead = Cell + DungeonSides.GetAlong(Side);
                if (Marks.IsMarked(Cell, DungeonSides.GetNext(Side)))
                {
                    Side = DungeonSides.GetNext(Side);
                }
                else if (Marks.IsMarked(Ahead, Side))
                {
                    Cell = Ahead;
                }
                else
                {
                    Cell = Ahead + DungeonSides.GetOutward(Side);
                    Side = DungeonSides.GetPrevious(Side);
                }
            }

            DungeonWallLoop Loop = new DungeonWallLoop();
            for (int S = 0; S < ListCell.Count; S++)
            {
                int Previous = (S + ListCell.Count - 1) % ListCell.Count;
                DungeonCell ClosedCell = Plan.Floor.At(ListCell[S].X, ListCell[S].Y);
                DungeonCell PreviousCell = Plan.Floor.At(ListCell[Previous].X, ListCell[Previous].Y);
                DungeonTheme Theme = Plan.GetTheme(ClosedCell);
                bool IsJoint = ClosedCell.RoomId != PreviousCell.RoomId || Theme != Plan.GetTheme(PreviousCell);
                if (IsJoint || ListSide[S] != ListSide[Previous])
                {
                    Point CellCorner = DungeonSides.GetStart(ListCell[S], ListSide[S]);
                    Vector2 Position = CellCorner.ToVector2() * DungeonKit.CellSize;
                    Loop.ListCorner.Add(new DungeonWallCorner(Position, ClosedCell.RoomId, IsJoint, CellCorner, Theme.Architect.WallShape));
                }
            }

            // The four sides around one cell of rock, each seen from the cell before it.
            if (ListCell.Count == DungeonSides.SideCount && ListSide[1] == DungeonSides.GetPrevious(FirstSide))
            {
                ListPillar.Add(FirstCell + DungeonSides.GetOutward(FirstSide));
            }
            else
            {
                ListLoop.Add(Loop);
            }
        }

        // Between two straight lines that end at these points.
        static float GetDistance(Vector2 FirstStart, Vector2 FirstEnd, Vector2 SecondStart, Vector2 SecondEnd)
        {
            if (IsCrossed(FirstStart, FirstEnd, SecondStart, SecondEnd))
            {
                return 0f;
            }

            float StartDistance = MathF.Min(GetDistance(FirstStart, SecondStart, SecondEnd), GetDistance(SecondStart, FirstStart, FirstEnd));
            float EndDistance = MathF.Min(GetDistance(FirstEnd, SecondStart, SecondEnd), GetDistance(SecondEnd, FirstStart, FirstEnd));
            return MathF.Min(StartDistance, EndDistance);
        }

        static float GetDistance(Vector2 Point, Vector2 Start, Vector2 End)
        {
            Vector2 Span = End - Start;
            float Along = MathHelper.Clamp(Vector2.Dot(Point - Start, Span) / Span.LengthSquared(), 0f, 1f);
            return Vector2.Distance(Point, Start + Span * Along);
        }

        static bool IsCrossed(Vector2 FirstStart, Vector2 FirstEnd, Vector2 SecondStart, Vector2 SecondEnd)
        {
            return GetSide(FirstStart, FirstEnd, SecondStart) * GetSide(FirstStart, FirstEnd, SecondEnd) < 0f
                && GetSide(SecondStart, SecondEnd, FirstStart) * GetSide(SecondStart, SecondEnd, FirstEnd) < 0f;
        }

        static float GetSide(Vector2 Start, Vector2 End, Vector2 Point)
        {
            return (End.X - Start.X) * (Point.Y - Start.Y) - (End.Y - Start.Y) * (Point.X - Start.X);
        }
    }
}
