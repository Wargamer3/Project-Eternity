using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Round, eight-sided and slanted halls around a great one, all of an even size with a way in at the middle of each side, joined by wide halls that turn at half angles.
    public sealed class TempleArchitect : DungeonArchitect
    {
        const int SmallestRoom = 6;
        const int ArrivalRoom = 8;
        const int GreatRoom = 12;
        // Between two rooms, a hall with rock on both sides.
        const int GapCells = 3;
        const int CellsPerRoom = 120;
        const int FewestRooms = 3;
        const int MostRooms = 24;
        // The ground left around the steps of a raised one.
        const int DaisMargin = 3;
        const int SmallestDais = 2;
        // Where a slanted hall leaves another one, the tip of the rock between them, in radians, is dug this far.
        const float SharpTurn = 2f;
        const float TipLength = 0.4f * DungeonKit.CellSize;

        public TempleArchitect()
            : base(40, 40, true, new DungeonWallShape(true, SharpTurn, new float[] { TipLength }, false))
        {
        }

        public override void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice)
        {
            Rectangle ArrivalPlace = FindRoomPlace(Floor, ArrivalRoom, ArrivalRoom, GapCells, Dice);
            if (Link.X >= 0)
            {
                ArrivalPlace = GetArrivalPlace(Floor, Link, ArrivalRoom);
            }

            DigRoom(Floor, ArrivalPlace, TempleRoomShape.CreateOctagon(ArrivalPlace), Dice);
            DigPlannedRooms(Floor, ListPlannedRoom, Link, GapCells, TempleHallRoute.HallCells, Dice);

            Rectangle GreatPlace = FindSmallerPlace(Floor, GreatRoom, GreatRoom, Dice);
            if (!GreatPlace.IsEmpty)
            {
                DigRoom(Floor, GreatPlace, TempleRoomShape.CreateRound(GreatPlace), Dice);
            }

            int RoomCount = Math.Clamp(Floor.Width * Floor.Height / CellsPerRoom, FewestRooms, MostRooms);
            for (int R = Floor.Rooms.Count; R < RoomCount; R++)
            {
                Rectangle Place = FindSmallerPlace(Floor, Dice.Next(3, 6) * 2, Dice.Next(3, 6) * 2, Dice);
                if (!Place.IsEmpty)
                {
                    DigRoom(Floor, Place, ChooseShape(Place, Dice), Dice);
                }
            }
        }

        public override void DigHall(DungeonFloor Floor, DungeonLink Hall, Random Dice)
        {
            Hall.Width = TempleHallRoute.HallCells;
            List<Point> ListHallCell = new TempleHallRoute(Floor, Hall.A, Hall.B).GetCells();
            DigHallCells(Floor, ListHallCell);
            OpenWayIn(Floor, Hall.A, ListHallCell);
            OpenWayIn(Floor, Hall.B, ListHallCell);
        }

        public override void DigWayOut(DungeonFloor Floor, int RoomId, Point End, Point Outward, Random Dice)
        {
            List<Point> ListHallCell = new TempleHallRoute(Floor, RoomId, End, Outward).GetCells();
            DigHallCells(Floor, ListHallCell);
            OpenWayIn(Floor, RoomId, ListHallCell);
        }

        static void DigHallCells(DungeonFloor Floor, List<Point> ListHallCell)
        {
            foreach (Point HallCell in ListHallCell)
            {
                DigHallCell(Floor, HallCell.X, HallCell.Y);
            }
        }

        // A group arrives in the first room.
        public override Point DigEntry(DungeonFloor Floor, Point Link, Random Dice)
        {
            return Floor.Rooms[0].Center;
        }

        public override void AdornRooms(DungeonFloor Floor, Point Entry, bool[] ArrayPillarChoice, Random Dice)
        {
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                if (Floor.RoomDetails[R].IsDrawn)
                {
                    continue;
                }

                if (!Floor.Rooms[R].Contains(Entry))
                {
                    RaiseDais(Floor, R);
                }

                LeavePillars(Floor, Floor.Rooms[R]);
            }
        }

        static TempleRoomShape ChooseShape(Rectangle Place, Random Dice)
        {
            switch (Dice.Next(6))
            {
                case 0:
                    return TempleRoomShape.CreateSquare();

                case 1:
                    return TempleRoomShape.CreateDiamond(Place);

                case 2:
                case 3:
                    return TempleRoomShape.CreateOctagon(Place);

                default:
                    return TempleRoomShape.CreateRound(Place);
            }
        }

        // A place for a room of this size, or of the largest smaller one that finds a place.
        static Rectangle FindSmallerPlace(DungeonFloor Floor, int Width, int Height, Random Dice)
        {
            int SoughtWidth = Width;
            int SoughtHeight = Height;
            Rectangle Place = FindRoomPlace(Floor, SoughtWidth, SoughtHeight, GapCells, Dice);
            while (Place.IsEmpty && (SoughtWidth > SmallestRoom || SoughtHeight > SmallestRoom))
            {
                SoughtWidth = Math.Max(SmallestRoom, SoughtWidth - 2);
                SoughtHeight = Math.Max(SmallestRoom, SoughtHeight - 2);
                Place = FindRoomPlace(Floor, SoughtWidth, SoughtHeight, GapCells, Dice);
            }

            return Place;
        }

        static void DigRoom(DungeonFloor Floor, Rectangle Place, TempleRoomShape Shape, Random Dice)
        {
            int RoomId = AddRoom(Floor, Place, Dice);
            for (int Y = Place.Top; Y < Place.Bottom; Y++)
            {
                for (int X = Place.Left; X < Place.Right; X++)
                {
                    if (Shape.Contains(Place, X, Y))
                    {
                        DigRoomCell(Floor, X, Y, RoomId);
                    }
                }
            }

            Floor.At(Place.Center.X, Place.Center.Y).Reserved = true;
        }

        // Raises the middle of a large room, with steps on its four sides and level ground all around them.
        static void RaiseDais(DungeonFloor Floor, int RoomId)
        {
            Rectangle Dais = Floor.Rooms[RoomId];
            Dais.Inflate(-DaisMargin, -DaisMargin);
            while (Dais.Width > SmallestDais && Dais.Height > SmallestDais && !HasGroundAround(Floor, Dais))
            {
                Dais.Inflate(-1, -1);
            }

            // Two cells wide, a dais would be nothing but its stairs.
            if (Dais.Width <= SmallestDais || Dais.Height <= SmallestDais)
            {
                return;
            }

            for (int Y = Dais.Top; Y < Dais.Bottom; Y++)
            {
                for (int X = Dais.Left; X < Dais.Right; X++)
                {
                    Floor.At(X, Y).Height = 1;
                }
            }

            for (int Y = Dais.Top; Y < Dais.Bottom; Y++)
            {
                Floor.At(Dais.Left - 1, Y).Role = DungeonRole.Step;
                Floor.At(Dais.Right, Y).Role = DungeonRole.Step;
            }

            for (int X = Dais.Left; X < Dais.Right; X++)
            {
                Floor.At(X, Dais.Top - 1).Role = DungeonRole.Step;
                Floor.At(X, Dais.Bottom).Role = DungeonRole.Step;
            }

            Floor.RoomDetails[RoomId].Elevation = 1;
        }

        // Whether the steps around the dais, and the ground at their foot, stand on the room's cells.
        static bool HasGroundAround(DungeonFloor Floor, Rectangle Dais)
        {
            Rectangle Surroundings = Dais;
            Surroundings.Inflate(2, 2);
            for (int Y = Surroundings.Top; Y < Surroundings.Bottom; Y++)
            {
                for (int X = Surroundings.Left; X < Surroundings.Right; X++)
                {
                    bool IsPastCorner = (X == Surroundings.Left || X == Surroundings.Right - 1) && (Y == Surroundings.Top || Y == Surroundings.Bottom - 1);
                    if (!IsPastCorner && Floor.At(X, Y).Role != DungeonRole.Floor)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Four pillars, as far from the middle as the shape of the room lets people walk around them.
        static void LeavePillars(DungeonFloor Floor, Rectangle Room)
        {
            int MiddleX = Room.Left + Room.Width / 2;
            int MiddleY = Room.Top + Room.Height / 2;
            for (int DistanceY = Room.Height / 2 - 1; DistanceY >= 2; DistanceY--)
            {
                for (int DistanceX = Room.Width / 2 - 1; DistanceX >= 2; DistanceX--)
                {
                    if (CanLeavePillars(Floor, MiddleX, MiddleY, DistanceX, DistanceY))
                    {
                        LeavePillar(Floor.At(MiddleX - DistanceX, MiddleY - DistanceY));
                        LeavePillar(Floor.At(MiddleX + DistanceX - 1, MiddleY - DistanceY));
                        LeavePillar(Floor.At(MiddleX - DistanceX, MiddleY + DistanceY - 1));
                        LeavePillar(Floor.At(MiddleX + DistanceX - 1, MiddleY + DistanceY - 1));
                        return;
                    }
                }
            }
        }

        static bool CanLeavePillars(DungeonFloor Floor, int MiddleX, int MiddleY, int DistanceX, int DistanceY)
        {
            return IsClearAround(Floor, MiddleX - DistanceX, MiddleY - DistanceY) && IsClearAround(Floor, MiddleX + DistanceX - 1, MiddleY - DistanceY)
                && IsClearAround(Floor, MiddleX - DistanceX, MiddleY + DistanceY - 1) && IsClearAround(Floor, MiddleX + DistanceX - 1, MiddleY + DistanceY - 1);
        }
    }
}
