using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Builds a random floor the way Dark Cloud's CDungeonMap::buildRandomMap does: rooms joined by corridors on a 20 x 20 grid,
    /// then each cell's neighbours select the map part it draws.
    /// About half the floors then lock a room door with a gate (GetRoomLinkInfo, see SetRoomGate) whose key lies in a room on the arrival
    /// side, and some take a part only one character passes (BuildCharaSpecialParts, see SetCharacterParts).
    /// A floor's back floor (UraDungeonMap) is built after it from the same generator, from where the floor's build left it: rooms, corridors
    /// and its own way back, without dividing walls, stairs, room gate or character parts. Both have the tram's tunnel down their last column.
    /// </summary>
    public class DungeonFloorLayout
    {
        private enum Directions { North = 1, East = 2, West = 4, South = 8 }

        public const int GridSize = 20;
        public const float CellSize = 160f;
        public const int MaximumRoomCount = 6;

        /// <summary>
        /// GetRoomLinkInfo: the chance out of 100 that a floor gets a room gate, the doors it looks at (the first 32 of the top left 16 x 16
        /// cells, row by row), the side of its scan the gate's own cell takes and the side no label reached.
        /// </summary>
        public const int RoomGateChance = 0x33;
        public const int MaximumDummyCount = 8;
        private const int MaximumDummyTries = 10000;
        private const float DummySpacing = 40f;
        public const int NoRoomGate = -1;
        private const int MaximumRoomGateDoorCount = 32;
        private const int RoomScanSize = 16;
        private const int RoomGateLabel = 9;
        private const int UnscannedLabel = -1;

        /// <summary>
        /// BuildCharaSpecialParts: the characters as the party numbers them, the roll over which a floor takes Xiao's passage, and how many
        /// cells CreatPartsList lists at most (one less than its 0x40).
        /// </summary>
        public const int CharacterToan = 0;
        public const int CharacterXiao = 1;
        public const int CharacterGoro = 2;
        public const int CharacterRuby = 3;
        public const int CharacterUngaga = 4;
        public const int CharacterOsmond = 5;
        public const int XiaoPassageRoll = 0x32;
        private const int MaximumCharacterPartCellCount = 0x40 - 1;
        private const int AnyPart = -1;

        /// <summary>
        /// SetUnderLoad: the column the tram's tunnel runs down, at x 3040.
        /// </summary>
        public const int TramTunnelColumn = GridSize - 1;

        private const int FirstRoomRetryCount = 0x40;
        private const int OtherRoomRetryCount = 0x200;

        // Each row holds an adjacency mask, the map part it selects and that part's direction.
        private static readonly int[][] ArrayDoorChain;
        private static readonly int[][] ArrayRoadChain;
        private static readonly int[][] ArrayRoomChain;
        private static readonly int[][] ArrayDividingWallChain;
        private static readonly int[][] ArrayDividingDoorChain;

        public readonly int Seed;
        public readonly bool IsBackFloor;
        public readonly DungeonCell[] ArrayCell;
        public readonly List<DungeonRoom> ListRoom;
        public int StairDownColumn;
        public int StairDownRow;
        public int StairUpColumn;
        public int StairUpRow;

        /// <summary>
        /// The room gate's cell (NoRoomGate on a floor without one), and the room whose box holds its key. RoomGateDoorPart and
        /// RoomGateDoorDirection keep the door the gate replaced (see RemoveRoomGate).
        /// </summary>
        public int RoomGateColumn;
        public int RoomGateRow;
        public int RoomKeyRoomIndex;

        /// <summary>
        /// GetRoomLinkInfo's SearchiDoPutArea draws, taken right after the key room: the rectangle (RandBelow), then the place across it in X
        /// and in Z (ScaledRand). They are kept as drawn, since the rectangles are known only once the floor's parts are.
        /// </summary>
        public int RoomKeyRectDraw;
        public int RoomKeyXDraw;
        public int RoomKeyZDraw;

        /// <summary>
        /// The cells (column + row * GridSize) that took a character's part.
        /// </summary>
        public readonly List<int> ListCharacterPartCell;
        private int RoomGateDoorPart;
        private int RoomGateDoorDirection;

        private readonly DungeonRandom FloorRandom;

        /// <summary>
        /// The scenery models buildDummyModel laid (the Moon Sea's): their places and kinds (the DUMMY_MODEL line, 0 to 2).
        /// </summary>
        public readonly bool HasDummyModels;
        public readonly List<Vector3> ListDummyPosition;
        public readonly List<int> ListDummyKind;
        private readonly DungeonCell OutsideCell;

        static DungeonFloorLayout()
        {
            ArrayDoorChain = new int[][]
            {
                new int[] { 14, DungeonPartNumbers.RoomDoorNorth, 0 },
                new int[] { 13, DungeonPartNumbers.RoomDoorEast, 0 },
                new int[] { 7, DungeonPartNumbers.RoomDoorSouth, 0 },
                new int[] { 11, DungeonPartNumbers.RoomDoorWest, 0 },
            };

            ArrayRoadChain = new int[][]
            {
                new int[] { 6, DungeonPartNumbers.RoadStraight, 0 },
                new int[] { 9, DungeonPartNumbers.RoadStraight, 1 },
                new int[] { 5, DungeonPartNumbers.RoadCorner, 0 },
                new int[] { 3, DungeonPartNumbers.RoadCorner, 1 },
                new int[] { 10, DungeonPartNumbers.RoadCorner, 2 },
                new int[] { 12, DungeonPartNumbers.RoadCorner, 3 },
                new int[] { 0, DungeonPartNumbers.RoadCross, 0 },
                new int[] { 1, DungeonPartNumbers.RoadTee, 0 },
                new int[] { 2, DungeonPartNumbers.RoadTee, 1 },
                new int[] { 8, DungeonPartNumbers.RoadTee, 2 },
                new int[] { 4, DungeonPartNumbers.RoadTee, 3 },
                new int[] { 7, DungeonPartNumbers.RoadDeadEnd, 0 },
                new int[] { 11, DungeonPartNumbers.RoadDeadEnd, 1 },
                new int[] { 14, DungeonPartNumbers.RoadDeadEnd, 2 },
                new int[] { 13, DungeonPartNumbers.RoadDeadEnd, 3 },
            };

            ArrayRoomChain = new int[][]
            {
                new int[] { 1, DungeonPartNumbers.RoomWallNorth, 0 },
                new int[] { 2, DungeonPartNumbers.RoomWallEast, 0 },
                new int[] { 8, DungeonPartNumbers.RoomWallSouth, 0 },
                new int[] { 4, DungeonPartNumbers.RoomWallWest, 0 },
                new int[] { 5, DungeonPartNumbers.RoomCornerNorthWest, 0 },
                new int[] { 3, DungeonPartNumbers.RoomCornerNorthEast, 0 },
                new int[] { 10, DungeonPartNumbers.RoomCornerSouthEast, 0 },
                new int[] { 12, DungeonPartNumbers.RoomCornerSouthWest, 0 },
            };

            ArrayDividingWallChain = new int[][]
            {
                new int[] { 0xE8, DungeonPartNumbers.DivideEndNorth, 0 },
                new int[] { 0xD4, DungeonPartNumbers.DivideEndEast, 0 },
                new int[] { 0x71, DungeonPartNumbers.DivideEndSouth, 0 },
                new int[] { 0xB2, DungeonPartNumbers.DivideEndWest, 0 },
                new int[] { 0xF9, DungeonPartNumbers.DivideWallNorth, 0 },
                new int[] { 0xF6, DungeonPartNumbers.DivideWallEast, 0 },
            };

            ArrayDividingDoorChain = new int[][]
            {
                new int[] { 9, DungeonPartNumbers.DivideDoorNorth, 0 },
                new int[] { 6, DungeonPartNumbers.DivideDoorEast, 0 },
            };
        }

        public DungeonFloorLayout(int Seed)
            : this(Seed, false)
        {
        }

        /// <summary>
        /// HasDummyModels: the Moon Sea lays its scenery models (buildDummyModel) between its parts' filter and the room gate's roll.
        /// </summary>
        public DungeonFloorLayout(int Seed, bool HasDummyModels)
        {
            this.Seed = Seed;
            this.HasDummyModels = HasDummyModels;
            ListDummyPosition = new List<Vector3>();
            ListDummyKind = new List<int>();
            IsBackFloor = false;
            FloorRandom = new DungeonRandom(Seed);
            ArrayCell = new DungeonCell[GridSize * GridSize];
            ListRoom = new List<DungeonRoom>();
            ListCharacterPartCell = new List<int>();
            OutsideCell = new DungeonCell();
            RoomGateColumn = NoRoomGate;
            RoomGateRow = NoRoomGate;
            RoomKeyRoomIndex = NoRoomGate;
            RoomKeyRectDraw = 0;
            RoomKeyXDraw = 0;
            RoomKeyZDraw = 0;
            RoomGateDoorPart = DungeonCell.NoPart;
            RoomGateDoorDirection = 0;

            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                ArrayCell[C] = new DungeonCell();
            }

            Build();
        }

        /// <summary>
        /// The back floor of FrontLayout (BtCleatRandomMap: UraDungeonMap.buildRandomMap(6, 0)), drawn from FrontLayout's generator where it
        /// stands, so build it once the front floor took its character parts.
        /// </summary>
        public DungeonFloorLayout(DungeonFloorLayout FrontLayout)
        {
            Seed = FrontLayout.Seed;
            HasDummyModels = FrontLayout.HasDummyModels;
            ListDummyPosition = new List<Vector3>();
            ListDummyKind = new List<int>();
            IsBackFloor = true;
            FloorRandom = FrontLayout.FloorRandom;
            ArrayCell = new DungeonCell[GridSize * GridSize];
            ListRoom = new List<DungeonRoom>();
            ListCharacterPartCell = new List<int>();
            OutsideCell = new DungeonCell();
            RoomGateColumn = NoRoomGate;
            RoomGateRow = NoRoomGate;
            RoomKeyRoomIndex = NoRoomGate;
            RoomKeyRectDraw = 0;
            RoomKeyXDraw = 0;
            RoomKeyZDraw = 0;
            RoomGateDoorPart = DungeonCell.NoPart;
            RoomGateDoorDirection = 0;

            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                ArrayCell[C] = new DungeonCell();
            }

            BuildBackFloor();
        }

        /// <summary>
        /// The game picks a floor's seed from its running generator, from 0 to 21474.
        /// </summary>
        public static int GetRandomSeed(System.Random SeedRandom)
        {
            return SeedRandom.Next(21475);
        }

        public static bool IsInside(int Column, int Row)
        {
            return Column >= 0 && Column < GridSize && Row >= 0 && Row < GridSize;
        }

        /// <summary>
        /// The cell, or an empty cell outside the grid that nothing writes to.
        /// </summary>
        public DungeonCell GetCell(int Column, int Row)
        {
            if (IsInside(Column, Row))
            {
                return ArrayCell[Column + Row * GridSize];
            }

            return OutsideCell;
        }

        private void Build()
        {
            int Retry = 0;

            while (ListRoom.Count < 2 && Retry < FirstRoomRetryCount)
            {
                Retry = PlaceRoom(FirstRoomRetryCount);
            }

            if (ListRoom.Count < 2)
            {
                return;
            }

            JoinRoom(0, 1);

            while (ListRoom.Count <= MaximumRoomCount - 1 && Retry < OtherRoomRetryCount)
            {
                Retry = PlaceRoom(OtherRoomRetryCount);
                if (Retry < OtherRoomRetryCount)
                {
                    JoinRoom(ListRoom.Count - 1, GetNearestRoomIndex(ListRoom.Count - 1));
                }
            }

            SetRoomObjects();
            SetDividingWalls();
            SetBackFloorEntrance();
            SetStairs();
            FilterMapParts();
            if (HasDummyModels)
            {
                BuildDummyModels();
            }

            if (FloorRandom.GetRange(100) < RoomGateChance)
            {
                SetRoomGate();
            }

            SetTramTunnel();
        }

        /// <summary>
        /// buildRandomMap with first_build 0: the rooms and corridors, the pillars and the way back, the parts, then the gate's roll, drawn and
        /// not looked at.
        /// </summary>
        private void BuildBackFloor()
        {
            int Retry = 0;

            while (ListRoom.Count < 2 && Retry < FirstRoomRetryCount)
            {
                Retry = PlaceRoom(FirstRoomRetryCount);
            }

            if (ListRoom.Count < 2)
            {
                return;
            }

            JoinRoom(0, 1);

            while (ListRoom.Count <= MaximumRoomCount - 1 && Retry < OtherRoomRetryCount)
            {
                Retry = PlaceRoom(OtherRoomRetryCount);
                if (Retry < OtherRoomRetryCount)
                {
                    JoinRoom(ListRoom.Count - 1, GetNearestRoomIndex(ListRoom.Count - 1));
                }
            }

            SetRoomObjects();
            SetBackFloorEntrance();
            FilterMapParts();
            if (HasDummyModels)
            {
                BuildDummyModels();
            }

            FloorRandom.GetRange(100);
            SetTramTunnel();
        }

        /// <summary>
        /// SetUnderLoad: every cell of the last column draws the tram's tunnel, which nothing else reaches (rooms end before column 16).
        /// </summary>
        private void SetTramTunnel()
        {
            for (int Row = 0; Row < GridSize; ++Row)
            {
                DungeonCell TunnelCell = GetCell(TramTunnelColumn, Row);
                TunnelCell.PartNumber = DungeonPartNumbers.TramTunnel;
                TunnelCell.Direction = 0;
            }
        }

        /// <summary>
        /// The cell of the way to the other floor, or -1 when the build found no place for it.
        /// </summary>
        public int GetBackFloorEntranceIndex()
        {
            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                if (ArrayCell[C].HasContent(DungeonCell.CellContents.BackFloorEntrance))
                {
                    return C;
                }
            }

            return -1;
        }

        public bool HasRoomGate
        {
            get
            {
                return RoomGateColumn != NoRoomGate;
            }
        }

        /// <summary>
        /// The door the gate replaced comes back, for a floor whose key room has nowhere to put the key.
        /// </summary>
        public void RemoveRoomGate()
        {
            if (!HasRoomGate)
            {
                return;
            }

            DungeonCell GateCell = GetCell(RoomGateColumn, RoomGateRow);
            GateCell.PartNumber = RoomGateDoorPart;
            GateCell.Direction = RoomGateDoorDirection;
            RoomGateColumn = NoRoomGate;
            RoomGateRow = NoRoomGate;
            RoomKeyRoomIndex = NoRoomGate;
        }

        /// <summary>
        /// BuildCharaSpecialParts, drawn from the floor's generator right after the room gate as the game does. A floor whose limited zone
        /// is one character's takes only that character's part (Toan's, like Xiao's, is Xiao's passage, which needs two members). Otherwise
        /// a roll over XiaoPassageRoll (0 before FirstXiaoPassageFloor) gives Xiao's passage to a party of two or more, then a second roll
        /// goes through the dungeon's tests (ListRule) until one finds a cell. Floors count from 1.
        /// </summary>
        public void SetCharacterParts(int FloorNumber, int PartySize, DungeonLimitZone.LimitZones Zone, int FirstXiaoPassageFloor,
            List<DungeonCharacterPartRule> ListRule)
        {
            if (Zone >= DungeonLimitZone.LimitZones.Toan && Zone <= DungeonLimitZone.LimitZones.Osmond)
            {
                if (Zone == DungeonLimitZone.LimitZones.Xiao)
                {
                    // Both sides of the game's coin toss put Toan's part.
                    FloorRandom.GetRange(100);
                    SetCharacterPart(CharacterToan, PartySize);
                    return;
                }

                SetCharacterPart((int)Zone, PartySize);
                return;
            }

            int Roll = FloorRandom.GetRange(100);
            if (FloorNumber < FirstXiaoPassageFloor)
            {
                Roll = 0;
            }

            if (PartySize >= 2 && Roll > XiaoPassageRoll)
            {
                PutCharacterPart(DungeonPartNumbers.RoadStraight, AnyPart, DungeonPartNumbers.XiaoPassage);
            }

            Roll = FloorRandom.GetRange(100);
            foreach (DungeonCharacterPartRule ActiveRule in ListRule)
            {
                if (ActiveRule.IsMet(PartySize, Roll, FloorNumber) && SetCharacterPart(ActiveRule.Character, PartySize))
                {
                    return;
                }
            }
        }

        /// <summary>
        /// SetCharaDoor: a room door becomes Xiao's, Goro's or Ruby's door; a straight corridor away from the room gate becomes Ungaga's or
        /// Osmond's passage, or, for Toan, with two members or more, Xiao's. False when no cell would do.
        /// </summary>
        private bool SetCharacterPart(int Character, int PartySize)
        {
            switch (Character)
            {
                case CharacterToan:
                    if (PartySize < 2)
                    {
                        return false;
                    }

                    return PutCharacterPart(DungeonPartNumbers.RoadStraight, AnyPart, DungeonPartNumbers.XiaoPassage);

                case CharacterXiao:
                    return PutCharacterPart(DungeonPartNumbers.RoomDoorNorth, DungeonPartNumbers.RoomDoorWest, DungeonPartNumbers.XiaoDoorNorth);

                case CharacterGoro:
                    return PutCharacterPart(DungeonPartNumbers.RoomDoorNorth, DungeonPartNumbers.RoomDoorWest, DungeonPartNumbers.GoroDoorNorth);

                case CharacterRuby:
                    return PutCharacterPart(DungeonPartNumbers.RoomDoorNorth, DungeonPartNumbers.RoomDoorWest, DungeonPartNumbers.RubyDoorNorth);

                case CharacterUngaga:
                    return PutCharacterPart(DungeonPartNumbers.RoadStraight, AnyPart, DungeonPartNumbers.UngagaPassage);

                case CharacterOsmond:
                    return PutCharacterPart(DungeonPartNumbers.RoadStraight, AnyPart, DungeonPartNumbers.OsmondPassage);
            }

            return false;
        }

        /// <summary>
        /// One of the cells CreatPartsList finds, drawn at random, takes the part: a door keeps its side (FirstPart north becomes NewPart).
        /// </summary>
        private bool PutCharacterPart(int FirstPart, int LastPart, int NewPart)
        {
            List<int> ListCell = GetCharacterPartCells(FirstPart, LastPart);
            if (ListCell.Count == 0)
            {
                return false;
            }

            int ChosenCell = ListCell[FloorRandom.GetRange(ListCell.Count)];
            DungeonCell ActiveCell = ArrayCell[ChosenCell];
            if (LastPart == AnyPart)
            {
                ActiveCell.PartNumber = NewPart;
            }
            else
            {
                ActiveCell.PartNumber += NewPart - FirstPart;
            }

            ListCharacterPartCell.Add(ChosenCell);
            return true;
        }

        /// <summary>
        /// CreatPartsList over cells 1 to 14 of both rows and columns: with LastPart, the cells holding a part from FirstPart to LastPart;
        /// without (AnyPart), the cells holding FirstPart and touching no room gate.
        /// </summary>
        private List<int> GetCharacterPartCells(int FirstPart, int LastPart)
        {
            List<int> ListCell = new List<int>();
            for (int Row = 1; Row < RoomScanSize - 1; ++Row)
            {
                for (int Column = 1; Column < RoomScanSize - 1; ++Column)
                {
                    int PartNumber = GetCell(Column, Row).PartNumber;
                    bool IsListed;
                    if (LastPart != AnyPart)
                    {
                        IsListed = PartNumber >= FirstPart && PartNumber <= LastPart;
                    }
                    else
                    {
                        IsListed = PartNumber == FirstPart && !IsNextToRoomLink(Column, Row);
                    }

                    if (IsListed)
                    {
                        ListCell.Add(Column + Row * GridSize);
                        if (ListCell.Count >= MaximumCharacterPartCellCount)
                        {
                            return ListCell;
                        }
                    }
                }
            }

            return ListCell;
        }

        private bool IsNextToRoomLink(int Column, int Row)
        {
            return IsRoomLink(Column, Row - 1) || IsRoomLink(Column, Row + 1) || IsRoomLink(Column - 1, Row) || IsRoomLink(Column + 1, Row);
        }

        private bool IsRoomLink(int Column, int Row)
        {
            DungeonCell ActiveCell = GetCell(Column, Row);
            return ActiveCell.PartNumber != DungeonCell.NoPart && ActiveCell.HasContent(DungeonCell.CellContents.RoomLink);
        }

        /// <summary>
        /// GetRoomLinkInfo: one of the room doors at random becomes a gate facing its corridor (the last of north, south, east and west that
        /// holds one). The cells on both sides of it take labels 0 (north or east) and 1 (south or west), which spread, sweep after sweep over
        /// the inner cells, to the neighbours that share a room or corridor with them: a corridor reaches corridors, doors and the arrival
        /// stair, a room cell rooms and doors, a door rooms and corridors, and any other cell what the cell swept before it reached (the game's
        /// stale mask). The key goes in a room, drawn at random, whose second cell of its second row has the label of the cell below the
        /// arrival stair; with none the floor keeps its door.
        /// </summary>
        private void SetRoomGate()
        {
            int[] ArrayLabel = new int[RoomScanSize * RoomScanSize];
            for (int L = 0; L < ArrayLabel.Length; ++L)
            {
                ArrayLabel[L] = UnscannedLabel;
            }

            int StairColumn = 0;
            int StairRow = 0;
            List<int> ListDoorCell = new List<int>();
            for (int Y = 0; Y < RoomScanSize; ++Y)
            {
                for (int X = 0; X < RoomScanSize; ++X)
                {
                    if (GetCell(X, Y).PartNumber == DungeonPartNumbers.StairDown)
                    {
                        StairColumn = X;
                        StairRow = Y;
                        break;
                    }
                }
            }

            for (int Y = 0; Y < RoomScanSize && ListDoorCell.Count < MaximumRoomGateDoorCount; ++Y)
            {
                for (int X = 0; X < RoomScanSize && ListDoorCell.Count < MaximumRoomGateDoorCount; ++X)
                {
                    if (GetCell(X, Y).HasContent(DungeonCell.CellContents.Door))
                    {
                        ListDoorCell.Add(X + Y * RoomScanSize);
                    }
                }
            }

            if (ListDoorCell.Count == 0)
            {
                return;
            }

            int DoorCell = ListDoorCell[FloorRandom.GetRange(ListDoorCell.Count)];
            int DoorX = DoorCell % RoomScanSize;
            int DoorY = DoorCell / RoomScanSize;
            SetLabel(ArrayLabel, DoorX, DoorY, RoomGateLabel);
            GetCell(DoorX, DoorY).Content |= DungeonCell.CellContents.RoomLink;

            int GatePart = DungeonCell.NoPart;
            if (GetCell(DoorX, DoorY - 1).HasContent(DungeonCell.CellContents.Corridor))
            {
                GatePart = DungeonPartNumbers.RoomGateNorth;
            }

            if (GetCell(DoorX, DoorY + 1).HasContent(DungeonCell.CellContents.Corridor))
            {
                GatePart = DungeonPartNumbers.RoomGateSouth;
            }

            if (GetCell(DoorX + 1, DoorY).HasContent(DungeonCell.CellContents.Corridor))
            {
                GatePart = DungeonPartNumbers.RoomGateEast;
            }

            if (GetCell(DoorX - 1, DoorY).HasContent(DungeonCell.CellContents.Corridor))
            {
                GatePart = DungeonPartNumbers.RoomGateWest;
            }

            if (GatePart == DungeonPartNumbers.RoomGateNorth || GatePart == DungeonPartNumbers.RoomGateSouth)
            {
                SetLabel(ArrayLabel, DoorX, DoorY - 1, 0);
                SetLabel(ArrayLabel, DoorX, DoorY + 1, 1);
            }
            else if (GatePart == DungeonPartNumbers.RoomGateEast || GatePart == DungeonPartNumbers.RoomGateWest)
            {
                SetLabel(ArrayLabel, DoorX + 1, DoorY, 0);
                SetLabel(ArrayLabel, DoorX - 1, DoorY, 1);
            }
            else
            {
                return;
            }

            SpreadLabels(ArrayLabel);

            int TargetLabel = GetLabel(ArrayLabel, StairColumn, StairRow + 1);
            List<int> ListKeyRoom = new List<int>();
            for (int R = 0; R < ListRoom.Count; ++R)
            {
                if (GetLabel(ArrayLabel, ListRoom[R].X + 1, ListRoom[R].Y + 1) == TargetLabel)
                {
                    ListKeyRoom.Add(R);
                }
            }

            if (ListKeyRoom.Count == 0)
            {
                return;
            }

            int KeyRoomChoice = FloorRandom.GetRange(ListKeyRoom.Count);
            if (KeyRoomChoice < 0 || KeyRoomChoice >= ListKeyRoom.Count)
            {
                KeyRoomChoice = 0;
            }

            RoomKeyRectDraw = FloorRandom.Next();
            RoomKeyXDraw = FloorRandom.Next();
            RoomKeyZDraw = FloorRandom.Next();

            DungeonCell GateCell = GetCell(DoorX, DoorY);
            RoomGateDoorPart = GateCell.PartNumber;
            RoomGateDoorDirection = GateCell.Direction;
            GateCell.PartNumber = GatePart;
            GateCell.Direction = 0;
            RoomGateColumn = DoorX;
            RoomGateRow = DoorY;
            RoomKeyRoomIndex = ListKeyRoom[KeyRoomChoice];
        }

        private void SpreadLabels(int[] ArrayLabel)
        {
            DungeonCell.CellContents SpreadContents = DungeonCell.CellContents.None;
            bool IsSpreading = true;

            while (IsSpreading)
            {
                IsSpreading = false;
                for (int Y = 1; Y < RoomScanSize - 1; ++Y)
                {
                    for (int X = 1; X < RoomScanSize - 1; ++X)
                    {
                        int Label = GetLabel(ArrayLabel, X, Y);
                        if (Label == UnscannedLabel || Label == RoomGateLabel)
                        {
                            continue;
                        }

                        DungeonCell ActiveCell = GetCell(X, Y);
                        DungeonCell.CellContents Kind = ActiveCell.Content & (DungeonCell.CellContents.Room | DungeonCell.CellContents.Corridor | DungeonCell.CellContents.Door);
                        if (Kind == DungeonCell.CellContents.Corridor)
                        {
                            SpreadContents = DungeonCell.CellContents.Corridor | DungeonCell.CellContents.Door | DungeonCell.CellContents.StairDown;
                        }
                        else if (Kind == DungeonCell.CellContents.Room)
                        {
                            SpreadContents = DungeonCell.CellContents.Room | DungeonCell.CellContents.Door;
                        }
                        else if (Kind == (DungeonCell.CellContents.Room | DungeonCell.CellContents.Door))
                        {
                            SpreadContents = DungeonCell.CellContents.Room | DungeonCell.CellContents.Corridor;
                        }

                        IsSpreading |= SpreadLabel(ArrayLabel, ActiveCell, Label, X, Y - 1, SpreadContents);
                        IsSpreading |= SpreadLabel(ArrayLabel, ActiveCell, Label, X, Y + 1, SpreadContents);
                        IsSpreading |= SpreadLabel(ArrayLabel, ActiveCell, Label, X - 1, Y, SpreadContents);
                        IsSpreading |= SpreadLabel(ArrayLabel, ActiveCell, Label, X + 1, Y, SpreadContents);
                    }
                }
            }
        }

        private bool SpreadLabel(int[] ArrayLabel, DungeonCell FromCell, int Label, int Column, int Row, DungeonCell.CellContents SpreadContents)
        {
            DungeonCell ToCell = GetCell(Column, Row);
            if (ToCell.PartNumber == DungeonCell.NoPart || GetLabel(ArrayLabel, Column, Row) != UnscannedLabel || (ToCell.Content & SpreadContents) == 0)
            {
                return false;
            }

            for (int R = 0; R < DungeonCell.RoomCount; ++R)
            {
                if (FromCell.ArrayRoomLink[R] && ToCell.ArrayRoomLink[R])
                {
                    SetLabel(ArrayLabel, Column, Row, Label);
                    return true;
                }
            }

            return false;
        }

        private static int GetLabel(int[] ArrayLabel, int Column, int Row)
        {
            if (Column < 0 || Column >= RoomScanSize || Row < 0 || Row >= RoomScanSize)
            {
                return UnscannedLabel;
            }

            return ArrayLabel[Column + Row * RoomScanSize];
        }

        private static void SetLabel(int[] ArrayLabel, int Column, int Row, int Label)
        {
            if (Column >= 0 && Column < RoomScanSize && Row >= 0 && Row < RoomScanSize)
            {
                ArrayLabel[Column + Row * RoomScanSize] = Label;
            }
        }

        /// <summary>
        /// Draws rooms until one fits, and returns how many draws failed in a row (the retry count when none fit).
        /// </summary>
        private int PlaceRoom(int RetryCount)
        {
            int Retry = 0;

            while (Retry < RetryCount)
            {
                int Width = FloorRandom.GetRange(2) + 3;
                int Height = FloorRandom.GetRange(2) + 3;
                int X = FloorRandom.GetRange(16 - Width);
                int Y = FloorRandom.GetRange(16 - Height);

                if (BuildRoom(X, Y, Width, Height, ListRoom.Count))
                {
                    ListRoom.Add(new DungeonRoom(X, Y, Width, Height));
                    return 0;
                }

                ++Retry;
            }

            return Retry;
        }

        private bool BuildRoom(int X, int Y, int Width, int Height, int RoomIndex)
        {
            // The room needs a border of one cell so that two rooms never share a wall.
            for (int J = -1; J < Height + 2; ++J)
            {
                for (int I = -1; I < Width + 2; ++I)
                {
                    if (GetCell(X + I, Y + J).PartNumber != DungeonCell.NoPart)
                    {
                        return false;
                    }
                }
            }

            for (int J = 0; J < Height; ++J)
            {
                for (int I = 0; I < Width; ++I)
                {
                    DungeonCell RoomCell = GetCell(X + I, Y + J);
                    RoomCell.PartNumber = DungeonPartNumbers.RoomFloor;
                    RoomCell.ArrayRoomLink[RoomIndex] = true;
                    RoomCell.Content |= DungeonCell.CellContents.Room;
                }
            }

            return true;
        }

        private int GetNearestRoomIndex(int RoomIndex)
        {
            DungeonRoom NewRoom = ListRoom[RoomIndex];
            int NearestIndex = -1;
            int NearestDistance = 10000;

            for (int R = 0; R < RoomIndex; ++R)
            {
                int DistanceX = NewRoom.CenterX - ListRoom[R].CenterX;
                int DistanceY = NewRoom.CenterY - ListRoom[R].CenterY;
                int Distance = (int)Math.Sqrt(DistanceX * DistanceX + DistanceY * DistanceY);

                if (Distance < NearestDistance)
                {
                    NearestIndex = R;
                    NearestDistance = Distance;
                }
            }

            return NearestIndex;
        }

        /// <summary>
        /// Lays a corridor from one room toward another, following CDungeonMap's joinRoom.
        /// </summary>
        private void JoinRoom(int FromRoomIndex, int ToRoomIndex)
        {
            DungeonRoom FromRoom = ListRoom[FromRoomIndex];
            DungeonRoom ToRoom = ListRoom[ToRoomIndex];
            int DistanceX = FromRoom.X - ToRoom.X;
            int DistanceY = FromRoom.Y - ToRoom.Y;
            Directions Direction;

            // The corridor leaves the room by whichever side faces the other room.
            if (DistanceX * DistanceX > DistanceY * DistanceY)
            {
                if (DistanceX < 0)
                {
                    Direction = Directions.East;
                }
                else
                {
                    Direction = Directions.West;
                }
            }
            else
            {
                if (DistanceY < 0)
                {
                    Direction = Directions.South;
                }
                else
                {
                    Direction = Directions.North;
                }
            }

            int CurrentX;
            int CurrentY;
            int Steps;
            DungeonCell DoorCell;

            switch (Direction)
            {
                case Directions.North:
                    CurrentX = FromRoom.X + (FromRoom.Width >> 1);
                    CurrentY = FromRoom.Y - 1;
                    DoorCell = GetCell(CurrentX, CurrentY + 1);
                    Steps = FromRoom.Y - (ToRoom.Y + ToRoom.Height);
                    break;

                case Directions.South:
                    CurrentX = FromRoom.X + (FromRoom.Width >> 1);
                    DoorCell = GetCell(CurrentX, FromRoom.Y + FromRoom.Height - 1);
                    CurrentY = FromRoom.Y + FromRoom.Height;
                    Steps = ToRoom.Y - CurrentY;
                    break;

                case Directions.East:
                    CurrentX = FromRoom.X + FromRoom.Width;
                    CurrentY = FromRoom.Y + (FromRoom.Height >> 1);
                    DoorCell = GetCell(CurrentX - 1, CurrentY);
                    Steps = ToRoom.X - (FromRoom.X + FromRoom.Width);
                    break;

                default:
                    CurrentX = FromRoom.X - 1;
                    CurrentY = FromRoom.Y + (FromRoom.Height >> 1);
                    DoorCell = GetCell(CurrentX + 1, CurrentY);
                    Steps = FromRoom.X - (ToRoom.X + ToRoom.Width);
                    break;
            }

            DoorCell.Content |= DungeonCell.CellContents.Door;
            DoorCell.ArrayRoomLink[FromRoomIndex] = true;

            int TargetX = ToRoom.CenterX;
            int TargetY = ToRoom.CenterY;
            Steps = (Steps >> 1) + 1;

            // Two rooms that share a wall still need a cell between them.
            bool IsVertical = Direction == Directions.North || Direction == Directions.South;
            if (IsVertical && (FromRoom.Y == ToRoom.Y + ToRoom.Height || ToRoom.Y == FromRoom.Y + FromRoom.Height) && Steps < 2)
            {
                Steps = 2;
            }

            bool IsDone = false;

            while (!IsDone)
            {
                if (!IsInside(CurrentX, CurrentY))
                {
                    return;
                }

                if (Steps != 0)
                {
                    DungeonCell CorridorCell = GetCell(CurrentX, CurrentY);
                    if (CorridorCell.PartNumber == DungeonCell.NoPart)
                    {
                        MarkCorridor(CorridorCell, FromRoomIndex);
                        --Steps;

                        if (Steps != 0)
                        {
                            MoveInDirection(Direction, ref CurrentX, ref CurrentY);
                        }
                    }
                    else
                    {
                        MarkCorridorEnd(CorridorCell, FromRoomIndex);
                        IsDone = true;
                    }
                }
                else
                {
                    // The corridor has come far enough out; turn and run at the other room, without stopping where it meets something.
                    int TurnStepX = 0;
                    int TurnStepY = 0;
                    int TurnDistance;

                    if (IsVertical)
                    {
                        TurnDistance = TargetX - CurrentX;
                        TurnStepX = Math.Sign(TurnDistance);
                    }
                    else
                    {
                        TurnDistance = TargetY - CurrentY;
                        TurnStepY = Math.Sign(TurnDistance);
                    }

                    TurnDistance = Math.Abs(TurnDistance);

                    for (int D = 0; D < TurnDistance; ++D)
                    {
                        CurrentX += TurnStepX;
                        CurrentY += TurnStepY;

                        if (!IsInside(CurrentX, CurrentY))
                        {
                            return;
                        }

                        DungeonCell CorridorCell = GetCell(CurrentX, CurrentY);
                        if (CorridorCell.PartNumber == DungeonCell.NoPart)
                        {
                            MarkCorridor(CorridorCell, FromRoomIndex);
                        }
                        else
                        {
                            MarkCorridorEnd(CorridorCell, FromRoomIndex);
                            IsDone = true;
                        }
                    }

                    MoveInDirection(Direction, ref CurrentX, ref CurrentY);
                    Steps = 999;
                }
            }
        }

        private static void MarkCorridor(DungeonCell CorridorCell, int FromRoomIndex)
        {
            CorridorCell.PartNumber = FromRoomIndex;
            CorridorCell.ArrayRoomLink[FromRoomIndex] = true;
            CorridorCell.Content |= DungeonCell.CellContents.Corridor;
        }

        private static void MarkCorridorEnd(DungeonCell EndCell, int FromRoomIndex)
        {
            if (EndCell.HasContent(DungeonCell.CellContents.Room))
            {
                EndCell.Content |= DungeonCell.CellContents.Door;
            }

            EndCell.ArrayRoomLink[FromRoomIndex] = true;
        }

        private static void MoveInDirection(Directions Direction, ref int CurrentX, ref int CurrentY)
        {
            switch (Direction)
            {
                case Directions.North:
                    --CurrentY;
                    break;

                case Directions.South:
                    ++CurrentY;
                    break;

                case Directions.East:
                    ++CurrentX;
                    break;

                case Directions.West:
                    --CurrentX;
                    break;
            }
        }

        private bool IsPlainRoom(int Column, int Row, DungeonCell.CellContents ExcludedContents)
        {
            return (GetCell(Column, Row).Content & (DungeonCell.CellContents.Room | ExcludedContents)) == DungeonCell.CellContents.Room;
        }

        /// <summary>
        /// Two rooms at most get a healing spring against their top wall, and every room may get a pillar.
        /// </summary>
        private void SetRoomObjects()
        {
            int HealSpringCount = 0;
            DungeonCell.CellContents ObjectContents = DungeonCell.CellContents.Door | DungeonCell.CellContents.HealSpring | DungeonCell.CellContents.Pillar;

            foreach (DungeonRoom ActiveRoom in ListRoom)
            {
                if (HealSpringCount < 2)
                {
                    DungeonCell SpringCell = null;

                    for (int X = 1; X < ActiveRoom.Width - 1; ++X)
                    {
                        if (IsPlainRoom(ActiveRoom.X + X, ActiveRoom.Y, DungeonCell.CellContents.Door))
                        {
                            SpringCell = GetCell(ActiveRoom.X + X, ActiveRoom.Y);
                        }
                    }

                    if (FloorRandom.Roll(30f) && SpringCell != null)
                    {
                        SpringCell.Content |= DungeonCell.CellContents.HealSpring;
                        ++HealSpringCount;
                    }
                }

                DungeonCell PillarCell = null;

                for (int Y = 1; Y < ActiveRoom.Height - 1; ++Y)
                {
                    for (int X = 1; X < ActiveRoom.Width - 1; ++X)
                    {
                        if (IsPlainRoom(ActiveRoom.X + X, ActiveRoom.Y + Y, ObjectContents))
                        {
                            PillarCell = GetCell(ActiveRoom.X + X, ActiveRoom.Y + Y);
                        }
                    }
                }

                if (FloorRandom.Roll(30f) && PillarCell != null)
                {
                    PillarCell.Content |= DungeonCell.CellContents.Pillar;
                }
            }
        }

        /// <summary>
        /// A room may be divided by a wall with one gap, along a row or column that is free from end to end.
        /// </summary>
        private void SetDividingWalls()
        {
            DungeonCell.CellContents ObjectContents = DungeonCell.CellContents.Door | DungeonCell.CellContents.HealSpring | DungeonCell.CellContents.Pillar;

            foreach (DungeonRoom ActiveRoom in ListRoom)
            {
                List<int> ListLineStart = new List<int>();
                List<bool> ListLineIsRow = new List<bool>();

                for (int Y = 1; Y < ActiveRoom.Height - 1; ++Y)
                {
                    bool IsFree = true;
                    for (int X = 0; X < ActiveRoom.Width; ++X)
                    {
                        if (!IsPlainRoom(ActiveRoom.X + X, ActiveRoom.Y + Y, ObjectContents))
                        {
                            IsFree = false;
                        }
                    }

                    if (IsFree)
                    {
                        ListLineStart.Add(ActiveRoom.Y + Y);
                        ListLineIsRow.Add(true);
                    }
                }

                for (int X = 1; X < ActiveRoom.Width - 1; ++X)
                {
                    bool IsFree = true;
                    for (int Y = 0; Y < ActiveRoom.Height; ++Y)
                    {
                        if (!IsPlainRoom(ActiveRoom.X + X, ActiveRoom.Y + Y, ObjectContents))
                        {
                            IsFree = false;
                        }
                    }

                    if (IsFree)
                    {
                        ListLineStart.Add(ActiveRoom.X + X);
                        ListLineIsRow.Add(false);
                    }
                }

                if (ListLineStart.Count == 0 || !FloorRandom.Roll(40f))
                {
                    continue;
                }

                int LineIndex = FloorRandom.GetRange(ListLineStart.Count);

                if (ListLineIsRow[LineIndex])
                {
                    int Row = ListLineStart[LineIndex];
                    for (int X = 0; X < ActiveRoom.Width; ++X)
                    {
                        GetCell(ActiveRoom.X + X, Row).Content |= DungeonCell.CellContents.DividingWall;
                    }

                    GetCell(ActiveRoom.X + FloorRandom.GetRange(ActiveRoom.Width - 2) + 1, Row).Content |= DungeonCell.CellContents.DividingDoor;
                }
                else
                {
                    int Column = ListLineStart[LineIndex];
                    for (int Y = 0; Y < ActiveRoom.Height; ++Y)
                    {
                        GetCell(Column, ActiveRoom.Y + Y).Content |= DungeonCell.CellContents.DividingWall;
                    }

                    GetCell(Column, ActiveRoom.Y + FloorRandom.GetRange(ActiveRoom.Height - 2) + 1).Content |= DungeonCell.CellContents.DividingDoor;
                }
            }
        }

        /// <summary>
        /// The way to the back floor goes in a room cell with an empty cell above it and plain room cells on both sides.
        /// </summary>
        private void SetBackFloorEntrance()
        {
            List<int> ListSafeCell = new List<int>();
            DungeonCell.CellContents BlockingContents = DungeonCell.CellContents.Door | DungeonCell.CellContents.DividingWall;

            for (int Y = 0; Y < GridSize && ListSafeCell.Count < 60; ++Y)
            {
                for (int X = 0; X < GridSize && ListSafeCell.Count < 60; ++X)
                {
                    if (IsPlainRoom(X, Y, BlockingContents))
                    {
                        ListSafeCell.Add(X + Y * GridSize);
                    }
                }
            }

            if (ListSafeCell.Count == 0)
            {
                return;
            }

            for (int T = 0; T < 5000; ++T)
            {
                int CellIndex = ListSafeCell[FloorRandom.GetRange(ListSafeCell.Count)];
                int X = CellIndex % GridSize;
                int Y = CellIndex / GridSize;

                if (GetCell(X, Y - 1).Content == DungeonCell.CellContents.None
                    && IsPlainRoom(X + 1, Y, DungeonCell.CellContents.Door) && IsPlainRoom(X - 1, Y, DungeonCell.CellContents.Door))
                {
                    DungeonCell EntranceCell = GetCell(X, Y);
                    EntranceCell.Content = DungeonCell.CellContents.Room | DungeonCell.CellContents.BackFloorEntrance;
                    EntranceCell.PartNumber = DungeonPartNumbers.RoomGateNorth;
                    EntranceCell.Direction = 0;
                    return;
                }
            }
        }

        /// <summary>
        /// The arrival stair stands north of a corridor cell, the exit stair south of one, each on an empty cell.
        /// </summary>
        private void SetStairs()
        {
            int CorridorIndex = GetStairCorridor(-1);
            StairDownColumn = CorridorIndex % GridSize;
            StairDownRow = CorridorIndex / GridSize - 1;
            SetStair(StairDownColumn, StairDownRow, CorridorIndex, DungeonCell.CellContents.StairDown, 0);

            CorridorIndex = GetStairCorridor(1);
            StairUpColumn = CorridorIndex % GridSize;
            StairUpRow = CorridorIndex / GridSize + 1;
            SetStair(StairUpColumn, StairUpRow, CorridorIndex, DungeonCell.CellContents.StairUp, 2);
        }

        private int GetStairCorridor(int RowOffset)
        {
            List<int> ListSafeCell = new List<int>();

            for (int Y = 0; Y < GridSize; ++Y)
            {
                for (int X = 0; X < GridSize; ++X)
                {
                    if (GetCell(X, Y).HasContent(DungeonCell.CellContents.Corridor) && IsInside(X, Y + RowOffset) && GetCell(X, Y + RowOffset).Content == DungeonCell.CellContents.None)
                    {
                        ListSafeCell.Add(X + Y * GridSize);
                    }
                }
            }

            int PickedIndex = FloorRandom.GetRange(ListSafeCell.Count);
            if (ListSafeCell.Count == 0)
            {
                return 1 + GridSize;
            }

            return ListSafeCell[PickedIndex];
        }

        private void SetStair(int Column, int Row, int CorridorIndex, DungeonCell.CellContents StairContent, int Direction)
        {
            DungeonCell CorridorCell = ArrayCell[CorridorIndex];
            DungeonCell StairCell = GetCell(Column, Row);
            StairCell.Content = StairContent;
            StairCell.PartNumber = CorridorCell.PartNumber;
            if (CorridorCell.PartNumber >= 0)
            {
                StairCell.ArrayRoomLink[CorridorCell.PartNumber] = true;
            }
            StairCell.Direction = Direction;
        }

        /// <summary>
        /// Selects each cell's map part from its contents and neighbours, following CDungeonMap's mapPartsFilter.
        /// </summary>
        private void FilterMapParts()
        {
            for (int Row = 0; Row < GridSize; ++Row)
            {
                for (int Column = 0; Column < GridSize; ++Column)
                {
                    DungeonCell ActiveCell = GetCell(Column, Row);

                    if (ActiveCell.HasContent(DungeonCell.CellContents.Corridor))
                    {
                        int Mask = GetCorridorMask(ActiveCell, Column, Row);
                        SetPartFromChain(ActiveCell, ArrayRoadChain, Mask, true);
                    }

                    if (ActiveCell.HasContent(DungeonCell.CellContents.Room))
                    {
                        int Mask = 15;
                        Mask = ClearMaskIfRoom(Mask, 1, Column, Row - 1);
                        Mask = ClearMaskIfRoom(Mask, 8, Column, Row + 1);
                        Mask = ClearMaskIfRoom(Mask, 2, Column + 1, Row);
                        Mask = ClearMaskIfRoom(Mask, 4, Column - 1, Row);
                        SetPartFromChain(ActiveCell, ArrayRoomChain, Mask, true);
                    }

                    if ((ActiveCell.Content & (DungeonCell.CellContents.Door | DungeonCell.CellContents.RoomLink)) == DungeonCell.CellContents.Door)
                    {
                        int Mask = GetNeighbourMask(Column, Row, DungeonCell.CellContents.Room);
                        SetPartFromChain(ActiveCell, ArrayDoorChain, Mask, false);
                    }

                    if (ActiveCell.HasContent(DungeonCell.CellContents.HealSpring))
                    {
                        ActiveCell.PartNumber = DungeonPartNumbers.HealSpringNorth;
                        ActiveCell.Direction = 0;
                    }

                    if (ActiveCell.HasContent(DungeonCell.CellContents.Pillar))
                    {
                        if (FloorRandom.Roll(50f))
                        {
                            ActiveCell.PartNumber = DungeonPartNumbers.Pillar1;
                        }
                        else
                        {
                            ActiveCell.PartNumber = DungeonPartNumbers.Pillar2;
                        }

                        ActiveCell.Direction = 0;
                    }

                    if (ActiveCell.HasContent(DungeonCell.CellContents.DividingWall))
                    {
                        // Room neighbours go above the wall bits: north 0x10, east 0x20, west 0x40 and south 0x80.
                        int Mask = GetNeighbourMask(Column, Row, DungeonCell.CellContents.DividingWall);
                        Mask |= GetNeighbourMask(Column, Row, DungeonCell.CellContents.Room) << 4;
                        SetPartFromChain(ActiveCell, ArrayDividingWallChain, Mask, false);
                    }

                    if (ActiveCell.HasContent(DungeonCell.CellContents.DividingDoor))
                    {
                        int Mask = GetNeighbourMask(Column, Row, DungeonCell.CellContents.DividingWall);
                        SetPartFromChain(ActiveCell, ArrayDividingDoorChain, Mask, false);
                    }

                    if (ActiveCell.HasContent(DungeonCell.CellContents.StairDown))
                    {
                        ActiveCell.PartNumber = DungeonPartNumbers.StairDown;
                    }

                    if (ActiveCell.HasContent(DungeonCell.CellContents.StairUp))
                    {
                        ActiveCell.PartNumber = DungeonPartNumbers.StairUp;
                    }

                    if (ActiveCell.HasContent(DungeonCell.CellContents.BackFloorEntrance))
                    {
                        ActiveCell.PartNumber = DungeonPartNumbers.BackFloorEntranceNorth;
                    }
                }
            }
        }

        /// <summary>
        /// Bits north 1, east 2, west 4 and south 8 for each neighbour holding the contents.
        /// </summary>
        private int GetNeighbourMask(int Column, int Row, DungeonCell.CellContents Contents)
        {
            int Mask = 0;

            if (GetCell(Column, Row - 1).HasContent(Contents))
            {
                Mask |= 1;
            }

            if (GetCell(Column, Row + 1).HasContent(Contents))
            {
                Mask |= 8;
            }

            if (GetCell(Column + 1, Row).HasContent(Contents))
            {
                Mask |= 2;
            }

            if (GetCell(Column - 1, Row).HasContent(Contents))
            {
                Mask |= 4;
            }

            return Mask;
        }

        private int ClearMaskIfRoom(int Mask, int Bit, int Column, int Row)
        {
            if (GetCell(Column, Row).HasContent(DungeonCell.CellContents.Room))
            {
                return Mask & ~Bit;
            }

            return Mask;
        }

        /// <summary>
        /// A corridor joins every neighbour that shares one of its rooms. A plain room cell never joins, and a stair only joins when it faces the corridor.
        /// </summary>
        private int GetCorridorMask(DungeonCell CorridorCell, int Column, int Row)
        {
            int Mask = 15;
            DungeonCell NorthCell = GetCell(Column, Row - 1);
            DungeonCell SouthCell = GetCell(Column, Row + 1);
            DungeonCell EastCell = GetCell(Column + 1, Row);
            DungeonCell WestCell = GetCell(Column - 1, Row);
            bool AllowNorth = IsCorridorNeighbourAllowed(NorthCell, 0);
            bool AllowSouth = IsCorridorNeighbourAllowed(SouthCell, 2);
            bool AllowEast = IsCorridorNeighbourAllowed(EastCell, 1);
            bool AllowWest = IsCorridorNeighbourAllowed(WestCell, 3);

            for (int R = 0; R < DungeonCell.RoomCount; ++R)
            {
                if (!CorridorCell.ArrayRoomLink[R])
                {
                    continue;
                }

                if (NorthCell.ArrayRoomLink[R] && AllowNorth)
                {
                    Mask &= ~1;
                }

                if (SouthCell.ArrayRoomLink[R] && AllowSouth)
                {
                    Mask &= ~8;
                }

                if (EastCell.ArrayRoomLink[R] && AllowEast)
                {
                    Mask &= ~2;
                }

                if (WestCell.ArrayRoomLink[R] && AllowWest)
                {
                    Mask &= ~4;
                }
            }

            return Mask;
        }

        private static bool IsCorridorNeighbourAllowed(DungeonCell NeighbourCell, int FacingDirection)
        {
            if ((NeighbourCell.Content & (DungeonCell.CellContents.Room | DungeonCell.CellContents.Door)) == DungeonCell.CellContents.Room)
            {
                return false;
            }

            if ((NeighbourCell.Content & (DungeonCell.CellContents.StairDown | DungeonCell.CellContents.StairUp)) != 0 && NeighbourCell.Direction != FacingDirection)
            {
                return false;
            }

            return true;
        }

        private static void SetPartFromChain(DungeonCell ActiveCell, int[][] ArrayChain, int Mask, bool SetDirection)
        {
            foreach (int[] ActiveChain in ArrayChain)
            {
                if (ActiveChain[0] == Mask)
                {
                    ActiveCell.PartNumber = ActiveChain[1];
                    if (SetDirection)
                    {
                        ActiveCell.Direction = ActiveChain[2];
                    }
                }
            }
        }

        /// <summary>
        /// buildDummyModel: up to eight scenery models in empty cells. Each try draws a cell (x and z from -1 to 19) and a kind (0: 2 cells at
        /// their middle, 1: 2 cells at their corner, 2: 3 cells), kept when every cell it covers is empty (read flat on the grid, as the game
        /// does, a cell off it counting as filled), no kept one lies within 40 x kind and the way to the back floor within 160 x (kind + 2);
        /// 10000 tries at most. Positions are the cells' centres', as the floor places its parts.
        /// </summary>
        private void BuildDummyModels()
        {
            int Tries = 0;
            while (ListDummyPosition.Count < MaximumDummyCount)
            {
                int X = FloorRandom.GetRange(21) - 1;
                int Z = FloorRandom.GetRange(21) - 1;
                int Kind = FloorRandom.GetRange(3);
                int Span = 2;
                if (Kind == 2)
                {
                    Span = 3;
                }

                bool IsFree = true;
                for (int J = 0; J < Span && IsFree; ++J)
                {
                    for (int I = 0; I < Span; ++I)
                    {
                        int Index = X + I + (J + Z) * GridSize;
                        if (Index < 0 || Index >= ArrayCell.Length || ArrayCell[Index].PartNumber != DungeonCell.NoPart)
                        {
                            IsFree = false;
                            break;
                        }
                    }
                }

                if (IsFree)
                {
                    float Shift = CellSize * Kind / 2f;
                    Vector3 Position = GetCellCenter(X, Z) + new Vector3(Shift, 0f, Shift);
                    foreach (Vector3 KeptPosition in ListDummyPosition)
                    {
                        if (Vector3.Distance(KeptPosition, Position) < DummySpacing * Kind)
                        {
                            IsFree = false;
                            break;
                        }
                    }

                    for (int C = 0; C < ArrayCell.Length && IsFree; ++C)
                    {
                        if (ArrayCell[C].PartNumber == DungeonPartNumbers.BackFloorEntranceNorth
                            && Vector3.Distance(GetCellCenter(C % GridSize, C / GridSize), Position) < CellSize * (Kind + 2))
                        {
                            IsFree = false;
                        }
                    }

                    if (IsFree)
                    {
                        ListDummyPosition.Add(Position);
                        ListDummyKind.Add(Kind);
                    }
                }

                if (Tries > MaximumDummyTries)
                {
                    break;
                }

                ++Tries;
            }
        }

        /// <summary>
        /// World position of a cell's center. North is -Z.
        /// </summary>
        public static Vector3 GetCellCenter(int Column, int Row)
        {
            return new Vector3(Column * CellSize, 0f, Row * CellSize);
        }
    }
}
