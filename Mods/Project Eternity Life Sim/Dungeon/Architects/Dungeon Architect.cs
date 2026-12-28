using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Digs the rooms and the halls of a dungeon floor in the rock, cell by cell. Each kind of dungeon has its own.
    public abstract class DungeonArchitect
    {
        // How many cells of rock stay around a floor.
        protected const int EdgeCells = 2;
        // A room drawn by hand for the chief of the dungeon goes to the one of this many places that is the furthest from the stairs.
        const int LairPlaceCount = 12;
        // The ground around the stairs of the floor above stays clear of the rooms drawn by hand this far.
        const int StairsGap = 4;

        // The size of its floors, in cells.
        public readonly int FloorWidth;
        public readonly int FloorHeight;
        // Whether a hall one cell wide enters a room through a doorway.
        public readonly bool HasDoorways;
        public readonly DungeonWallShape WallShape;

        protected DungeonArchitect(int FloorWidth, int FloorHeight, bool HasDoorways, DungeonWallShape WallShape)
        {
            this.FloorWidth = FloorWidth;
            this.FloorHeight = FloorHeight;
            this.HasDoorways = HasDoorways;
            this.WallShape = WallShape;
        }

        // With the rooms drawn by hand that find a place. A group never arrives in one of them. Link is the cell under the stairs of the floor above, or negative on the first floor.
        public abstract void DigRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, Random Dice);

        public abstract void DigHall(DungeonFloor Floor, DungeonLink Hall, Random Dice);

        // Digs a hall from the room to a cell near the edge of the rock, which goes on past it on that side.
        public abstract void DigWayOut(DungeonFloor Floor, int RoomId, Point End, Point Outward, Random Dice);

        // Digs what is missing around the cell the group arrives on, and returns that cell.
        public abstract Point DigEntry(DungeonFloor Floor, Point Link, Random Dice);

        // Raises ground and leaves pillars. ArrayPillarChoice marks the cells that may turn out to be a pillar.
        public abstract void AdornRooms(DungeonFloor Floor, Point Entry, bool[] ArrayPillarChoice, Random Dice);

        // Adds a room without digging it. Its middle cell stays free.
        protected static int AddRoom(DungeonFloor Floor, Rectangle Bounds, Random Dice)
        {
            DungeonRoom Room = new DungeonRoom();
            Room.Bounds = Bounds;
            Room.Purpose = (DungeonPurpose)Dice.Next(1, 6);
            Room.TileStyle = Dice.Next(3);
            Floor.Rooms.Add(Bounds);
            Floor.RoomDetails.Add(Room);
            return Floor.Rooms.Count - 1;
        }

        protected static void DigRoomCell(DungeonFloor Floor, int X, int Y, int RoomId)
        {
            DungeonCell RoomCell = Floor.At(X, Y);
            RoomCell.Role = DungeonRole.Floor;
            RoomCell.RoomId = RoomId;
        }

        // A cell people need to get through, so that nothing is ever set on it.
        protected static void DigHallCell(DungeonFloor Floor, int X, int Y)
        {
            if (X < 1 || Y < 1 || X >= Floor.Width - 1 || Y >= Floor.Height - 1)
            {
                return;
            }

            DungeonCell HallCell = Floor.At(X, Y);
            if (Floor.SetKeptCell.Contains(HallCell))
            {
                return;
            }

            HallCell.Role = DungeonRole.Floor;
            HallCell.Reserved = true;
        }

        // Digs the rooms drawn by hand that find a place, with ways in this many cells wide where the drawing says nothing.
        protected static void DigPlannedRooms(DungeonFloor Floor, List<DungeonPlannedRoom> ListPlannedRoom, Point Link, int GapCells, int WayCells, Random Dice)
        {
            foreach (DungeonPlannedRoom PlannedRoom in ListPlannedRoom)
            {
                Rectangle Place = FindPlannedPlace(Floor, PlannedRoom, Floor.Rooms, Link, GapCells, Dice);
                if (!Place.IsEmpty)
                {
                    DigPlannedRoom(Floor, PlannedRoom, Place, WayCells);
                }
            }
        }

        // A place for the drawing, the rock around the room included, away from the others and from the stairs of the floor above. Empty when there is none.
        protected static Rectangle FindPlannedPlace(DungeonFloor Floor, DungeonPlannedRoom PlannedRoom, List<Rectangle> ListTakenPlace, Point Link, int GapCells, Random Dice)
        {
            const int AttemptCount = 200;
            // A hall goes around the rock of the room.
            int FirstCell = EdgeCells + 1;
            int LastX = Floor.Width - FirstCell - PlannedRoom.Drawing.Width;
            int LastY = Floor.Height - FirstCell - PlannedRoom.Drawing.Length;
            Rectangle BestPlace = Rectangle.Empty;
            if (LastX < FirstCell || LastY < FirstCell)
            {
                return BestPlace;
            }

            int PlaceCount = 1;
            if (PlannedRoom.Purpose == DungeonPurpose.Lair && Link.X >= 0)
            {
                PlaceCount = LairPlaceCount;
            }

            int LongestWalk = -1;
            for (int A = 0; A < AttemptCount && PlaceCount > 0; A++)
            {
                Rectangle Place = new Rectangle(Dice.Next(FirstCell, LastX + 1), Dice.Next(FirstCell, LastY + 1), PlannedRoom.Drawing.Width, PlannedRoom.Drawing.Length);
                Rectangle Surroundings = Place;
                Surroundings.Inflate(GapCells, GapCells);
                Rectangle StairsSurroundings = Place;
                StairsSurroundings.Inflate(StairsGap, StairsGap);
                bool IsFree = !StairsSurroundings.Contains(Link);
                foreach (Rectangle TakenPlace in ListTakenPlace)
                {
                    IsFree = IsFree && !Surroundings.Intersects(TakenPlace);
                }

                int Walk = DungeonGenerator.GetWalkLength(Link, Place.Center);
                if (IsFree)
                {
                    PlaceCount--;
                }

                if (IsFree && Walk > LongestWalk)
                {
                    LongestWalk = Walk;
                    BestPlace = Place;
                }
            }

            return BestPlace;
        }

        // The place includes the rock around the room.
        protected static void DigPlannedRoom(DungeonFloor Floor, DungeonPlannedRoom PlannedRoom, Rectangle Place, int WayCells)
        {
            DungeonRoom Room = new DungeonRoom();
            Room.Kind = PlannedRoom.Kind;
            Room.Purpose = PlannedRoom.Purpose;
            Room.IsDrawn = true;
            Room.Bounds = Place;
            Room.Bounds.Inflate(-1, -1);
            for (int Y = 0; Y < Place.Height; Y++)
            {
                for (int X = 0; X < Place.Width; X++)
                {
                    DungeonCell FloorCell = Floor.At(Place.X + X, Place.Y + Y);
                    if (PlannedRoom.Drawing.IsKept(new Point(X, Y)))
                    {
                        Floor.SetKeptCell.Add(FloorCell);
                    }

                    DigDrawnCell(FloorCell, PlannedRoom.Drawing.GetGround(new Point(X, Y)), Room, Floor.Rooms.Count);
                }
            }

            foreach (DungeonWayIn WayIn in PlannedRoom.Drawing.GetWaysIn(WayCells))
            {
                Room.ListWayIn.Add(WayIn.GetMoved(Place.Location));
            }

            foreach (DungeonDrawnMark RoomMark in PlannedRoom.Drawing.ListMark)
            {
                Room.ListMark.Add(new DungeonDrawnMark(RoomMark.Kind, RoomMark.Cell + Place.Location));
            }

            Floor.Rooms.Add(Room.Bounds);
            Floor.RoomDetails.Add(Room);
        }

        static void DigDrawnCell(DungeonCell FloorCell, DungeonDrawnFloor.Grounds Ground, DungeonRoom Room, int RoomId)
        {
            if (Ground == DungeonDrawnFloor.Grounds.Rock)
            {
                return;
            }

            FloorCell.RoomId = RoomId;
            FloorCell.Role = DungeonRole.Floor;
            if (Ground == DungeonDrawnFloor.Grounds.Step)
            {
                FloorCell.Role = DungeonRole.Step;
            }
            else if (Ground == DungeonDrawnFloor.Grounds.Raised)
            {
                FloorCell.Height = 1;
                Room.Elevation = 1;
            }
        }

        // Where a hall to that point leaves the room: from its middle, or before the nearest way in of one drawn by hand.
        protected static Point GetHallEnd(DungeonFloor Floor, int RoomId, Point Goal)
        {
            Point HallEnd = Floor.Rooms[RoomId].Center;
            int ShortestWalk = int.MaxValue;
            foreach (DungeonWayIn WayIn in Floor.RoomDetails[RoomId].ListWayIn)
            {
                int Walk = DungeonGenerator.GetWalkLength(WayIn.GetHallEnd(), Goal);
                if (Walk < ShortestWalk)
                {
                    ShortestWalk = Walk;
                    HallEnd = WayIn.GetHallEnd();
                }
            }

            return HallEnd;
        }

        // Digs the first way in of a room drawn by hand that the hall comes to. The other rooms have none.
        protected static void OpenWayIn(DungeonFloor Floor, int RoomId, List<Point> ListHallCell)
        {
            foreach (DungeonWayIn WayIn in Floor.RoomDetails[RoomId].ListWayIn)
            {
                if (!ListHallCell.Contains(WayIn.GetHallEnd()))
                {
                    continue;
                }

                foreach (Point WayCell in WayIn.ListCell)
                {
                    Floor.SetKeptCell.Remove(Floor.At(WayCell.X, WayCell.Y));
                    DigHallCell(Floor, WayCell.X, WayCell.Y);
                    DigHallCell(Floor, WayCell.X + WayIn.Outward.X, WayCell.Y + WayIn.Outward.Y);
                }

                return;
            }
        }

        // Whether people can walk all around the cell.
        protected static bool IsClearAround(DungeonFloor Floor, int X, int Y)
        {
            for (int OffsetY = -1; OffsetY <= 1; OffsetY++)
            {
                for (int OffsetX = -1; OffsetX <= 1; OffsetX++)
                {
                    DungeonCell NearCell = Floor.At(X + OffsetX, Y + OffsetY);
                    if (NearCell == null || NearCell.Role != DungeonRole.Floor || NearCell.Height != 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // Leaves the rock of a room's cell standing.
        protected static void LeavePillar(DungeonCell PillarCell)
        {
            PillarCell.Role = DungeonRole.Wall;
        }

        // Finds a free place for a room of this size, or an empty rectangle.
        protected static Rectangle FindRoomPlace(DungeonFloor Floor, int Width, int Height, int GapCells, Random Dice)
        {
            const int AttemptCount = 80;
            int LastX = Floor.Width - EdgeCells - Width;
            int LastY = Floor.Height - EdgeCells - Height;
            if (LastX < EdgeCells || LastY < EdgeCells)
            {
                return Rectangle.Empty;
            }

            for (int A = 0; A < AttemptCount; A++)
            {
                Rectangle Place = new Rectangle(Dice.Next(EdgeCells, LastX + 1), Dice.Next(EdgeCells, LastY + 1), Width, Height);
                Rectangle Surroundings = Place;
                Surroundings.Inflate(GapCells, GapCells);
                bool IsFree = true;
                foreach (Rectangle OtherRoom in Floor.Rooms)
                {
                    IsFree = IsFree && !Surroundings.Intersects(OtherRoom);
                }

                if (IsFree)
                {
                    return Place;
                }
            }

            return Rectangle.Empty;
        }

        // The room a group arrives in from the floor above, its middle cell under the stairs. It is as large as the size where the edge of the floor leaves room for it.
        protected static Rectangle GetArrivalPlace(DungeonFloor Floor, Point Link, int Size)
        {
            int HalfWidth = Math.Min(Size / 2, Math.Min(Link.X - 1, Floor.Width - 1 - Link.X));
            int HalfHeight = Math.Min(Size / 2, Math.Min(Link.Y - 1, Floor.Height - 1 - Link.Y));
            return new Rectangle(Link.X - HalfWidth, Link.Y - HalfHeight, HalfWidth * 2, HalfHeight * 2);
        }
    }
}
