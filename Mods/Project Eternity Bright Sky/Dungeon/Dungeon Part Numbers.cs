namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Map part numbers the random floor builder selects. A number is the position of a DEF_PATS block in the floor's cfg.
    /// Groups of four face north, east, south and west in that order.
    /// </summary>
    public static class DungeonPartNumbers
    {
        public const int RoadStraight = 0;
        public const int RoadCorner = 1;
        public const int RoadCross = 2;
        public const int RoadTee = 3;
        public const int RoadDeadEnd = 4;
        public const int RoomWallNorth = 5;
        public const int RoomWallEast = 6;
        public const int RoomWallSouth = 7;
        public const int RoomWallWest = 8;
        public const int RoomDoorNorth = 9;
        public const int RoomDoorEast = 10;
        public const int RoomDoorSouth = 11;
        public const int RoomDoorWest = 12;
        public const int RoomCornerNorthWest = 13;
        public const int RoomCornerNorthEast = 14;
        public const int RoomCornerSouthEast = 15;
        public const int RoomCornerSouthWest = 16;
        public const int RoomFloor = 17;
        public const int DivideEndNorth = 18;
        public const int DivideEndEast = 19;
        public const int DivideEndSouth = 20;
        public const int DivideEndWest = 21;
        public const int DivideDoorNorth = 22;
        public const int DivideDoorEast = 23;
        public const int DivideWallNorth = 26;
        public const int DivideWallEast = 27;
        public const int DivideWallWest = 29;
        public const int StairDown = 30;
        public const int StairUp = 31;
        public const int HealSpringNorth = 32;
        public const int RoomGateNorth = 36;
        public const int RoomGateEast = 37;
        public const int RoomGateSouth = 38;
        public const int RoomGateWest = 39;
        public const int BackFloorEntranceNorth = 40;

        /// <summary>
        /// The tram's tunnel (MAP_PARTS_URA_ROAD), which SetUnderLoad lays down the last column of a random floor and of its back floor.
        /// </summary>
        public const int TramTunnel = 44;
        public const int Pillar1 = 45;
        public const int Pillar2 = 46;

        /// <summary>
        /// The character parts (BuildCharaSpecialParts): room doors only Xiao, Goro or Ruby open (north, east, south, west), and corridors only
        /// Xiao, Ungaga or Osmond pass.
        /// </summary>
        public const int XiaoDoorNorth = 55;
        public const int XiaoPassage = 59;
        public const int GoroDoorNorth = 60;
        public const int RubyDoorNorth = 64;
        public const int UngagaPassage = 68;
        public const int OsmondPassage = 69;
    }
}
