using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The share of a floor that one architect digs. It is dug as a floor of its own, and then goes to its place on the whole one.
    public sealed class DungeonPart
    {
        public readonly DungeonTheme Theme;
        public readonly List<DungeonPlannedRoom> ListPlannedRoom;
        // On the whole floor.
        public readonly Rectangle Place;
        // Its cells, its rooms and its halls belong to the whole floor once they are moved there.
        public readonly DungeonFloor Floor;
        // Marks its cells that may turn out to be a pillar.
        public readonly bool[] ArrayPillarChoice;
        // The cell people arrive on in the part, or a negative one in those they come to later.
        public Point Entry;
        // The first of its rooms on the whole floor, where they follow each other.
        public int FirstRoomId;

        public DungeonPart(DungeonTheme Theme, List<DungeonPlannedRoom> ListPlannedRoom, Rectangle Place, DungeonFloor Floor)
        {
            this.Theme = Theme;
            this.ListPlannedRoom = ListPlannedRoom;
            this.Place = Place;
            this.Floor = Floor;
            ArrayPillarChoice = new bool[Floor.Cells.Length];
            Entry = new Point(-1, -1);
        }

        public int GetRoomCount()
        {
            return Floor.Rooms.Count;
        }

        public void MoveTo(DungeonFloor WholeFloor, bool[] ArrayWholePillarChoice)
        {
            FirstRoomId = WholeFloor.Rooms.Count;
            for (int C = 0; C < Floor.Cells.Length; C++)
            {
                DungeonCell PartCell = Floor.Cells[C];
                PartCell.X += Place.X;
                PartCell.Y += Place.Y;
                if (PartCell.RoomId >= 0)
                {
                    PartCell.RoomId += FirstRoomId;
                }

                int CellIndex = PartCell.Y * WholeFloor.Width + PartCell.X;
                WholeFloor.Cells[CellIndex] = PartCell;
                ArrayWholePillarChoice[CellIndex] = ArrayPillarChoice[C];
            }

            WholeFloor.SetKeptCell.UnionWith(Floor.SetKeptCell);
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                Rectangle RoomArea = Floor.Rooms[R];
                RoomArea.Offset(Place.Location);
                WholeFloor.Rooms.Add(RoomArea);
                Floor.RoomDetails[R].Theme = Theme;
                Floor.RoomDetails[R].Shift(Place.Location);
                WholeFloor.RoomDetails.Add(Floor.RoomDetails[R]);
            }

            foreach (DungeonLink Hall in Floor.Connections)
            {
                Hall.A += FirstRoomId;
                Hall.B += FirstRoomId;
                WholeFloor.Connections.Add(Hall);
            }
        }
    }
}
