using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the way of a fortress' hall from square to square, with few turns. Most halls join those already dug, and a shortcut keeps away from them, not even beside one.
    public sealed class FortressHallRoute
    {
        const int TurnCost = 3;
        const int RoomCost = 1;
        const int RockCost = 2;
        const int JoinedHallCost = 1;
        const int AvoidedHallCost = 5;
        const int BesideHallCost = 3;

        static readonly Point[] ArraySide = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };

        readonly DungeonFloor Floor;
        readonly FortressGrid Grid;
        readonly Point Start;
        readonly Point End;
        readonly bool IsShortcut;
        // By square and heading: the cheapest way found there, and the state it comes from.
        readonly int[] ArrayCost;
        readonly int[] ArrayPrevious;
        readonly PriorityQueue<int, int> ListReached;

        public FortressHallRoute(DungeonFloor Floor, FortressGrid Grid, Point Start, Point End, bool IsShortcut)
        {
            this.Floor = Floor;
            this.Grid = Grid;
            this.Start = Start;
            this.End = End;
            this.IsShortcut = IsShortcut;
            ArrayCost = new int[Grid.ColumnCount * Grid.RowCount * ArraySide.Length];
            ArrayPrevious = new int[ArrayCost.Length];
            Array.Fill(ArrayCost, int.MaxValue);
            Array.Fill(ArrayPrevious, -1);
            ListReached = new PriorityQueue<int, int>();
        }

        // From one end to the other. Empty when no way leads there.
        public List<Point> GetSquares()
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
                if (GetSquare(State) == End)
                {
                    return GetSquaresTo(State);
                }

                ReachAround(State);
            }

            return new List<Point>();
        }

        void ReachAround(int State)
        {
            Point Square = GetSquare(State);
            for (int H = 0; H < ArraySide.Length; H++)
            {
                Point NextSquare = Square + ArraySide[H];
                if (!Grid.IsClear(Square, NextSquare))
                {
                    continue;
                }

                int NextCost = ArrayCost[State] + GetSquareCost(NextSquare);
                if (H != State % ArraySide.Length)
                {
                    NextCost += TurnCost;
                }

                int NextState = GetState(NextSquare, H);
                if (NextCost < ArrayCost[NextState])
                {
                    ArrayCost[NextState] = NextCost;
                    ArrayPrevious[NextState] = State;
                    ListReached.Enqueue(NextState, NextCost);
                }
            }
        }

        int GetSquareCost(Point Square)
        {
            if (IsHall(Square))
            {
                if (IsShortcut)
                {
                    return AvoidedHallCost;
                }

                return JoinedHallCost;
            }

            Point Middle = Grid.GetMiddle(Square);
            if (Floor.At(Middle.X, Middle.Y).Walkable())
            {
                return RoomCost;
            }

            foreach (Point Side in ArraySide)
            {
                if (IsShortcut && IsHall(Square + Side))
                {
                    return RockCost + BesideHallCost;
                }
            }

            return RockCost;
        }

        bool IsHall(Point Square)
        {
            if (!Grid.Contains(Square))
            {
                return false;
            }

            Point Middle = Grid.GetMiddle(Square);
            DungeonCell MiddleCell = Floor.At(Middle.X, Middle.Y);
            return MiddleCell.Walkable() && MiddleCell.RoomId < 0;
        }

        List<Point> GetSquaresTo(int EndState)
        {
            List<Point> ListSquare = new List<Point>();
            for (int S = EndState; S >= 0; S = ArrayPrevious[S])
            {
                ListSquare.Add(GetSquare(S));
            }

            return ListSquare;
        }

        int GetState(Point Square, int Heading)
        {
            return (Square.Y * Grid.ColumnCount + Square.X) * ArraySide.Length + Heading;
        }

        Point GetSquare(int State)
        {
            int Index = State / ArraySide.Length;
            return new Point(Index % Grid.ColumnCount, Index / Grid.ColumnCount);
        }
    }
}
