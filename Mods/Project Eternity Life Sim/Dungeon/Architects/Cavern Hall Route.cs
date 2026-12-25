using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds a winding way from a cave to another, through the softest rock, clear of the other caves where it can.
    public sealed class CavernHallRoute
    {
        const int EdgeCells = 2;
        // How many cells apart the rock goes from soft to hard, and how much harder it gets.
        const int GrainCells = 4;
        const float GrainCost = 5f;
        const float DugCellCost = 0.5f;
        const float BesideRoomCost = 6f;
        // Where the rock is softer than this, the way is two cells wide.
        const float WideHardness = 0.55f;

        static readonly Point[] ArraySide = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };

        readonly DungeonFloor Floor;
        readonly int StartRoomId;
        readonly int EndRoomId;
        // In the middle of the caves, or before those drawn by hand.
        readonly Point Start;
        readonly Point End;
        readonly int Seed;
        readonly List<Point> ListCell;

        public CavernHallRoute(DungeonFloor Floor, int StartRoomId, int EndRoomId, Point Start, Point End, int Seed)
        {
            this.Floor = Floor;
            this.StartRoomId = StartRoomId;
            this.EndRoomId = EndRoomId;
            this.Start = Start;
            this.End = End;
            this.Seed = Seed;
            ListCell = FindCells();
        }

        // Every cell from one end to the other, so the caves' own cells stay clear too.
        public List<Point> GetCells()
        {
            return ListCell;
        }

        // The cells beside the way where it is wide.
        public List<Point> GetWideCells()
        {
            List<Point> ListWideCell = new List<Point>();
            foreach (Point WayCell in ListCell)
            {
                if (Floor.At(WayCell.X, WayCell.Y).RoomId >= 0 || GetHardness(WayCell) > WideHardness)
                {
                    continue;
                }

                for (int S = 1; S < 4; S++)
                {
                    Point WideCell = WayCell + new Point(S % 2, S / 2);
                    if (IsInFloor(WideCell))
                    {
                        ListWideCell.Add(WideCell);
                    }
                }
            }

            return ListWideCell;
        }

        List<Point> FindCells()
        {
            float[] ArrayCost = new float[Floor.Cells.Length];
            int[] ArrayPrevious = new int[Floor.Cells.Length];
            Array.Fill(ArrayCost, float.MaxValue);
            Array.Fill(ArrayPrevious, -1);
            PriorityQueue<Point, float> ListReached = new PriorityQueue<Point, float>();
            ArrayCost[GetIndex(Start)] = 0f;
            ListReached.Enqueue(Start, 0f);
            while (ListReached.TryDequeue(out Point Reached, out float Cost))
            {
                if (Reached == End)
                {
                    break;
                }

                foreach (Point Side in ArraySide)
                {
                    Point NextCell = Reached + Side;
                    if (!IsInFloor(NextCell) || Floor.SetKeptCell.Contains(Floor.At(NextCell.X, NextCell.Y)))
                    {
                        continue;
                    }

                    float NextCost = ArrayCost[GetIndex(Reached)] + GetCellCost(NextCell);
                    if (NextCost < ArrayCost[GetIndex(NextCell)])
                    {
                        ArrayCost[GetIndex(NextCell)] = NextCost;
                        ArrayPrevious[GetIndex(NextCell)] = GetIndex(Reached);
                        ListReached.Enqueue(NextCell, NextCost);
                    }
                }
            }

            List<Point> ListWayCell = new List<Point>();
            for (int C = GetIndex(End); C >= 0; C = ArrayPrevious[C])
            {
                ListWayCell.Add(new Point(C % Floor.Width, C / Floor.Width));
            }

            return ListWayCell;
        }

        float GetCellCost(Point Cell)
        {
            DungeonCell WayCell = Floor.At(Cell.X, Cell.Y);
            if (WayCell.Walkable())
            {
                return DugCellCost;
            }

            float Cost = 1f + GetHardness(Cell) * GrainCost;
            foreach (Point Side in ArraySide)
            {
                int NearRoomId = Floor.At(Cell.X + Side.X, Cell.Y + Side.Y).RoomId;
                if (NearRoomId >= 0 && NearRoomId != StartRoomId && NearRoomId != EndRoomId)
                {
                    return Cost + BesideRoomCost;
                }
            }

            return Cost;
        }

        // From 0 to 1, changing little by little from one cell to the next.
        float GetHardness(Point Cell)
        {
            int GrainX = Cell.X / GrainCells;
            int GrainY = Cell.Y / GrainCells;
            float ShareX = MathHelper.SmoothStep(0f, 1f, Convert.ToSingle(Cell.X % GrainCells) / GrainCells);
            float ShareY = MathHelper.SmoothStep(0f, 1f, Convert.ToSingle(Cell.Y % GrainCells) / GrainCells);
            float Near = MathHelper.Lerp(GetGrain(GrainX, GrainY), GetGrain(GrainX + 1, GrainY), ShareX);
            float Far = MathHelper.Lerp(GetGrain(GrainX, GrainY + 1), GetGrain(GrainX + 1, GrainY + 1), ShareX);
            return MathHelper.Lerp(Near, Far, ShareY);
        }

        float GetGrain(int GrainX, int GrainY)
        {
            unchecked
            {
                int Mix = GrainX * 374761393 + GrainY * 668265263 + Seed;
                Mix = (Mix ^ (Mix >> 13)) * 1274126177;
                return Convert.ToSingle((Mix ^ (Mix >> 16)) & 1023) / 1023f;
            }
        }

        bool IsInFloor(Point Cell)
        {
            return Cell.X >= EdgeCells && Cell.Y >= EdgeCells && Cell.X < Floor.Width - EdgeCells && Cell.Y < Floor.Height - EdgeCells;
        }

        int GetIndex(Point Cell)
        {
            return Cell.Y * Floor.Width + Cell.X;
        }
    }
}
