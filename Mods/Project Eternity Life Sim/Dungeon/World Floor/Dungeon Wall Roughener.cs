using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Breaks the rough walls into short stretches that sink into the rock here and there, as in a cave nobody dug.
    public sealed class DungeonWallRoughener
    {
        const float StretchLength = DungeonKit.CellSize;
        // The least and the most a corner sinks into the rock.
        const float ShallowDepth = 0.04f * DungeonKit.CellSize;
        const float DeepDepth = 0.36f * DungeonKit.CellSize;
        // A corner that closes more than this, in radians, is deep enough already.
        const float DeepTurn = 1f;
        // How far apart the points of a wall are looked at.
        const float PointDistance = 2f;
        // A wall goes through a cell from this far inside it.
        const float LeastDepth = 1f;

        readonly DungeonWallOutline Outline;
        readonly Random Dice;
        // The height of the ceiling over each cell of rock the walls go through.
        readonly Dictionary<Point, float> DicCeilingByCell;

        public DungeonWallRoughener(DungeonWallOutline Outline, int Seed)
        {
            this.Outline = Outline;
            Dice = new Random(Seed);
            DicCeilingByCell = new Dictionary<Point, float>();
        }

        public void Roughen()
        {
            foreach (DungeonWallLoop WallLoop in Outline.ListLoop)
            {
                SplitWalls(WallLoop);
                for (int C = 0; C < WallLoop.ListCorner.Count; C++)
                {
                    CoverCells(WallLoop.GetCorner(C).Position, WallLoop.GetCorner(C + 1).Position, Outline.GetCeiling(WallLoop.GetCorner(C).RoomId));
                }
            }

            foreach (DungeonWallLoop WallLoop in Outline.ListLoop)
            {
                for (int C = 0; C < WallLoop.ListCorner.Count; C++)
                {
                    DungeonWallCorner RoughCorner = WallLoop.ListCorner[C];
                    if (RoughCorner.Shape.IsRough && !RoughCorner.IsJoint && WallLoop.GetTurn(C) < DeepTurn)
                    {
                        SinkCorner(WallLoop, C);
                    }
                }
            }
        }

        static void SplitWalls(DungeonWallLoop WallLoop)
        {
            for (int C = WallLoop.ListCorner.Count - 1; C >= 0; C--)
            {
                DungeonWallCorner First = WallLoop.ListCorner[C];
                if (!First.Shape.IsRough)
                {
                    continue;
                }

                Vector2 Span = WallLoop.GetSpan(C);
                int StretchCount = Convert.ToInt32(MathF.Round(Span.Length() / StretchLength));
                for (int S = StretchCount - 1; S > 0; S--)
                {
                    WallLoop.ListCorner.Insert(C + 1, new DungeonWallCorner(First.Position + Span * S / StretchCount, First.RoomId, false, First.CellCorner, First.Shape));
                }
            }
        }

        void SinkCorner(DungeonWallLoop WallLoop, int CornerIndex)
        {
            DungeonWallCorner SunkCorner = WallLoop.ListCorner[CornerIndex];
            Vector2 Facing = Vector2.Normalize(WallLoop.GetFacing(CornerIndex - 1) + WallLoop.GetFacing(CornerIndex));
            Vector2 SunkPosition = SunkCorner.Position - Facing * MathHelper.Lerp(ShallowDepth, DeepDepth, Convert.ToSingle(Dice.NextDouble()));
            Vector2 Before = WallLoop.GetCorner(CornerIndex - 1).Position;
            Vector2 After = WallLoop.GetCorner(CornerIndex + 1).Position;
            float CeilingBefore = Outline.GetCeiling(WallLoop.GetCorner(CornerIndex - 1).RoomId);
            float CeilingAfter = Outline.GetCeiling(SunkCorner.RoomId);
            if (IsUnderOtherCeiling(Before, SunkPosition, CeilingBefore) || IsUnderOtherCeiling(SunkPosition, After, CeilingAfter))
            {
                return;
            }

            if (Outline.HasRockBehind(Before, SunkPosition, WallLoop, CornerIndex - 2, CornerIndex + 1)
                && Outline.HasRockBehind(SunkPosition, After, WallLoop, CornerIndex - 2, CornerIndex + 1))
            {
                SunkCorner.Position = SunkPosition;
                CoverCells(Before, SunkPosition, CeilingBefore);
                CoverCells(SunkPosition, After, CeilingAfter);
            }
        }

        // Whether the wall would go through a cell that a wall of another height goes through: the lower ceiling, which covers the whole cell, would hang in the higher room.
        bool IsUnderOtherCeiling(Vector2 Start, Vector2 End, float Ceiling)
        {
            foreach (Point CrossedCell in GetCrossedCells(Start, End))
            {
                float CellCeiling;
                if (DicCeilingByCell.TryGetValue(CrossedCell, out CellCeiling) && CellCeiling != Ceiling)
                {
                    return true;
                }
            }

            return false;
        }

        void CoverCells(Vector2 Start, Vector2 End, float Ceiling)
        {
            foreach (Point CrossedCell in GetCrossedCells(Start, End))
            {
                DicCeilingByCell[CrossedCell] = Ceiling;
            }
        }

        // The cells the wall goes through. It only follows the sides of the others.
        static HashSet<Point> GetCrossedCells(Vector2 Start, Vector2 End)
        {
            HashSet<Point> SetCell = new HashSet<Point>();
            int PartCount = DungeonWallRun.CountParts(Vector2.Distance(Start, End), PointDistance);
            Vector2 Part = (End - Start) / PartCount;
            for (int P = 0; P <= PartCount; P++)
            {
                Vector2 WallPoint = Start + Part * P;
                Point Cell = Vector2.Floor(WallPoint / DungeonKit.CellSize).ToPoint();
                Vector2 FromCenter = WallPoint - DungeonKit.GetCenter(Cell);
                if (MathF.Max(MathF.Abs(FromCenter.X), MathF.Abs(FromCenter.Y)) < DungeonKit.CellSize * 0.5f - LeastDepth)
                {
                    SetCell.Add(Cell);
                }
            }

            return SetCell;
        }
    }
}
