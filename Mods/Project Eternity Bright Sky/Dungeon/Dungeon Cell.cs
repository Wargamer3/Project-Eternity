using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One cell of a random floor's 20 x 20 grid while the floor is built, then the map part it draws.
    /// </summary>
    public class DungeonCell
    {
        [Flags]
        public enum CellContents
        {
            None = 0x000,
            Room = 0x001,
            Corridor = 0x002,
            Door = 0x004,
            HealSpring = 0x008,
            DividingWall = 0x010,
            DividingDoor = 0x020,
            Pillar = 0x040,
            StairDown = 0x080,
            StairUp = 0x100,
            BackFloorEntrance = 0x200,
            RoomLink = 0x400,
        }

        public const int NoPart = -1;
        public const int RoomCount = 16;

        /// <summary>
        /// Map part number (the order of the DEF_PATS blocks in the floor's cfg), or while a corridor is laid, the room it leaves from.
        /// </summary>
        public int PartNumber;

        /// <summary>
        /// Quarter turns of the map part.
        /// </summary>
        public int Direction;

        /// <summary>
        /// True for each room whose area or corridor the cell belongs to.
        /// </summary>
        public bool[] ArrayRoomLink;

        public CellContents Content;

        public DungeonCell()
        {
            PartNumber = NoPart;
            Direction = 0;
            ArrayRoomLink = new bool[RoomCount];
            Content = CellContents.None;
        }

        public void CopyFrom(DungeonCell Source)
        {
            PartNumber = Source.PartNumber;
            Content = Source.Content;

            for (int R = 0; R < RoomCount; ++R)
            {
                ArrayRoomLink[R] = Source.ArrayRoomLink[R];
            }
        }

        public bool HasContent(CellContents Flags)
        {
            return (Content & Flags) == Flags;
        }
    }
}
