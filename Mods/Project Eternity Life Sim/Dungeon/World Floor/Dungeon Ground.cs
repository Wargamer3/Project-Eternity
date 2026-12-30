using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The open ground of a floor within the line of its walls: its open cells, and the rock beside them that the walls leave out.
    public sealed class DungeonGround
    {
        // What a wall leaves out of a cell of rock counts from this far inside the cell.
        const float LeastOpening = 1f;
        // How far in front of a wall the ground it closes is looked at.
        const float FrontDistance = 4f;
        // A corner that turns less than this, in radians, doesn't show.
        const float LeastTurn = 0.2f;
        // The most times the tips of a wall are worn.
        const int TipPassCount = 2;

        // The cells of rock the line of the walls goes through.
        public readonly List<DungeonOpening> ListOpening;
        public readonly List<Point> ListPillar;
        readonly DungeonFloorPlan Plan;
        readonly DungeonWallOutline Outline;
        // Whether each cell has open ground: all of it for an open cell, some of it for a cell of rock the walls go through.
        readonly bool[] ArrayOpen;
        readonly bool[] ArrayPillar;
        // Null for a cell the walls leave whole.
        readonly DungeonOpening[] ArrayOpening;
        // The walls that cross each row of cells.
        readonly List<DungeonWallRun>[] ArrayRowWall;
        readonly List<DungeonWallRun> ListWall;

        public DungeonGround(DungeonFloorPlan Plan)
        {
            this.Plan = Plan;
            Outline = new DungeonWallOutline(Plan);
            ShapeWalls();
            ListPillar = Outline.ListPillar;
            ListOpening = new List<DungeonOpening>();
            ListWall = new List<DungeonWallRun>();
            ArrayOpen = new bool[Plan.Floor.Cells.Length];
            ArrayPillar = new bool[Plan.Floor.Cells.Length];
            ArrayOpening = new DungeonOpening[Plan.Floor.Cells.Length];
            ArrayRowWall = new List<DungeonWallRun>[Plan.Floor.Height];
            for (int R = 0; R < ArrayRowWall.Length; R++)
            {
                ArrayRowWall[R] = new List<DungeonWallRun>();
            }

            foreach (DungeonWallLoop WallLoop in Outline.ListLoop)
            {
                for (int C = 0; C < WallLoop.ListCorner.Count; C++)
                {
                    AddWall(CreateWall(WallLoop, C));
                }
            }

            foreach (DungeonCell FloorCell in Plan.Floor.Cells)
            {
                if (FloorCell.Walkable())
                {
                    ArrayOpen[GetIndex(FloorCell.X, FloorCell.Y)] = true;
                }
                else
                {
                    AddOpening(FloorCell);
                }
            }

            foreach (Point PillarCell in ListPillar)
            {
                ArrayOpen[GetIndex(PillarCell.X, PillarCell.Y)] = true;
                ArrayPillar[GetIndex(PillarCell.X, PillarCell.Y)] = true;
            }
        }

        // The tips are worn after the steps are cut, and rough walls break up last.
        void ShapeWalls()
        {
            DungeonCornerCutter Cutter = new DungeonCornerCutter(Outline);
            Cutter.CutSteps();
            for (int P = 0; P < TipPassCount; P++)
            {
                Cutter.CutTips(P);
            }

            new DungeonWallRoughener(Outline, Plan.Floor.VisualSeed).Roughen();
        }

        // The way from a room into a hall, from the end of the room's wall on one side to the one on the other.
        public DungeonWallRun GetWidened(DungeonWallRun MouthRun)
        {
            Vector2 Start = GetMouthEnd(MouthRun.Start);
            Vector2 End = GetMouthEnd(MouthRun.End);
            return new DungeonWallRun(MouthRun.GroupIndex, MouthRun.RoomId, Start, End, MouthRun.Base, MouthRun.Top, 0f, 0f);
        }

        // Where the wall of a room ends beside a hall that enters it, for the corner of the cells where they met.
        Vector2 GetMouthEnd(Vector2 CellPosition)
        {
            Point CellCorner = (CellPosition / DungeonKit.CellSize).ToPoint();
            foreach (DungeonWallLoop WallLoop in Outline.ListLoop)
            {
                foreach (DungeonWallCorner WallCorner in WallLoop.ListCorner)
                {
                    if (WallCorner.IsJoint && WallCorner.CellCorner == CellCorner)
                    {
                        return WallCorner.Position;
                    }
                }
            }

            return CellPosition;
        }

        // The corners of rock that jut into the open.
        public List<DungeonJuttingCorner> GetJuttingCorners()
        {
            List<DungeonJuttingCorner> ListJutting = new List<DungeonJuttingCorner>();
            foreach (DungeonWallLoop WallLoop in Outline.ListLoop)
            {
                for (int C = 0; C < WallLoop.ListCorner.Count; C++)
                {
                    if (WallLoop.GetTurn(C) < -LeastTurn)
                    {
                        Vector2 Facing = Vector2.Normalize(WallLoop.GetFacing(C - 1) + WallLoop.GetFacing(C));
                        DungeonWallCorner WallCorner = WallLoop.ListCorner[C];
                        Vector2 Position = WallCorner.Position;
                        float Top = MathF.Max(Plan.GetRoomCeiling(WallLoop.GetCorner(C - 1).RoomId), Plan.GetRoomCeiling(WallCorner.RoomId));
                        int GroupIndex = Plan.GetGroupIndex(GetFrontCell(Position + Facing * FrontDistance));
                        ListJutting.Add(new DungeonJuttingCorner(Position, Facing, Top, WallCorner.IsJoint, GroupIndex));
                    }
                }
            }

            return ListJutting;
        }

        // The walls, each split where the rooms on its two ends are built apart.
        public List<DungeonWallRun> GetWallRuns()
        {
            List<DungeonWallRun> ListRun = new List<DungeonWallRun>();
            foreach (DungeonWallRun Wall in ListWall)
            {
                ShareWall(Wall, ListRun);
            }

            return ListRun;
        }

        // The open cell or the cell of the sea the point stands on, or the nearest open one when it stands past the cells, before a wall. Null in the rock.
        public DungeonCell GetCell(Vector2 Point)
        {
            int X = Convert.ToInt32(MathF.Floor(Point.X / DungeonKit.CellSize));
            int Y = Convert.ToInt32(MathF.Floor(Point.Y / DungeonKit.CellSize));
            DungeonCell PointCell = Plan.Floor.At(X, Y);
            if (PointCell == null || PointCell.Walkable() || PointCell.Role == DungeonRole.Sea)
            {
                return PointCell;
            }

            if (!ArrayOpen[GetIndex(X, Y)] || !IsBeforeWalls(Point))
            {
                return null;
            }

            return GetNearestCell(X, Y, Point, GetGroundCell(new Point(X, Y)));
        }

        // The open cell the ground of this one goes on from, at the same height: the cell itself when it is open. Null in the rock.
        public DungeonCell GetGroundCell(Point Cell)
        {
            DungeonCell FloorCell = Plan.Floor.At(Cell.X, Cell.Y);
            if (FloorCell == null || FloorCell.Walkable())
            {
                return FloorCell;
            }

            if (ArrayPillar[GetIndex(Cell.X, Cell.Y)])
            {
                return GetLowestNeighbor(Cell);
            }

            DungeonOpening Opening = ArrayOpening[GetIndex(Cell.X, Cell.Y)];
            if (Opening == null)
            {
                return null;
            }

            return Opening.NearCell;
        }

        // Around a pillar, where every side is open.
        DungeonCell GetLowestNeighbor(Point PillarCell)
        {
            DungeonCell LowestCell = Plan.GetNeighbor(PillarCell, DungeonSides.Sides.North);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                DungeonCell SideCell = Plan.GetNeighbor(PillarCell, Side);
                if (Plan.GetLevel(SideCell) < Plan.GetLevel(LowestCell))
                {
                    LowestCell = SideCell;
                }
            }

            return LowestCell;
        }

        // The height of the lowest ceiling over the point, which is not in the rock: two hang over some of the ground where a room meets a lower hall.
        public float GetLowestCeiling(Vector2 Point)
        {
            DungeonOpening Opening = ArrayOpening[GetPointIndex(Point)];
            if (Opening == null)
            {
                return Plan.GetCeiling(GetCell(Point));
            }

            float LowestCeiling = float.MaxValue;
            foreach (float Ceiling in Opening.ListCeiling)
            {
                LowestCeiling = MathF.Min(LowestCeiling, Ceiling);
            }

            return LowestCeiling;
        }

        // Whether the point of the floor is on the cell of a pillar.
        public bool HasPillar(Vector2 Point)
        {
            return ArrayPillar[GetPointIndex(Point)];
        }

        void AddWall(DungeonWallRun Wall)
        {
            ListWall.Add(Wall);
            int FirstRow = Convert.ToInt32(MathF.Floor(MathF.Min(Wall.Start.Y, Wall.End.Y) / DungeonKit.CellSize));
            int LastRow = Convert.ToInt32(MathF.Floor(MathF.Max(Wall.Start.Y, Wall.End.Y) / DungeonKit.CellSize));
            for (int R = Math.Max(0, FirstRow); R <= Math.Min(LastRow, ArrayRowWall.Length - 1); R++)
            {
                ArrayRowWall[R].Add(Wall);
            }
        }

        DungeonWallRun CreateWall(DungeonWallLoop WallLoop, int CornerIndex)
        {
            DungeonWallCorner Start = WallLoop.GetCorner(CornerIndex);
            DungeonWallCorner End = WallLoop.GetCorner(CornerIndex + 1);
            float Top = Plan.GetRoomCeiling(Start.RoomId);
            float TopBefore = Plan.GetRoomCeiling(WallLoop.GetCorner(CornerIndex - 1).RoomId);
            float TopAfter = Plan.GetRoomCeiling(End.RoomId);
            float StartReach = DungeonWallRun.GetStartReach(WallLoop.GetTurn(CornerIndex), Top < TopBefore);
            float EndReach = DungeonWallRun.GetEndReach(WallLoop.GetTurn(CornerIndex + 1), TopAfter < Top);
            if (EndReach > 0f && Outline.IsPinched(End.CellCorner))
            {
                EndReach = 0f;
            }

            Vector2 Front = (Start.Position + End.Position) * 0.5f + WallLoop.GetFacing(CornerIndex) * FrontDistance;
            int GroupIndex = Plan.GetGroupIndex(GetFrontCell(Front));
            return new DungeonWallRun(GroupIndex, Start.RoomId, Start.Position, End.Position, 0f, Top, StartReach, EndReach);
        }

        // Shares the wall between the groups of the cells before it, from one length of a cell to the next.
        void ShareWall(DungeonWallRun Wall, List<DungeonWallRun> ListRun)
        {
            int PartCount = DungeonWallRun.CountParts(Wall.GetLength(), DungeonKit.CellSize);
            Vector2 Part = (Wall.End - Wall.Start) / PartCount;
            int FirstPart = 0;
            int GroupIndex = GetPartGroupIndex(Wall, Part, 0);
            for (int P = 1; P <= PartCount; P++)
            {
                int NextGroupIndex = -1;
                if (P < PartCount)
                {
                    NextGroupIndex = GetPartGroupIndex(Wall, Part, P);
                }

                if (NextGroupIndex == GroupIndex)
                {
                    continue;
                }

                float StartReach = 0f;
                float EndReach = 0f;
                if (FirstPart == 0)
                {
                    StartReach = Wall.StartReach;
                }

                if (P == PartCount)
                {
                    EndReach = Wall.EndReach;
                }

                ListRun.Add(new DungeonWallRun(GroupIndex, Wall.RoomId, Wall.Start + Part * FirstPart, Wall.Start + Part * P, Wall.Base, Wall.Top, StartReach, EndReach));
                FirstPart = P;
                GroupIndex = NextGroupIndex;
            }
        }

        int GetPartGroupIndex(DungeonWallRun Wall, Vector2 Part, int PartIndex)
        {
            return Plan.GetGroupIndex(GetFrontCell(Wall.Start + Part * (PartIndex + 0.5f) + Wall.GetFacing() * FrontDistance));
        }

        // The open cell a wall is seen from.
        DungeonCell GetFrontCell(Vector2 Front)
        {
            int X = Convert.ToInt32(MathF.Floor(Front.X / DungeonKit.CellSize));
            int Y = Convert.ToInt32(MathF.Floor(Front.Y / DungeonKit.CellSize));
            DungeonCell FrontCell = Plan.Floor.At(X, Y);
            if (FrontCell.Walkable())
            {
                return FrontCell;
            }

            return GetNearestCell(X, Y, Front, null);
        }

        // Among the open cells around this one, those as high as LevelCell only when there is one.
        DungeonCell GetNearestCell(int X, int Y, Vector2 Point, DungeonCell LevelCell)
        {
            DungeonCell NearestCell = null;
            float NearestDistance = float.MaxValue;
            for (int OffsetY = -1; OffsetY <= 1; OffsetY++)
            {
                for (int OffsetX = -1; OffsetX <= 1; OffsetX++)
                {
                    DungeonCell NearCell = Plan.Floor.At(X + OffsetX, Y + OffsetY);
                    if (NearCell == null || !NearCell.Walkable() || (LevelCell != null && Plan.GetLevel(NearCell) != Plan.GetLevel(LevelCell)))
                    {
                        continue;
                    }

                    float Distance = Vector2.DistanceSquared(DungeonFloorLayout.GetCenter(NearCell), Point);
                    if (Distance < NearestDistance)
                    {
                        NearestDistance = Distance;
                        NearestCell = NearCell;
                    }
                }
            }

            return NearestCell;
        }

        // Counts the walls between the point and the edge of the floor: an odd count for a point the walls go around.
        bool IsBeforeWalls(Vector2 Point)
        {
            int Row = Convert.ToInt32(MathF.Floor(Point.Y / DungeonKit.CellSize));
            bool IsInside = false;
            foreach (DungeonWallRun RowWall in ArrayRowWall[Row])
            {
                bool IsAcross = (RowWall.Start.Y > Point.Y) != (RowWall.End.Y > Point.Y);
                if (IsAcross && Point.X < MathHelper.Lerp(RowWall.Start.X, RowWall.End.X, (Point.Y - RowWall.Start.Y) / (RowWall.End.Y - RowWall.Start.Y)))
                {
                    IsInside = !IsInside;
                }
            }

            return IsInside;
        }

        void AddOpening(DungeonCell RockCell)
        {
            Vector2 Min = new Vector2(RockCell.X, RockCell.Y) * DungeonKit.CellSize + new Vector2(LeastOpening);
            Vector2 Max = Min + new Vector2(DungeonKit.CellSize - LeastOpening * 2f);
            DungeonOpening Opening = new DungeonOpening(new Point(RockCell.X, RockCell.Y));
            foreach (DungeonWallRun RowWall in ArrayRowWall[RockCell.Y])
            {
                if (!Crosses(RowWall, Min, Max))
                {
                    continue;
                }

                if (Opening.NearCell == null)
                {
                    Vector2 Front = Vector2.Clamp((RowWall.Start + RowWall.End) * 0.5f, Min, Max) + RowWall.GetFacing() * FrontDistance;
                    Opening.NearCell = GetNearestCell(RockCell.X, RockCell.Y, Front, null);
                }

                if (!Opening.ListCeiling.Contains(RowWall.Top))
                {
                    Opening.ListCeiling.Add(RowWall.Top);
                }
            }

            if (Opening.NearCell != null)
            {
                ListOpening.Add(Opening);
                ArrayOpening[GetIndex(RockCell.X, RockCell.Y)] = Opening;
                ArrayOpen[GetIndex(RockCell.X, RockCell.Y)] = true;
            }
        }

        // Whether some of the wall stands within the bounds.
        static bool Crosses(DungeonWallRun Wall, Vector2 Min, Vector2 Max)
        {
            Vector2 Span = Wall.End - Wall.Start;
            float First = 0f;
            float Last = 1f;
            return NarrowSpan(Wall.Start.X, Span.X, Min.X, Max.X, ref First, ref Last) && NarrowSpan(Wall.Start.Y, Span.Y, Min.Y, Max.Y, ref First, ref Last);
        }

        // Keeps the shares of the span that stand between the two bounds on one axis. False when none does.
        static bool NarrowSpan(float Start, float Length, float Min, float Max, ref float First, ref float Last)
        {
            if (MathF.Abs(Length) < 0.001f)
            {
                return Start >= Min && Start <= Max;
            }

            float AtMin = (Min - Start) / Length;
            float AtMax = (Max - Start) / Length;
            First = MathF.Max(First, MathF.Min(AtMin, AtMax));
            Last = MathF.Min(Last, MathF.Max(AtMin, AtMax));
            return First < Last;
        }

        int GetPointIndex(Vector2 Point)
        {
            return GetIndex(Convert.ToInt32(MathF.Floor(Point.X / DungeonKit.CellSize)), Convert.ToInt32(MathF.Floor(Point.Y / DungeonKit.CellSize)));
        }

        int GetIndex(int X, int Y)
        {
            return Y * Plan.Floor.Width + X;
        }
    }
}
