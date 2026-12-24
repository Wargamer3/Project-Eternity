using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Digs the rooms and the halls of a dungeon floor in the rock, cell by cell. Each kind of dungeon has its own.
    public abstract class DungeonArchitect
    {
        // How many cells of rock stay around a floor.
        protected const int EdgeCells = 2;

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

        // Link is the cell under the stairs of the floor above, or negative on the first floor.
        public abstract void DigRooms(DungeonFloor Floor, Point Link, Random Dice);

        public abstract void DigHall(DungeonFloor Floor, DungeonLink Hall, Random Dice);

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
            HallCell.Role = DungeonRole.Floor;
            HallCell.Reserved = true;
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
