using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds a way between two cells around the rooms drawn by hand, with as few turns as it can.
    public sealed class StraightHallRoute
    {
        const int EdgeCells = 2;
        const int TurnCost = 6;

        static readonly Point[] ArraySide = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };

        readonly DungeonFloor Floor;
        readonly Point Start;
        readonly Point End;
        // By cell and heading: the shortest way found there, and the state it comes from.
        readonly int[] ArrayCost;
        readonly int[] ArrayPrevious;
        readonly PriorityQueue<int, int> ListReached;

        public StraightHallRoute(DungeonFloor Floor, Point Start, Point End)
        {
            this.Floor = Floor;
            this.Start = Start;
            this.End = End;
            ArrayCost = new int[Floor.Cells.Length * ArraySide.Length];
            ArrayPrevious = new int[ArrayCost.Length];
            Array.Fill(ArrayCost, int.MaxValue);
            Array.Fill(ArrayPrevious, -1);
            ListReached = new PriorityQueue<int, int>();
        }

        // From one end to the other. Empty when no way leads there.
        public List<Point> GetCells()
        {
            for (int H = 0; H < ArraySide.Length; H++)
            {
                int StartState = GetState(Start, H);
                ArrayCost[StartState] = 0;
                ListReached.Enqueue(StartState, 0);
            }

            while (ListReached.Count > 0)
            {
                int State = ListReached.Dequeue();
                if (GetCell(State) == End)
                {
                    return GetCellsTo(State);
                }

                ReachAround(State);
            }

            return new List<Point>();
        }

        void ReachAround(int State)
        {
            for (int H = 0; H < ArraySide.Length; H++)
            {
                Point NextCell = GetCell(State) + ArraySide[H];
                if (!IsInFloor(NextCell) || Floor.SetKeptCell.Contains(Floor.At(NextCell.X, NextCell.Y)))
                {
                    continue;
                }

                int NextCost = ArrayCost[State] + 1;
                if (H != State % ArraySide.Length)
                {
                    NextCost += TurnCost;
                }

                int NextState = GetState(NextCell, H);
                if (NextCost < ArrayCost[NextState])
                {
                    ArrayCost[NextState] = NextCost;
                    ArrayPrevious[NextState] = State;
                    ListReached.Enqueue(NextState, NextCost);
                }
            }
        }

        List<Point> GetCellsTo(int EndState)
        {
            List<Point> ListCell = new List<Point>();
            for (int S = EndState; S >= 0; S = ArrayPrevious[S])
            {
                ListCell.Add(GetCell(S));
            }

            return ListCell;
        }

        bool IsInFloor(Point Cell)
        {
            return Cell.X >= EdgeCells && Cell.Y >= EdgeCells && Cell.X < Floor.Width - EdgeCells && Cell.Y < Floor.Height - EdgeCells;
        }

        int GetState(Point Cell, int Heading)
        {
            return (Cell.Y * Floor.Width + Cell.X) * ArraySide.Length + Heading;
        }

        Point GetCell(int State)
        {
            int Index = State / ArraySide.Length;
            return new Point(Index % Floor.Width, Index / Floor.Width);
        }
    }
}
