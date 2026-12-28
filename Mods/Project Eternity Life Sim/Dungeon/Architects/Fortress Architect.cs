using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Great straight halls on a grid, some of them cut in two by a wall or raised at one end, joined by corridors as wide as a cart that sometimes run on to nowhere.
    public sealed class FortressArchitect : DungeonArchitect
    {
        // In squares of the grid.
        const int SmallestRoom = 2;
        const int UsualRoom = 3;
        const int LargestRoom = 4;
        // On a floor with fewer squares than this from side to side, a group arrives in a room of one square, and the others are closer together and take a share of the floor at most.
        const int UsualFloor = 10;
        const int RoomsAcross = 3;
        const int SquaresPerRoom = 26;
        const int SquaresPerCloseRoom = 13;
        const int FewestRooms = 4;
        const int MostRooms = 32;
        const int PlaceAttempts = 60;
        // The cells left around a room drawn by hand, enough for a corridor of the grid wherever the room stands.
        const int DrawnGapCells = FortressGrid.SquareCells * 2 - 1;
        // One turn out of this many runs on, up to this many squares.
        const int DeadEndEvery = 3;
        const int LongestDeadEnd = 2;
        // Out of ten halls, how many are cut in two, and how many more are raised at one end.
        const int DividedShare = 4;
        const int RaisedShare = 3;
        // How deep a raised end is, before its steps.
        const int RaisedCells = FortressGrid.HallCells;

        static readonly Point[] ArraySide = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };

        public FortressArchitect()
            : base(64, 64, true, new DungeonWallShape(false, 0f, new float[0], false))
        {
        }

        public override void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice)
        {
            Point ArrivalCell = Link;
            if (Link.X < 0)
            {
                ArrivalCell = new Point(Dice.Next(Floor.Width / 4, Floor.Width * 3 / 4), Dice.Next(Floor.Height / 4, Floor.Height * 3 / 4));
            }

            FortressGrid Grid = new FortressGrid(Floor, ArrivalCell);
            Rectangle ArrivalSquares = new Rectangle(Grid.GetSquare(ArrivalCell), new Point(1, 1));
            int RoomShare = SquaresPerCloseRoom;
            if (Math.Min(Grid.ColumnCount, Grid.RowCount) >= UsualFloor)
            {
                RoomShare = SquaresPerRoom;
                ArrivalSquares.Inflate(1, 1);
                ArrivalSquares = Rectangle.Intersect(ArrivalSquares, new Rectangle(0, 0, Grid.ColumnCount, Grid.RowCount));
            }

            DigRoom(Floor, Grid.GetCells(ArrivalSquares), Dice);
            DigPlannedRooms(Floor, ListPlannedRoom, Link, DrawnGapCells, FortressGrid.HallCells, Dice);

            int RoomCount = Math.Clamp(Grid.ColumnCount * Grid.RowCount / RoomShare, FewestRooms, MostRooms);
            for (int R = Floor.Rooms.Count; R < RoomCount; R++)
            {
                Rectangle Place = FindPlace(Floor, Grid, ChooseSize(Grid.ColumnCount, Dice), ChooseSize(Grid.RowCount, Dice), Dice);
                if (!Place.IsEmpty)
                {
                    DigRoom(Floor, Place, Dice);
                }
            }
        }

        public override void DigHall(DungeonFloor Floor, DungeonLink Hall, Random Dice)
        {
            Hall.Width = FortressGrid.HallCells;
            FortressGrid Grid = GetGrid(Floor);
            List<Point> ListWayCell = new List<Point>();
            Point Start = LeaveRoom(Floor, Grid, Hall.A, Floor.Rooms[Hall.B].Center, ListWayCell);
            Point End = LeaveRoom(Floor, Grid, Hall.B, Floor.Rooms[Hall.A].Center, ListWayCell);
            List<Point> ListSquare = new FortressHallRoute(Floor, Grid, Start, End, Hall.Shortcut).GetSquares();
            DigSquares(Floor, Grid, ListSquare);
            for (int S = 1; S < ListSquare.Count - 1; S++)
            {
                Point Heading = ListSquare[S] - ListSquare[S - 1];
                Point Middle = Grid.GetMiddle(ListSquare[S]);
                bool IsTurn = ListSquare[S + 1] - ListSquare[S] != Heading && Floor.At(Middle.X, Middle.Y).RoomId < 0;
                if (IsTurn && Dice.Next(DeadEndEvery) == 0)
                {
                    RunOn(Floor, Grid, ListSquare[S], Heading, Dice.Next(1, LongestDeadEnd + 1));
                }
            }

            OpenWayIn(Floor, Hall.A, ListWayCell);
            OpenWayIn(Floor, Hall.B, ListWayCell);
        }

        // From square to square to the nearest one, and straight on from there.
        public override void DigWayOut(DungeonFloor Floor, int RoomId, Point End, Point Outward, Random Dice)
        {
            FortressGrid Grid = GetGrid(Floor);
            List<Point> ListWayCell = new List<Point>();
            Point Start = LeaveRoom(Floor, Grid, RoomId, End, ListWayCell);
            Point LastSquare = Grid.GetNearestClearSquare(End);
            DigSquares(Floor, Grid, new FortressHallRoute(Floor, Grid, Start, LastSquare, false).GetSquares());
            DigStraight(Floor, Grid.GetMiddle(LastSquare), End);
            OpenWayIn(Floor, RoomId, ListWayCell);
        }

        // A group arrives in the first room, right under the stairs of the floor above.
        public override Point DigEntry(DungeonFloor Floor, Point Link, Random Dice)
        {
            if (Link.X < 0)
            {
                return Floor.Rooms[0].Center;
            }

            return Link;
        }

        public override void AdornRooms(DungeonFloor Floor, Point Entry, bool[] ArrayPillarChoice, Random Dice)
        {
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                if (Floor.RoomDetails[R].IsDrawn)
                {
                    continue;
                }

                int Look = Dice.Next(10);
                if (!Floor.Rooms[R].Contains(Entry))
                {
                    if (Look < DividedShare)
                    {
                        DivideRoom(Floor, Floor.Rooms[R], Dice);
                    }
                    else if (Look < DividedShare + RaisedShare)
                    {
                        RaiseEnd(Floor, R, Dice);
                    }
                }

                LeavePiers(Floor, Floor.Rooms[R], Dice.Next(2) == 0);
            }
        }

        // The one the rooms were dug on: the first room of a floor begins with a square of it.
        static FortressGrid GetGrid(DungeonFloor Floor)
        {
            return new FortressGrid(Floor, Floor.Rooms[0].Location + new Point(FortressGrid.HallCells / 2, FortressGrid.HallCells / 2));
        }

        // How many squares long a side of a room is, on a floor this many squares long.
        static int ChooseSize(int FloorSquares, Random Dice)
        {
            int Longest = Math.Clamp(FloorSquares / RoomsAcross, SmallestRoom, LargestRoom);
            switch (Dice.Next(5))
            {
                case 0:
                    return SmallestRoom;

                case 1:
                case 2:
                    return Math.Min(UsualRoom, Longest);

                default:
                    return Longest;
            }
        }

        // A place for a room of this many squares, or of the largest smaller one that finds a place, with a corridor's width to every other.
        static Rectangle FindPlace(DungeonFloor Floor, FortressGrid Grid, int Width, int Height, Random Dice)
        {
            int SoughtWidth = Width;
            int SoughtHeight = Height;
            while (SoughtWidth >= SmallestRoom && SoughtHeight >= SmallestRoom)
            {
                for (int A = 0; A < PlaceAttempts && SoughtWidth <= Grid.ColumnCount && SoughtHeight <= Grid.RowCount; A++)
                {
                    int Column = Dice.Next(Grid.ColumnCount - SoughtWidth + 1);
                    int Row = Dice.Next(Grid.RowCount - SoughtHeight + 1);
                    Rectangle Place = Grid.GetCells(new Rectangle(Column, Row, SoughtWidth, SoughtHeight));
                    if (IsPlaceFree(Floor, Place))
                    {
                        return Place;
                    }
                }

                if (SoughtWidth >= SoughtHeight)
                {
                    SoughtWidth--;
                }
                else
                {
                    SoughtHeight--;
                }
            }

            return Rectangle.Empty;
        }

        static bool IsPlaceFree(DungeonFloor Floor, Rectangle Place)
        {
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                int GapCells = FortressGrid.SquareCells;
                if (Floor.RoomDetails[R].IsDrawn)
                {
                    GapCells = DrawnGapCells;
                }

                Rectangle Surroundings = Floor.Rooms[R];
                Surroundings.Inflate(GapCells, GapCells);
                if (Surroundings.Intersects(Place))
                {
                    return false;
                }
            }

            return true;
        }

        static void DigRoom(DungeonFloor Floor, Rectangle Place, Random Dice)
        {
            int RoomId = AddRoom(Floor, Place, Dice);
            for (int Y = Place.Top; Y < Place.Bottom; Y++)
            {
                for (int X = Place.Left; X < Place.Right; X++)
                {
                    DigRoomCell(Floor, X, Y, RoomId);
                }
            }

            Floor.At(Place.Center.X, Place.Center.Y).Reserved = true;
        }

        // The square a hall leaves the room from: the one in its middle, or the nearest one past the way in of a room drawn by hand, dug up to it.
        static Point LeaveRoom(DungeonFloor Floor, FortressGrid Grid, int RoomId, Point Goal, List<Point> ListWayCell)
        {
            if (!Floor.RoomDetails[RoomId].IsDrawn)
            {
                return Grid.GetSquare(Floor.Rooms[RoomId].Center);
            }

            Point HallEnd = GetHallEnd(Floor, RoomId, Goal);
            Point NearestSquare = Grid.GetNearestClearSquare(HallEnd);
            ListWayCell.Add(HallEnd);
            DigStraight(Floor, HallEnd, Grid.GetMiddle(NearestSquare));
            return NearestSquare;
        }

        // A corridor around both cells, off the squares.
        static void DigStraight(DungeonFloor Floor, Point Start, Point End)
        {
            foreach (Point WayCell in new StraightHallRoute(Floor, Start, End).GetCells())
            {
                DigCells(Floor, new Rectangle(WayCell.X - FortressGrid.HallCells / 2, WayCell.Y - FortressGrid.HallCells / 2, FortressGrid.HallCells, FortressGrid.HallCells));
            }
        }

        static void DigSquares(DungeonFloor Floor, FortressGrid Grid, List<Point> ListSquare)
        {
            for (int S = 1; S < ListSquare.Count; S++)
            {
                DigCells(Floor, Grid.GetCellsBetween(ListSquare[S - 1], ListSquare[S]));
            }
        }

        static void DigCells(DungeonFloor Floor, Rectangle Cells)
        {
            for (int Y = Cells.Top; Y < Cells.Bottom; Y++)
            {
                for (int X = Cells.Left; X < Cells.Right; X++)
                {
                    DigHallCell(Floor, X, Y);
                }
            }
        }

        // The corridor goes on past its turn, as far as the rock is whole.
        static void RunOn(DungeonFloor Floor, FortressGrid Grid, Point TurnSquare, Point Heading, int SquareCount)
        {
            Point LastSquare = TurnSquare;
            for (int S = 0; S < SquareCount; S++)
            {
                Point NextSquare = LastSquare + Heading;
                if (!Grid.IsRock(NextSquare, NextSquare))
                {
                    return;
                }

                DigCells(Floor, Grid.GetCellsBetween(LastSquare, NextSquare));
                LastSquare = NextSquare;
            }
        }

        // A wall across the longer way of the room, between two of its squares and beside its middle, open where people come through or in one place.
        static void DivideRoom(DungeonFloor Floor, Rectangle Room, Random Dice)
        {
            Point Along = new Point(1, 0);
            if (Room.Height > Room.Width || (Room.Height == Room.Width && Dice.Next(2) == 0))
            {
                Along = new Point(0, 1);
            }

            Point Across = new Point(Along.Y, Along.X);
            int SquareCount = CountSquares(Room.Width * Along.X + Room.Height * Along.Y);
            if (SquareCount < UsualRoom)
            {
                return;
            }

            int LineIndex = 1;
            if (Dice.Next(2) == 0)
            {
                LineIndex = SquareCount - 1;
            }

            Point FirstCell = Room.Location + new Point(Along.X * (LineIndex * FortressGrid.SquareCells - 1), Along.Y * (LineIndex * FortressGrid.SquareCells - 1));
            int LineLength = Room.Width * Across.X + Room.Height * Across.Y;
            int GapStart = Dice.Next(CountSquares(LineLength)) * FortressGrid.SquareCells;
            for (int C = 0; C < LineLength; C++)
            {
                if (Floor.At(FirstCell.X + Across.X * C, FirstCell.Y + Across.Y * C).Reserved)
                {
                    GapStart = LineLength;
                }
            }

            for (int C = 0; C < LineLength; C++)
            {
                DungeonCell LineCell = Floor.At(FirstCell.X + Across.X * C, FirstCell.Y + Across.Y * C);
                if (C >= GapStart && C < GapStart + FortressGrid.HallCells)
                {
                    LineCell.Reserved = true;
                }
                else if (!LineCell.Reserved)
                {
                    LineCell.Role = DungeonRole.Wall;
                }
            }
        }

        // Raises the ground along a wall that no hall comes through, with a flight of steps up to it.
        static void RaiseEnd(DungeonFloor Floor, int RoomId, Random Dice)
        {
            Rectangle Room = Floor.Rooms[RoomId];
            int FirstSide = Dice.Next(ArraySide.Length);
            for (int S = 0; S < ArraySide.Length; S++)
            {
                Point Side = ArraySide[(FirstSide + S) % ArraySide.Length];
                Rectangle RaisedEnd = GetEnd(Room, Side, RaisedCells);
                int Depth = Room.Width * Math.Abs(Side.X) + Room.Height * Math.Abs(Side.Y);
                if (CountSquares(Depth) < UsualRoom || HoldsReservedCell(Floor, RaisedEnd))
                {
                    continue;
                }

                foreach (DungeonCell RaisedCell in GetFloorCells(Floor, RaisedEnd))
                {
                    RaisedCell.Height = 1;
                }

                // The steps climb in the middle of one of the squares.
                Point Across = new Point(Math.Abs(Side.Y), Math.Abs(Side.X));
                int SquareCount = CountSquares(Room.Width * Across.X + Room.Height * Across.Y);
                int FirstStep = Dice.Next(SquareCount) * FortressGrid.SquareCells;
                Point Shift = new Point(Across.X * FirstStep, Across.Y * FirstStep);
                Point StepCorner = GetFarCorner(GetEnd(Room, Side, RaisedCells + 1), Side) + Shift;
                Point LandingCorner = GetFarCorner(GetEnd(Room, Side, RaisedCells + 2), Side) + Shift;
                for (int C = 0; C < FortressGrid.HallCells; C++)
                {
                    Floor.At(StepCorner.X + Across.X * C, StepCorner.Y + Across.Y * C).Role = DungeonRole.Step;
                    Floor.At(LandingCorner.X + Across.X * C, LandingCorner.Y + Across.Y * C).Reserved = true;
                }

                Floor.RoomDetails[RoomId].Elevation = 1;
                return;
            }
        }

        // The part of the room along the wall on that side, this many cells deep.
        static Rectangle GetEnd(Rectangle Room, Point Side, int Depth)
        {
            if (Side.X < 0)
            {
                return new Rectangle(Room.Left, Room.Top, Depth, Room.Height);
            }

            if (Side.X > 0)
            {
                return new Rectangle(Room.Right - Depth, Room.Top, Depth, Room.Height);
            }

            if (Side.Y < 0)
            {
                return new Rectangle(Room.Left, Room.Top, Room.Width, Depth);
            }

            return new Rectangle(Room.Left, Room.Bottom - Depth, Room.Width, Depth);
        }

        // The first cell of its row that is the furthest from the wall.
        static Point GetFarCorner(Rectangle End, Point Side)
        {
            if (Side.X < 0)
            {
                return new Point(End.Right - 1, End.Top);
            }

            if (Side.Y < 0)
            {
                return new Point(End.Left, End.Bottom - 1);
            }

            return End.Location;
        }

        static bool HoldsReservedCell(DungeonFloor Floor, Rectangle Cells)
        {
            foreach (DungeonCell FloorCell in GetFloorCells(Floor, Cells))
            {
                if (FloorCell.Reserved)
                {
                    return true;
                }
            }

            return false;
        }

        static List<DungeonCell> GetFloorCells(DungeonFloor Floor, Rectangle Cells)
        {
            List<DungeonCell> ListCell = new List<DungeonCell>();
            for (int Y = Cells.Top; Y < Cells.Bottom; Y++)
            {
                for (int X = Cells.Left; X < Cells.Right; X++)
                {
                    ListCell.Add(Floor.At(X, Y));
                }
            }

            return ListCell;
        }

        static int CountSquares(int CellCount)
        {
            return (CellCount + 1) / FortressGrid.SquareCells;
        }

        // Where four squares of the room meet, or only in its four corners.
        static void LeavePiers(DungeonFloor Floor, Rectangle Room, bool IsOnlyInCorners)
        {
            int LastX = CountSquares(Room.Width) - 1;
            int LastY = CountSquares(Room.Height) - 1;
            for (int Y = 1; Y <= LastY; Y++)
            {
                for (int X = 1; X <= LastX; X++)
                {
                    bool IsCorner = (X == 1 || X == LastX) && (Y == 1 || Y == LastY);
                    Point PierCell = Room.Location + new Point(X * FortressGrid.SquareCells - 1, Y * FortressGrid.SquareCells - 1);
                    if ((IsCorner || !IsOnlyInCorners) && PierCell != Room.Center && IsClearAround(Floor, PierCell.X, PierCell.Y))
                    {
                        LeavePillar(Floor.At(PierCell.X, PierCell.Y));
                    }
                }
            }
        }
    }
}
