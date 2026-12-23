using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Builds a Dark Cloud 2 floor the way CAutoMapGen::Build and RandomMapMainProc do: room layouts of the floor's room script placed on a grid,
    /// joined by corridors, then every cell given the first part of the parts table that fits its kind and open sides, then the way in, a locked
    /// room, a healing room and the ways on. The floor's library .map defines a PARTS template for each part name, placed at
    /// (column x cell width, 0, row x cell depth). Read from OpenChronicle's description of the PAL engine (dungeons.md); the random draws are not
    /// the game's, so a seed does not give the game's floor.
    /// </summary>
    public class GridFloorGenerator
    {
        public const int FlagDummyTree = 0x01;
        public const int FlagPresetFloor = 0x02;
        public const int FlagDummyMountain = 0x04;
        public const int FlagFixedStart = 0x08;
        public const int FlagNoWayIn = 0x10;
        public const int FlagNoHealing = 0x20;
        public const int FlagFixedFloor = 0x40;

        public const int StandardGridSize = 14;
        public const int FixedStartGridWidth = 20;
        public const int FixedStartGridHeight = 16;

        /// <summary>
        /// Route bit 1 (Nrm): the way on that runs program 300, the only one a floor of the first dungeon gets.
        /// </summary>
        public const int RouteNormal = 1;

        public const int FirstDeadEndPart = 28;
        public const int WayInOffset = 4;
        public const int FirstWayOnOffset = 8;
        public const int WayOnOffsetStep = 4;
        public const int ClosedDoorOffset = 4;
        public const int FirstHealingSourcePart = 108;
        public const int HealingSourcePartCount = 8;
        public const int FirstHealingPart = 136;
        public const int HealingPartCount = 4;
        public const int FirstPartCellPart = 232;
        public const int LastPartCellPart = 239;

        private const int RoomPlacementTries = 128;
        private const int CorridorStepLimit = 400;
        private const int TurnChance = 30;

        /// <summary>
        /// Branches added when the floor has fewer dead ends than its way in and ways on need. The game leaves a way on out instead; a floor
        /// without its way on cannot be left, so more dead ends are made.
        /// </summary>
        private const int ExtraBranchTries = 32;

        public readonly List<GridPartsInfo> ListPartsInfo;
        public readonly GridRoomScript RoomScript;
        public readonly int GenerationFlags;
        public readonly int FloorNumber;
        public readonly int RouteBits;

        public int GridWidth;
        public int GridHeight;
        public GridFloorCell[] ArrayCell;
        public readonly List<GridFloorRoom> ListRoom;

        /// <summary>
        /// The cell of the way in (-1 when the floor has none), where the player arrives.
        /// </summary>
        public int WayInCell;

        /// <summary>
        /// The room whose only entrance is locked (-1 when none): the gate key goes in a chest outside it.
        /// </summary>
        public int LockedRoom;

        /// <summary>
        /// Border trees (o00, o01) placed around the floor, as cells of the grid extended by two on each side.
        /// </summary>
        public readonly List<GridFloorTree> ListTree;

        private readonly DungeonRandom FloorRandom;

        public GridFloorGenerator(List<GridPartsInfo> ListPartsInfo, GridRoomScript RoomScript, int GenerationFlags, int FloorNumber, int RouteBits, int Seed)
        {
            this.ListPartsInfo = ListPartsInfo;
            this.RoomScript = RoomScript;
            this.GenerationFlags = GenerationFlags;
            this.FloorNumber = FloorNumber;
            this.RouteBits = RouteBits;
            ListRoom = new List<GridFloorRoom>();
            ListTree = new List<GridFloorTree>();
            FloorRandom = new DungeonRandom(Seed);
            WayInCell = -1;
            LockedRoom = -1;
            ArrayCell = new GridFloorCell[0];
        }

        public GridFloorCell GetCell(int Column, int Row)
        {
            return ArrayCell[Row * GridWidth + Column];
        }

        public bool IsInside(int Column, int Row)
        {
            return Column >= 0 && Row >= 0 && Column < GridWidth && Row < GridHeight;
        }

        public void Build()
        {
            if ((GenerationFlags & FlagFixedFloor) != 0)
            {
                BuildPresetFloor(0);
            }
            else if ((GenerationFlags & FlagPresetFloor) != 0)
            {
                BuildPresetFloor(GetPresetLayoutIndex());
            }
            else
            {
                BuildRandomFloor();
            }

            if ((GenerationFlags & FlagDummyTree) != 0)
            {
                PlaceDummyTrees();
            }
        }

        private void CreateGrid(int Width, int Height)
        {
            GridWidth = Width;
            GridHeight = Height;
            ArrayCell = new GridFloorCell[Width * Height];
            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                ArrayCell[C] = new GridFloorCell();
            }
        }

        /// <summary>
        /// Floors 5 and 11 use layout 0, other floors below 19 one of layouts 1 to 19, floors from 19 one of layouts 0 to 9.
        /// </summary>
        private int GetPresetLayoutIndex()
        {
            int LayoutIndex;
            if (FloorNumber == 5 || FloorNumber == 11)
            {
                LayoutIndex = 0;
            }
            else if (FloorNumber < 19)
            {
                LayoutIndex = 1 + FloorRandom.GetRange(19);
            }
            else
            {
                LayoutIndex = FloorRandom.GetRange(10);
            }

            if (LayoutIndex >= RoomScript.ListLayout.Count)
            {
                LayoutIndex = RoomScript.ListLayout.Count - 1;
            }

            return LayoutIndex;
        }

        /// <summary>
        /// CreatFixedMap: the layout is the whole floor, with its own corridors, way in and ways on.
        /// </summary>
        private void BuildPresetFloor(int LayoutIndex)
        {
            GridRoomLayout Layout = RoomScript.ListLayout[LayoutIndex];
            CreateGrid(Layout.Width, Layout.Height);
            CopyLayout(Layout, 0, 0, 0);
            FindLayoutWayIn();
        }

        /// <summary>
        /// The way in a layout brings with it: the one of a preset floor, or of a first room such as the beach of the Ocean's Roar Cave.
        /// </summary>
        private void FindLayoutWayIn()
        {
            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                GridFloorCell ActiveCell = ArrayCell[C];
                if (ActiveCell.Part >= 0 && WayInCell < 0 && ActiveCell.Part >= FirstDeadEndPart + WayInOffset && ActiveCell.Part < FirstDeadEndPart + FirstWayOnOffset)
                {
                    WayInCell = C;
                }
            }
        }

        private void BuildRandomFloor()
        {
            bool IsFixedStart = (GenerationFlags & FlagFixedStart) != 0;
            if (IsFixedStart)
            {
                CreateGrid(FixedStartGridWidth, FixedStartGridHeight);
            }
            else
            {
                CreateGrid(StandardGridSize, StandardGridSize);
            }

            if (IsFixedStart)
            {
                GridRoomLayout FirstLayout = RoomScript.ListLayout[0];
                CopyLayout(FirstLayout, 0, 0, 0);
                ListRoom.Add(new GridFloorRoom(0, 0, 0, FirstLayout.Width, FirstLayout.Height));
            }
            else
            {
                PlaceRandomRoom(0, int.MaxValue);
            }

            int RoomTarget = 4 + FloorRandom.GetRange(3);
            for (int R = 1; R < RoomTarget; ++R)
            {
                if (!PlaceRandomRoom(ListRoom.Count, RoomPlacementTries))
                {
                    continue;
                }

                GridFloorRoom NewRoom = ListRoom[ListRoom.Count - 1];
                GridFloorRoom LinkedRoom;
                if (ListRoom.Count == 2)
                {
                    LinkedRoom = ListRoom[0];
                }
                else if (IsFixedStart)
                {
                    LinkedRoom = ListRoom[1 + FloorRandom.GetRange(ListRoom.Count - 2)];
                }
                else
                {
                    LinkedRoom = ListRoom[FloorRandom.GetRange(ListRoom.Count - 1)];
                }

                if (IsFixedStart && LinkedRoom.Number == 0)
                {
                    DigCorridor(LinkedRoom, NewRoom, GridPartsInfo.SidePositiveX);
                }
                else
                {
                    DigCorridor(LinkedRoom, NewRoom, 0);
                }
            }

            int ExtraCorridorCount = 1 + FloorRandom.GetRange(3);
            for (int E = 0; E < ExtraCorridorCount && ListRoom.Count > 1; ++E)
            {
                int FirstRoomIndex = FloorRandom.GetRange(ListRoom.Count);
                int SecondRoomIndex = FloorRandom.GetRange(ListRoom.Count);
                if (FirstRoomIndex != SecondRoomIndex && !(IsFixedStart && (FirstRoomIndex == 0 || SecondRoomIndex == 0)))
                {
                    DigCorridor(ListRoom[FirstRoomIndex], ListRoom[SecondRoomIndex], 0);
                }
            }

            int DeadEndCount = 1 + FloorRandom.GetRange(3);
            for (int D = 0; D < DeadEndCount; ++D)
            {
                DigDeadEnd(ListRoom[FloorRandom.GetRange(ListRoom.Count)]);
            }

            for (int B = 0; B < 3; ++B)
            {
                AddBranch();
            }

            int NeededDeadEndCount = GetRouteCount();
            if ((GenerationFlags & FlagNoWayIn) == 0)
            {
                ++NeededDeadEndCount;
            }

            SetPartsIndex();
            for (int B = 0; B < ExtraBranchTries && GetDeadEndCells().Count < NeededDeadEndCount; ++B)
            {
                AddBranch();
                SetPartsIndex();
            }

            if ((GenerationFlags & FlagNoWayIn) == 0)
            {
                SetWayIn();
            }
            else
            {
                FindLayoutWayIn();
            }

            LockDoorRoom();

            if ((GenerationFlags & FlagNoHealing) == 0)
            {
                SetHealingRoom();
            }

            SetWaysOn();
        }

        /// <summary>
        /// Picks a layout at random, rejecting fixed ones and keeping one with its ROOM_RATE chance, then a position where it and the cells beside
        /// its edges (not its corners) are empty and inside the grid.
        /// </summary>
        private bool PlaceRandomRoom(int RoomNumber, int AttemptCount)
        {
            bool HasRandomLayout = false;
            foreach (GridRoomLayout ActiveLayout in RoomScript.ListLayout)
            {
                if (ActiveLayout.Fixed <= 0)
                {
                    HasRandomLayout = true;
                }
            }

            if (!HasRandomLayout)
            {
                return false;
            }

            GridRoomLayout ChosenLayout = null;
            while (ChosenLayout == null)
            {
                GridRoomLayout DrawnLayout = RoomScript.ListLayout[FloorRandom.GetRange(RoomScript.ListLayout.Count)];
                if (DrawnLayout.Fixed <= 0 && DrawnLayout.Rate >= FloorRandom.GetRange(100))
                {
                    ChosenLayout = DrawnLayout;
                }
            }

            for (int T = 0; T < AttemptCount; ++T)
            {
                int ColumnRange = GridWidth - ChosenLayout.Width - 1;
                int RowRange = GridHeight - ChosenLayout.Height - 1;
                if (ColumnRange < 1 || RowRange < 1)
                {
                    return false;
                }

                int Column = 1 + FloorRandom.GetRange(ColumnRange);
                int Row = 1 + FloorRandom.GetRange(RowRange);
                if (IsRoomAreaFree(ChosenLayout, Column, Row))
                {
                    CopyLayout(ChosenLayout, Column, Row, RoomNumber);
                    ListRoom.Add(new GridFloorRoom(RoomNumber, Column, Row, ChosenLayout.Width, ChosenLayout.Height));
                    return true;
                }
            }

            return false;
        }

        private bool IsRoomAreaFree(GridRoomLayout Layout, int Column, int Row)
        {
            for (int R = -1; R <= Layout.Height; ++R)
            {
                for (int C = -1; C <= Layout.Width; ++C)
                {
                    bool IsCorner = (R == -1 || R == Layout.Height) && (C == -1 || C == Layout.Width);
                    if (IsCorner)
                    {
                        continue;
                    }

                    if (!IsInside(Column + C, Row + R) || !GetCell(Column + C, Row + R).IsEmpty)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void CopyLayout(GridRoomLayout Layout, int Column, int Row, int RoomNumber)
        {
            for (int R = 0; R < Layout.Height; ++R)
            {
                for (int C = 0; C < Layout.Width; ++C)
                {
                    int Part = Layout.GetPart(C, R);
                    if (Part < 0 || Part >= ListPartsInfo.Count)
                    {
                        continue;
                    }

                    GridFloorCell TargetCell = GetCell(Column + C, Row + R);
                    GridPartsInfo PartInfo = ListPartsInfo[Part];
                    TargetCell.Part = Part;
                    TargetCell.Attribute = Layout.GetAttribute(C, R);
                    TargetCell.Kind = PartInfo.Kind;
                    TargetCell.Link = PartInfo.Link;
                    TargetCell.Entrance = PartInfo.Entrance;
                    TargetCell.Room = RoomNumber;
                    if (TargetCell.Kind == GridPartsInfo.KindCorridor || TargetCell.Kind == 0)
                    {
                        TargetCell.Room = GridFloorCell.NoRoom;
                        if (TargetCell.Kind == 0)
                        {
                            TargetCell.Kind = GridPartsInfo.KindCorridor;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// A room cell a corridor may enter through Side: a cell of a standard room (not a healing or part cell) whose Side is closed.
        /// </summary>
        private bool CanEnterRoomCell(GridFloorCell RoomCell, int Side)
        {
            if (!RoomCell.IsRoom || (RoomCell.Link & Side) != 0 || (RoomCell.Kind & GridPartsInfo.KindEntrance) != 0)
            {
                return false;
            }

            if ((RoomCell.Kind & (GridPartsInfo.KindHealing | GridPartsInfo.KindWayInOut | 0x100)) != 0)
            {
                return false;
            }

            return FindDoorPart(RoomCell.Kind | GridPartsInfo.KindEntrance, Side, RoomCell.Link | Side) >= 0;
        }

        private int FindDoorPart(int Kind, int Entrance, int Link)
        {
            for (int P = 0; P < ListPartsInfo.Count; ++P)
            {
                GridPartsInfo ActivePart = ListPartsInfo[P];
                if (ActivePart.Kind == Kind && ActivePart.Entrance == Entrance && ActivePart.Link == Link)
                {
                    return P;
                }
            }

            return -1;
        }

        private int FindCorridorPart(int Link)
        {
            for (int P = 0; P < ListPartsInfo.Count; ++P)
            {
                GridPartsInfo ActivePart = ListPartsInfo[P];
                if (ActivePart.Kind == GridPartsInfo.KindCorridor && ActivePart.Link == Link)
                {
                    return P;
                }
            }

            return -1;
        }

        /// <summary>
        /// The side of SourceRoom facing TargetRoom, the larger of the two distances deciding.
        /// </summary>
        private static int GetFacingSide(GridFloorRoom SourceRoom, GridFloorRoom TargetRoom)
        {
            float ColumnDistance = TargetRoom.CenterColumn - SourceRoom.CenterColumn;
            float RowDistance = TargetRoom.CenterRow - SourceRoom.CenterRow;
            if (System.Math.Abs(ColumnDistance) >= System.Math.Abs(RowDistance))
            {
                if (ColumnDistance >= 0)
                {
                    return GridPartsInfo.SidePositiveX;
                }

                return GridPartsInfo.SideNegativeX;
            }

            if (RowDistance >= 0)
            {
                return GridPartsInfo.SidePositiveZ;
            }

            return GridPartsInfo.SideNegativeZ;
        }

        /// <summary>
        /// The room cells a corridor can leave SourceRoom from through Side, with an empty cell outside.
        /// </summary>
        private List<int> GetExitCells(GridFloorRoom SourceRoom, int Side)
        {
            List<int> ListExitCell = new List<int>();
            for (int R = 0; R < SourceRoom.Height; ++R)
            {
                for (int C = 0; C < SourceRoom.Width; ++C)
                {
                    int Column = SourceRoom.Column + C;
                    int Row = SourceRoom.Row + R;
                    GridFloorCell RoomCell = GetCell(Column, Row);
                    if (RoomCell.Room != SourceRoom.Number || !CanEnterRoomCell(RoomCell, Side))
                    {
                        continue;
                    }

                    int OutsideColumn = Column + GridPartsInfo.GetColumnStep(Side);
                    int OutsideRow = Row + GridPartsInfo.GetRowStep(Side);
                    if (IsInside(OutsideColumn, OutsideRow) && GetCell(OutsideColumn, OutsideRow).IsEmpty)
                    {
                        ListExitCell.Add(Row * GridWidth + Column);
                    }
                }
            }

            return ListExitCell;
        }

        /// <summary>
        /// Leaves SourceRoom through a door on the side facing TargetRoom (or ForcedSide), then steps toward TargetRoom, turning at random,
        /// until the corridor meets a corridor or a room. Returns the corridor's last cell, or -1 when no corridor could start.
        /// </summary>
        private int DigCorridor(GridFloorRoom SourceRoom, GridFloorRoom TargetRoom, int ForcedSide)
        {
            int Side = ForcedSide;
            if (Side == 0)
            {
                Side = GetFacingSide(SourceRoom, TargetRoom);
            }

            List<int> ListExitCell = GetExitCells(SourceRoom, Side);
            if (ListExitCell.Count == 0 && ForcedSide == 0)
            {
                for (int S = 1; S <= GridPartsInfo.SideNegativeX && ListExitCell.Count == 0; S <<= 1)
                {
                    Side = S;
                    ListExitCell = GetExitCells(SourceRoom, Side);
                }
            }

            if (ListExitCell.Count == 0)
            {
                return -1;
            }

            int StartCell = ListExitCell[FloorRandom.GetRange(ListExitCell.Count)];
            int Column = StartCell % GridWidth;
            int Row = StartCell / GridWidth;
            OpenRoomCell(GetCell(Column, Row), Side);

            Column += GridPartsInfo.GetColumnStep(Side);
            Row += GridPartsInfo.GetRowStep(Side);
            GridFloorCell CorridorCell = GetCell(Column, Row);
            MakeCorridor(CorridorCell);
            CorridorCell.Link |= GridPartsInfo.GetOppositeSide(Side);

            int TargetColumn = (int)System.Math.Round(TargetRoom.CenterColumn);
            int TargetRow = (int)System.Math.Round(TargetRoom.CenterRow);
            int Direction = Side;
            for (int S = 0; S < CorridorStepLimit; ++S)
            {
                List<int> ListDirection = GetCorridorDirections(Column, Row, TargetColumn, TargetRow, Direction);
                bool HasMoved = false;
                foreach (int NextDirection in ListDirection)
                {
                    int NextColumn = Column + GridPartsInfo.GetColumnStep(NextDirection);
                    int NextRow = Row + GridPartsInfo.GetRowStep(NextDirection);
                    if (!IsInside(NextColumn, NextRow))
                    {
                        continue;
                    }

                    GridFloorCell NextCell = GetCell(NextColumn, NextRow);
                    int BackSide = GridPartsInfo.GetOppositeSide(NextDirection);
                    if (NextCell.IsCorridor)
                    {
                        GetCell(Column, Row).Link |= NextDirection;
                        NextCell.Link |= BackSide;
                        return NextRow * GridWidth + NextColumn;
                    }

                    if (NextCell.IsRoom)
                    {
                        if (!CanEnterRoomCell(NextCell, BackSide))
                        {
                            continue;
                        }

                        GetCell(Column, Row).Link |= NextDirection;
                        OpenRoomCell(NextCell, BackSide);
                        return NextRow * GridWidth + NextColumn;
                    }

                    if (!NextCell.IsEmpty)
                    {
                        continue;
                    }

                    GetCell(Column, Row).Link |= NextDirection;
                    MakeCorridor(NextCell);
                    NextCell.Link |= BackSide;
                    Column = NextColumn;
                    Row = NextRow;
                    Direction = NextDirection;
                    HasMoved = true;
                    break;
                }

                if (!HasMoved)
                {
                    return Row * GridWidth + Column;
                }
            }

            return Row * GridWidth + Column;
        }

        /// <summary>
        /// The directions to try from (Column, Row): toward the target first, sometimes turning aside, then the rest.
        /// </summary>
        private List<int> GetCorridorDirections(int Column, int Row, int TargetColumn, int TargetRow, int Direction)
        {
            List<int> ListDirection = new List<int>();
            int ColumnDirection = 0;
            int RowDirection = 0;
            if (TargetColumn > Column)
            {
                ColumnDirection = GridPartsInfo.SidePositiveX;
            }
            else if (TargetColumn < Column)
            {
                ColumnDirection = GridPartsInfo.SideNegativeX;
            }

            if (TargetRow > Row)
            {
                RowDirection = GridPartsInfo.SidePositiveZ;
            }
            else if (TargetRow < Row)
            {
                RowDirection = GridPartsInfo.SideNegativeZ;
            }

            if (FloorRandom.GetRange(100) < TurnChance)
            {
                AddDirection(ListDirection, RowDirection);
                AddDirection(ListDirection, ColumnDirection);
            }
            else if (System.Math.Abs(TargetColumn - Column) >= System.Math.Abs(TargetRow - Row))
            {
                AddDirection(ListDirection, ColumnDirection);
                AddDirection(ListDirection, RowDirection);
            }
            else
            {
                AddDirection(ListDirection, RowDirection);
                AddDirection(ListDirection, ColumnDirection);
            }

            AddDirection(ListDirection, Direction);
            for (int S = 1; S <= GridPartsInfo.SideNegativeX; S <<= 1)
            {
                AddDirection(ListDirection, S);
            }

            return ListDirection;
        }

        private static void AddDirection(List<int> ListDirection, int Direction)
        {
            if (Direction != 0 && !ListDirection.Contains(Direction))
            {
                ListDirection.Add(Direction);
            }
        }

        private static void MakeCorridor(GridFloorCell TargetCell)
        {
            TargetCell.Kind = GridPartsInfo.KindCorridor;
            TargetCell.Room = GridFloorCell.NoRoom;
            TargetCell.Part = GridFloorCell.NoPart;
        }

        private static void OpenRoomCell(GridFloorCell RoomCell, int Side)
        {
            RoomCell.Kind |= GridPartsInfo.KindEntrance;
            RoomCell.Entrance = Side;
            RoomCell.Link |= Side;
        }

        /// <summary>
        /// CreatDummyRoot: a corridor leaving a room toward nothing, two to five cells long.
        /// </summary>
        private void DigDeadEnd(GridFloorRoom SourceRoom)
        {
            int Side = 1 << FloorRandom.GetRange(4);
            List<int> ListExitCell = GetExitCells(SourceRoom, Side);
            if (ListExitCell.Count == 0)
            {
                return;
            }

            int StartCell = ListExitCell[FloorRandom.GetRange(ListExitCell.Count)];
            int Column = StartCell % GridWidth;
            int Row = StartCell / GridWidth;
            int Length = 2 + FloorRandom.GetRange(4);
            int StepColumn = GridPartsInfo.GetColumnStep(Side);
            int StepRow = GridPartsInfo.GetRowStep(Side);
            int BackSide = GridPartsInfo.GetOppositeSide(Side);
            int DugCount = 0;
            while (DugCount < Length)
            {
                int NextColumn = Column + StepColumn;
                int NextRow = Row + StepRow;
                if (!IsInside(NextColumn, NextRow) || !GetCell(NextColumn, NextRow).IsEmpty || !HasEmptySides(NextColumn, NextRow, BackSide))
                {
                    break;
                }

                if (DugCount == 0)
                {
                    OpenRoomCell(GetCell(Column, Row), Side);
                }
                else
                {
                    GetCell(Column, Row).Link |= Side;
                }

                GridFloorCell NextCell = GetCell(NextColumn, NextRow);
                MakeCorridor(NextCell);
                NextCell.Link |= BackSide;
                Column = NextColumn;
                Row = NextRow;
                ++DugCount;
            }
        }

        /// <summary>
        /// True when no corridor or room touches (Column, Row) except through ComingFrom, so a dead end does not open onto its neighbours.
        /// </summary>
        private bool HasEmptySides(int Column, int Row, int ComingFrom)
        {
            for (int S = 1; S <= GridPartsInfo.SideNegativeX; S <<= 1)
            {
                if (S == ComingFrom)
                {
                    continue;
                }

                int NeighbourColumn = Column + GridPartsInfo.GetColumnStep(S);
                int NeighbourRow = Row + GridPartsInfo.GetRowStep(S);
                if (IsInside(NeighbourColumn, NeighbourRow) && !GetCell(NeighbourColumn, NeighbourRow).IsEmpty)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// CreatTermParts: one cell of corridor added beside a corridor cell. The game draws cells until one has an empty side (do while
        /// open_dirs == 0), so a branch is always added when the floor has room for one: here the draw is among the corridor cells and sides
        /// that have room.
        /// </summary>
        private void AddBranch()
        {
            List<int> ListBranchCell = new List<int>();
            List<int> ListBranchSide = new List<int>();
            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                if (!ArrayCell[C].IsCorridor)
                {
                    continue;
                }

                for (int S = 1; S <= GridPartsInfo.SideNegativeX; S <<= 1)
                {
                    int BranchColumn = C % GridWidth + GridPartsInfo.GetColumnStep(S);
                    int BranchRow = C / GridWidth + GridPartsInfo.GetRowStep(S);
                    if (IsInside(BranchColumn, BranchRow) && GetCell(BranchColumn, BranchRow).IsEmpty
                        && HasEmptySides(BranchColumn, BranchRow, GridPartsInfo.GetOppositeSide(S)))
                    {
                        ListBranchCell.Add(C);
                        ListBranchSide.Add(S);
                    }
                }
            }

            if (ListBranchCell.Count == 0)
            {
                return;
            }

            int Pick = FloorRandom.GetRange(ListBranchCell.Count);
            int SourceCell = ListBranchCell[Pick];
            int Side = ListBranchSide[Pick];
            int NextColumn = SourceCell % GridWidth + GridPartsInfo.GetColumnStep(Side);
            int NextRow = SourceCell / GridWidth + GridPartsInfo.GetRowStep(Side);
            int BackSide = GridPartsInfo.GetOppositeSide(Side);
            ArrayCell[SourceCell].Link |= Side;
            GridFloorCell NextCell = GetCell(NextColumn, NextRow);
            MakeCorridor(NextCell);
            NextCell.Link |= BackSide;
        }

        /// <summary>
        /// SetPartsIndex: each room entrance takes the first door part of its kind, entrance side and open sides, and each corridor the first
        /// corridor part of its open sides.
        /// </summary>
        private void SetPartsIndex()
        {
            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                GridFloorCell ActiveCell = ArrayCell[C];
                if (!ActiveCell.IsRoom || (ActiveCell.Kind & GridPartsInfo.KindEntrance) == 0 || ActiveCell.Entrance == 0)
                {
                    continue;
                }

                if (ActiveCell.Part >= 0 && ListPartsInfo[ActiveCell.Part].Entrance == ActiveCell.Entrance && ListPartsInfo[ActiveCell.Part].Link == ActiveCell.Link)
                {
                    continue;
                }

                int DoorPart = FindDoorPart(ActiveCell.Kind, ActiveCell.Entrance, ActiveCell.Link);
                if (DoorPart >= 0)
                {
                    ActiveCell.Part = DoorPart;
                }
            }

            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                GridFloorCell ActiveCell = ArrayCell[C];
                if (!ActiveCell.IsCorridor)
                {
                    continue;
                }

                if (ActiveCell.Part >= 0 && ListPartsInfo[ActiveCell.Part].Link == ActiveCell.Link)
                {
                    continue;
                }

                ActiveCell.Part = FindCorridorPart(ActiveCell.Link);
            }
        }

        private int GetRouteCount()
        {
            int RouteCount = 0;
            for (int B = 0; B < 4; ++B)
            {
                if ((RouteBits & (1 << B)) != 0)
                {
                    ++RouteCount;
                }
            }

            return RouteCount;
        }

        private List<int> GetDeadEndCells()
        {
            List<int> ListDeadEnd = new List<int>();
            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                int Part = ArrayCell[C].Part;
                if (ArrayCell[C].IsCorridor && Part >= FirstDeadEndPart && Part < FirstDeadEndPart + WayInOffset)
                {
                    ListDeadEnd.Add(C);
                }
            }

            return ListDeadEnd;
        }

        /// <summary>
        /// A random dead end becomes the way in (way32 to way35).
        /// </summary>
        private void SetWayIn()
        {
            List<int> ListDeadEnd = GetDeadEndCells();
            if (ListDeadEnd.Count == 0)
            {
                return;
            }

            WayInCell = ListDeadEnd[FloorRandom.GetRange(ListDeadEnd.Count)];
            ArrayCell[WayInCell].Part += WayInOffset;
            ArrayCell[WayInCell].Kind = GridPartsInfo.KindWayInOut;
        }

        /// <summary>
        /// CreatDoorRoom: half the time, a room with exactly one entrance (and no door56 to door63 cell) gets that entrance locked.
        /// </summary>
        private void LockDoorRoom()
        {
            if (FloorRandom.GetRange(100) >= 50)
            {
                return;
            }

            List<int> ListLockableDoor = new List<int>();
            foreach (GridFloorRoom ActiveRoom in ListRoom)
            {
                int EntranceCell = -1;
                int EntranceCount = 0;
                bool HasPartCell = false;
                for (int C = 0; C < ArrayCell.Length; ++C)
                {
                    GridFloorCell ActiveCell = ArrayCell[C];
                    if (ActiveCell.Room != ActiveRoom.Number)
                    {
                        continue;
                    }

                    if (ActiveCell.Part >= FirstPartCellPart && ActiveCell.Part <= LastPartCellPart)
                    {
                        HasPartCell = true;
                    }

                    if ((ActiveCell.Kind & GridPartsInfo.KindEntrance) != 0 && ActiveCell.Entrance != 0)
                    {
                        EntranceCell = C;
                        ++EntranceCount;
                    }
                }

                if (EntranceCount == 1 && !HasPartCell && ActiveRoom.Number != GetCellRoomOfWayIn())
                {
                    ListLockableDoor.Add(EntranceCell);
                }
            }

            if (ListLockableDoor.Count == 0)
            {
                return;
            }

            int LockedCell = ListLockableDoor[FloorRandom.GetRange(ListLockableDoor.Count)];
            int ClosedPart = ArrayCell[LockedCell].Part + ClosedDoorOffset;
            if (ClosedPart < ListPartsInfo.Count && (ListPartsInfo[ClosedPart].Kind & GridPartsInfo.KindClosed) != 0)
            {
                ArrayCell[LockedCell].Part = ClosedPart;
                ArrayCell[LockedCell].Kind |= GridPartsInfo.KindClosed;
                LockedRoom = ArrayCell[LockedCell].Room;
            }
        }

        /// <summary>
        /// Gives a locked entrance its open part back.
        /// </summary>
        public void UnlockRoom(GridFloorCell LockedCell)
        {
            LockedCell.Part -= ClosedDoorOffset;
            LockedCell.Kind &= ~GridPartsInfo.KindClosed;
            LockedRoom = -1;
        }

        private int GetCellRoomOfWayIn()
        {
            if (WayInCell < 0)
            {
                return GridFloorCell.NoRoom;
            }

            return ArrayCell[WayInCell].Room;
        }

        /// <summary>
        /// SetHealingPointIndex: 51 times in 100, one room28 to room35 cell becomes a healing room (room56 to room59, by its open sides).
        /// </summary>
        private void SetHealingRoom()
        {
            if (FloorRandom.GetRange(100) >= 51)
            {
                return;
            }

            List<int> ListHealingSource = new List<int>();
            for (int C = 0; C < ArrayCell.Length; ++C)
            {
                int Part = ArrayCell[C].Part;
                if (Part >= FirstHealingSourcePart && Part < FirstHealingSourcePart + HealingSourcePartCount)
                {
                    ListHealingSource.Add(C);
                }
            }

            if (ListHealingSource.Count == 0)
            {
                return;
            }

            GridFloorCell HealingCell = ArrayCell[ListHealingSource[FloorRandom.GetRange(ListHealingSource.Count)]];
            HealingCell.Part = FirstHealingPart + (HealingCell.Part - FirstHealingSourcePart) % HealingPartCount;
            HealingCell.Kind = ListPartsInfo[HealingCell.Part].Kind;
        }

        /// <summary>
        /// One way on for each route bit, each on a dead end left over: dead end + 8 (route 0), + 12, + 16 or + 20.
        /// </summary>
        private void SetWaysOn()
        {
            for (int B = 0; B < 4; ++B)
            {
                if ((RouteBits & (1 << B)) == 0)
                {
                    continue;
                }

                List<int> ListDeadEnd = GetDeadEndCells();
                if (ListDeadEnd.Count == 0)
                {
                    return;
                }

                GridFloorCell WayOnCell = ArrayCell[ListDeadEnd[FloorRandom.GetRange(ListDeadEnd.Count)]];
                WayOnCell.Part += FirstWayOnOffset + B * WayOnOffsetStep;
                WayOnCell.Kind = GridPartsInfo.KindWayInOut;
            }
        }

        /// <summary>
        /// SetDummyTree: o00 on every empty cell touching the floor (diagonals too), o01 on every empty cell touching an o00, on the grid extended
        /// by two cells on each side.
        /// </summary>
        private void PlaceDummyTrees()
        {
            int ExtendedWidth = GridWidth + 4;
            int ExtendedHeight = GridHeight + 4;
            int[] ArrayRing = new int[ExtendedWidth * ExtendedHeight];
            for (int Ring = 1; Ring <= 2; ++Ring)
            {
                for (int R = 0; R < ExtendedHeight; ++R)
                {
                    for (int C = 0; C < ExtendedWidth; ++C)
                    {
                        if (ArrayRing[R * ExtendedWidth + C] != 0 || IsFloorCell(C - 2, R - 2))
                        {
                            continue;
                        }

                        if (TouchesRing(ArrayRing, ExtendedWidth, ExtendedHeight, C, R, Ring - 1))
                        {
                            ArrayRing[R * ExtendedWidth + C] = Ring;
                            ListTree.Add(new GridFloorTree(C - 2, R - 2, Ring == 1));
                        }
                    }
                }
            }
        }

        private bool IsFloorCell(int Column, int Row)
        {
            return IsInside(Column, Row) && GetCell(Column, Row).Part >= 0;
        }

        private bool TouchesRing(int[] ArrayRing, int ExtendedWidth, int ExtendedHeight, int Column, int Row, int Ring)
        {
            for (int R = -1; R <= 1; ++R)
            {
                for (int C = -1; C <= 1; ++C)
                {
                    int NeighbourColumn = Column + C;
                    int NeighbourRow = Row + R;
                    if ((R == 0 && C == 0) || NeighbourColumn < 0 || NeighbourRow < 0 || NeighbourColumn >= ExtendedWidth || NeighbourRow >= ExtendedHeight)
                    {
                        continue;
                    }

                    if (Ring == 0 && IsFloorCell(NeighbourColumn - 2, NeighbourRow - 2))
                    {
                        return true;
                    }

                    if (Ring > 0 && ArrayRing[NeighbourRow * ExtendedWidth + NeighbourColumn] == Ring)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
