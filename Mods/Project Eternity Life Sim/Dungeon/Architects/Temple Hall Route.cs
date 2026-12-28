using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the way of a temple's hall between two rooms, or out of one: straight or slanted, from the middle of a side to the middle of another, turning by half angles only, clear
    // of the other rooms where it can. A hall is a row of cell pairs, standing across its way, and each step moves the pair to one of the eight cells around.
    public sealed class TempleHallRoute
    {
        public const int HallCells = 2;
        const int HeadingCount = 8;
        const int EdgeCells = 2;
        const float TurnCost = 0.7f;
        const float DugCellCost = 0.6f;
        const float BesideHallCost = 1.5f;
        const float BesideRoomCost = 6f;
        const float RoomCost = 25f;

        // From east, clockwise.
        static readonly Point[] ArrayStep = new Point[]
        {
            new Point(1, 0), new Point(1, 1), new Point(0, 1), new Point(-1, 1), new Point(-1, 0), new Point(-1, -1), new Point(0, -1), new Point(1, -1),
        };

        readonly DungeonFloor Floor;
        readonly int StartRoomId;
        // What it costs to dig each cell. Negative where a hall can't go.
        readonly float[] ArrayCellCost;
        // By place and heading: the cheapest way found there, and the state it comes from.
        readonly float[] ArrayCost;
        readonly int[] ArrayPrevious;
        readonly PriorityQueue<int, float> ListReached;
        // The states a way may end in.
        readonly HashSet<int> SetEnd;

        public TempleHallRoute(DungeonFloor Floor, int StartRoomId, int EndRoomId)
            : this(Floor, StartRoomId)
        {
            for (int H = 0; H < HeadingCount; H += 2)
            {
                // It enters the room against the way that side faces.
                foreach (Point EndDoor in GetDoors(EndRoomId, H))
                {
                    SetEnd.Add(GetState(EndDoor, (H + HeadingCount / 2) % HeadingCount));
                }
            }
        }

        // To a cell where it heads outward, along a row or a column.
        public TempleHallRoute(DungeonFloor Floor, int StartRoomId, Point End, Point Outward)
            : this(Floor, StartRoomId)
        {
            SetEnd.Add(GetState(End, Array.IndexOf(ArrayStep, Outward)));
        }

        TempleHallRoute(DungeonFloor Floor, int StartRoomId)
        {
            this.Floor = Floor;
            this.StartRoomId = StartRoomId;
            ArrayCellCost = new float[Floor.Cells.Length];
            ArrayCost = new float[Floor.Cells.Length * HeadingCount];
            ArrayPrevious = new int[ArrayCost.Length];
            ListReached = new PriorityQueue<int, float>();
            SetEnd = new HashSet<int>();
            Array.Fill(ArrayCost, float.MaxValue);
            Array.Fill(ArrayPrevious, -1);
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                ArrayCellCost[FloorCell.Y * Floor.Width + FloorCell.X] = GetCellCost(FloorCell);
            }
        }

        // The cells to dig. Empty when no way leads there.
        public List<Point> GetCells()
        {
            for (int H = 0; H < HeadingCount; H += 2)
            {
                // It leaves the room the way that side faces.
                foreach (Point StartDoor in GetDoors(StartRoomId, H))
                {
                    int StartState = GetState(StartDoor, H);
                    ArrayCost[StartState] = 0f;
                    ListReached.Enqueue(StartState, 0f);
                }
            }

            while (ListReached.TryDequeue(out int State, out float Cost))
            {
                if (SetEnd.Contains(State))
                {
                    return GetCellsTo(State);
                }

                if (Cost <= ArrayCost[State])
                {
                    ReachAround(State);
                }
            }

            return new List<Point>();
        }

        void ReachAround(int State)
        {
            Point Place = GetPlace(State);
            int Heading = State % HeadingCount;
            for (int T = -1; T <= 1; T++)
            {
                int NextHeading = (Heading + T + HeadingCount) % HeadingCount;
                Point NextPlace = Place + ArrayStep[NextHeading];
                float StepCost = GetPairCost(NextPlace, NextHeading);
                if (StepCost < 0f)
                {
                    continue;
                }

                StepCost *= ArrayStep[NextHeading].ToVector2().Length();
                float NextCost = ArrayCost[State] + StepCost + Math.Abs(T) * TurnCost;
                int NextState = GetState(NextPlace, NextHeading);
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
            int State = EndState;
            int NextHeading = EndState % HeadingCount;
            while (State >= 0)
            {
                Point Place = GetPlace(State);
                int Heading = State % HeadingCount;
                ListCell.Add(Place);
                ListCell.Add(Place + GetPairOffset(Heading));
                ListCell.Add(Place + GetPairOffset(NextHeading));
                NextHeading = Heading;
                State = ArrayPrevious[State];
            }

            return ListCell;
        }

        // The first cells of the pairs outside the room that a hall can leave it by on that side: before each way in of a room drawn by hand.
        List<Point> GetDoors(int RoomId, int Heading)
        {
            List<Point> ListDoor = new List<Point>();
            if (!Floor.RoomDetails[RoomId].IsDrawn)
            {
                ListDoor.Add(GetDoor(Floor.Rooms[RoomId], Heading));
                return ListDoor;
            }

            foreach (DungeonWayIn WayIn in Floor.RoomDetails[RoomId].ListWayIn)
            {
                if (WayIn.Outward == ArrayStep[Heading])
                {
                    ListDoor.Add(WayIn.GetHallEnd());
                }
            }

            return ListDoor;
        }

        // The first cell of the pair outside the room, in the middle of the side it leaves by.
        static Point GetDoor(Rectangle Room, int Heading)
        {
            Point Middle = Room.Center - new Point(1);
            switch (Heading)
            {
                case 0:
                    return new Point(Room.Right, Middle.Y);

                case 2:
                    return new Point(Middle.X, Room.Bottom);

                case 4:
                    return new Point(Room.Left - 1, Middle.Y);

                default:
                    return new Point(Middle.X, Room.Top - 1);
            }
        }

        // From the first cell of a pair to its second: side by side on a way up or down the floor, one above the other on any other.
        static Point GetPairOffset(int Heading)
        {
            if (ArrayStep[Heading].X == 0)
            {
                return new Point(1, 0);
            }

            return new Point(0, 1);
        }

        float GetPairCost(Point Place, int Heading)
        {
            float FirstCost = GetCost(Place);
            float SecondCost = GetCost(Place + GetPairOffset(Heading));
            if (FirstCost < 0f || SecondCost < 0f)
            {
                return -1f;
            }

            return (FirstCost + SecondCost) * 0.5f;
        }

        float GetCost(Point Cell)
        {
            if (Floor.At(Cell.X, Cell.Y) == null)
            {
                return -1f;
            }

            return ArrayCellCost[Cell.Y * Floor.Width + Cell.X];
        }

        float GetCellCost(DungeonCell Cell)
        {
            if (Cell.X < EdgeCells || Cell.Y < EdgeCells || Cell.X >= Floor.Width - EdgeCells || Cell.Y >= Floor.Height - EdgeCells)
            {
                return -1f;
            }

            if (Floor.SetKeptCell.Contains(Cell))
            {
                return -1f;
            }

            if (Cell.RoomId >= 0)
            {
                return RoomCost;
            }

            bool IsBesideHall = false;
            for (int H = 0; H < HeadingCount; H++)
            {
                DungeonCell NearCell = Floor.At(Cell.X + ArrayStep[H].X, Cell.Y + ArrayStep[H].Y);
                if (NearCell.RoomId >= 0)
                {
                    return BesideRoomCost;
                }

                IsBesideHall = IsBesideHall || NearCell.Walkable();
            }

            if (Cell.Walkable())
            {
                return DugCellCost;
            }

            if (IsBesideHall)
            {
                return BesideHallCost;
            }

            return 1f;
        }

        int GetState(Point Place, int Heading)
        {
            return (Place.Y * Floor.Width + Place.X) * HeadingCount + Heading;
        }

        Point GetPlace(int State)
        {
            int Index = State / HeadingCount;
            return new Point(Index % Floor.Width, Index / Floor.Width);
        }
    }
}
