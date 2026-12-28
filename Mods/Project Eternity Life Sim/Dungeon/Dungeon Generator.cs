using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The strongest creature of a dungeon waits in the lair, at the end of its last floor.
    public enum DungeonPurpose { Entrance, Guard, Treasure, Rescue, Rest, Shrine, Exit, Lair }
    public sealed class DungeonRoom
    {
        public Rectangle Bounds;
        public DungeonPurpose Purpose;
        // What the room is built like. The path of its kind starts with it, so it is not saved with the floor.
        public DungeonTheme Theme;
        // What stands in the room and who lives there.
        public DungeonRoomKind Kind;
        // The kind of tiles the room gets where a floor is drawn tile by tile.
        public int TileStyle;
        public int Elevation;
        // Whether the room keeps the shape someone drew by hand. Known only until the floor is filled, like the ways in and the marks of the drawing.
        public bool IsDrawn;
        // Whether walls that a gate can close stand around a place in the open. Known only while the floor is dug: the stairs down, the chief and the treasure go behind them.
        public bool IsWalled;
        public readonly List<DungeonWayIn> ListWayIn;
        public readonly List<DungeonDrawnMark> ListMark;

        public DungeonRoom()
        {
            ListWayIn = new List<DungeonWayIn>();
            ListMark = new List<DungeonDrawnMark>();
        }

        // The floor it was dug on goes to its place on a larger one.
        public void Shift(Point Offset)
        {
            Bounds.Offset(Offset);
            for (int W = 0; W < ListWayIn.Count; W++)
            {
                ListWayIn[W] = ListWayIn[W].GetMoved(Offset);
            }

            for (int M = 0; M < ListMark.Count; M++)
            {
                ListMark[M] = new DungeonDrawnMark(ListMark[M].Kind, ListMark[M].Cell + Offset);
            }
        }

        public bool HasMark(DungeonDrawnMark.Kinds MarkKind)
        {
            foreach (DungeonDrawnMark RoomMark in ListMark)
            {
                if (RoomMark.Kind == MarkKind)
                {
                    return true;
                }
            }

            return false;
        }
    }
    public sealed class DungeonLink
    {
        public int A, B, Width;
        public bool Shortcut;
    }
    public sealed class DungeonObject
    {
        public int X, Y;
        public bool Opened;
        public int Gold;
        public string Item = "";
        public int Amount;
        // Whether a key of the floor lies in it.
        public bool HoldsKey;
    }
    public static class DungeonGenerator
    {
        public const int Version = 4;
        public const int MaximumSize = 128;
        public const int MaximumAttempts = 8;
        // The first ones may have rooms drawn by hand. The others do without, in case those fit nowhere.
        const int DrawnRoomAttempts = 5;
        const int MinimumSize = 32;
        // One to arrive in, one that is guarded and one to leave by.
        const int FewestRooms = 3;
        const int HallWidth = 2;
        const int NarrowHallWidth = 1;
        // One hall out of this many is narrow.
        const int NarrowHallEvery = 4;
        // One more way through the floor for this many rooms, so that people can go around in circles.
        const int RoomsPerShortcut = 4;
        // From this many rooms free for it, a second one is guarded.
        const int RoomsForSecondGuard = 6;
        // A lair is at least this large, in cells, when some room far enough is.
        const int SmallestLair = 36;

        static readonly Point[] ArraySide = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };

        // Link is the cell of the stairs down of the floor above, or negative on the first floor.
        public static DungeonFloor Build(DungeonStyle Style, int Seed, int Index, int Count, int Width, int Height, int LinkX, int LinkY)
        {
            if (Count < 1 || Index < 0 || Index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(Index));
            }

            if (Width > MaximumSize || Height > MaximumSize)
            {
                throw new ArgumentOutOfRangeException(nameof(Width), "Dungeon generation is bounded to 128 cells per side.");
            }

            List<DungeonTheme> ListTheme = Style.GetFloorThemes(Seed, Index);
            List<List<DungeonPlannedRoom>> ListPlan = PlanRooms(Style, Seed, Index, Count);
            for (int A = 0; A < MaximumAttempts; A++)
            {
                int Key = unchecked(Seed * 73856093 ^ Index * 19349663 ^ A * 83492791);
                DungeonFloor Floor = CreateRock(Index, Math.Max(MinimumSize, Width), Math.Max(MinimumSize, Height), Key);
                bool[] ArrayPillarChoice = new bool[Floor.Cells.Length];
                if (A == DrawnRoomAttempts)
                {
                    foreach (List<DungeonPlannedRoom> ListPlannedRoom in ListPlan)
                    {
                        ListPlannedRoom.Clear();
                    }
                }

                List<DungeonPart> ListPart = DigFloor(Floor, ListTheme, ListPlan, new Point(LinkX, LinkY), ArrayPillarChoice, new Random(Key));
                DungeonWfc Solver = new DungeonWfc(Floor, Key ^ 0x297f2a, ArrayPillarChoice);
                if (Floor.Rooms.Count < FewestRooms || !Validate(Floor) || !Solver.Solve(Validate))
                {
                    continue;
                }

                // People leave by the last part.
                int FirstChoice = ListPart[ListPart.Count - 1].FirstRoomId;
                int LastRoomId = GetLastRoomId(Floor, FirstChoice, 0);
                if (Index == Count - 1)
                {
                    LastRoomId = GetLairId(Floor, FirstChoice);
                }

                if (LastRoomId < 0)
                {
                    continue;
                }

                if (Index < Count - 1)
                {
                    DigExit(Floor, LastRoomId);
                    Floor.RoomDetails[LastRoomId].Purpose = DungeonPurpose.Exit;
                }
                else
                {
                    Floor.RoomDetails[LastRoomId].Purpose = DungeonPurpose.Lair;
                }

                foreach (DungeonPart DugPart in ListPart)
                {
                    AssignPurposes(Floor, DugPart, LastRoomId);
                }

                // The rooms drawn by hand may leave too little place for the others.
                bool IsWhole = HasRoomFor(Floor, DungeonPurpose.Guard) && HasRoomFor(Floor, DungeonPurpose.Treasure);
                if (HasPlannedRoom(ListPlan) && !IsWhole)
                {
                    continue;
                }

                Floor.ChooseRoomKinds();
                OpenDoorways(Floor);
                return Floor;
            }

            throw new InvalidOperationException("Dungeon generation exhausted its bounded WFC/validation retries.");
        }

        // The rooms drawn by hand that each part of the floor gets: for each use, a kind of room is chosen among all those with that use, and some have a shape of their own. Such a room
        // comes once in a dungeon at most, so the floors above choose theirs first.
        static List<List<DungeonPlannedRoom>> PlanRooms(DungeonStyle Style, int Seed, int Index, int Count)
        {
            List<List<DungeonPlannedRoom>> ListPlan = new List<List<DungeonPlannedRoom>>();
            HashSet<DungeonRoomKind> SetPlannedKind = new HashSet<DungeonRoomKind>();
            for (int F = 0; F <= Index; F++)
            {
                ListPlan.Clear();
                Random Dice = new Random(unchecked(Seed * 83492791 ^ F * 73856093));
                List<DungeonTheme> ListTheme = Style.GetFloorThemes(Seed, F);
                for (int T = 0; T < ListTheme.Count; T++)
                {
                    List<DungeonPlannedRoom> ListPlannedRoom = new List<DungeonPlannedRoom>();
                    foreach (DungeonPurpose Purpose in GetPlannedPurposes(F == Count - 1 && T == ListTheme.Count - 1, Dice))
                    {
                        DungeonRoomKind Kind = ListTheme[T].ChooseRoomKind(Purpose, F + 1, Dice.Next());
                        int QuarterTurns = Dice.Next(4);
                        bool IsMirrored = Dice.Next(2) == 0;
                        if (Kind.Drawing != null && SetPlannedKind.Add(Kind))
                        {
                            ListPlannedRoom.Add(new DungeonPlannedRoom(Kind, Purpose, Kind.Drawing.GetTurned(QuarterTurns, IsMirrored)));
                        }
                    }

                    ListPlan.Add(ListPlannedRoom);
                }
            }

            return ListPlan;
        }

        static bool HasPlannedRoom(List<List<DungeonPlannedRoom>> ListPlan)
        {
            foreach (List<DungeonPlannedRoom> ListPlannedRoom in ListPlan)
            {
                if (ListPlannedRoom.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // What a part of a floor may have a room drawn by hand for.
        static List<DungeonPurpose> GetPlannedPurposes(bool HasLair, Random Dice)
        {
            List<DungeonPurpose> ListPurpose = new List<DungeonPurpose>();
            if (HasLair)
            {
                ListPurpose.Add(DungeonPurpose.Lair);
            }

            ListPurpose.Add(DungeonPurpose.Guard);
            ListPurpose.Add(DungeonPurpose.Treasure);
            if (Dice.Next(2) == 0)
            {
                ListPurpose.Add(DungeonPurpose.Rescue);
            }
            else
            {
                ListPurpose.Add(DungeonPurpose.Rest);
            }

            return ListPurpose;
        }

        // A floor where nothing is dug yet.
        public static DungeonFloor CreateRock(int Index, int Width, int Height, int Key)
        {
            DungeonFloor Floor = new DungeonFloor();
            Floor.Width = Width;
            Floor.Height = Height;
            Floor.Index = Index;
            Floor.GenerationVersion = Version;
            Floor.VisualSeed = Key;
            Floor.Cells = new DungeonCell[Width * Height];
            for (int Y = 0; Y < Height; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    DungeonCell RockCell = new DungeonCell();
                    RockCell.X = X;
                    RockCell.Y = Y;
                    Floor.Cells[Y * Width + X] = RockCell;
                }
            }

            return Floor;
        }

        // One part for each theme. Every part is dug by itself, with its halves of the halls to the others, and then all of them go to the floor.
        static List<DungeonPart> DigFloor(DungeonFloor Floor, List<DungeonTheme> ListTheme, List<List<DungeonPlannedRoom>> ListPlan, Point Link, bool[] ArrayPillarChoice, Random Dice)
        {
            Point NoCell = new Point(-1, -1);
            DungeonPartition Partition = new DungeonPartition(Floor.Width, Floor.Height, ListTheme.Count, Link, Dice);
            List<DungeonPart> ListPart = new List<DungeonPart>();
            for (int P = 0; P < ListTheme.Count; P++)
            {
                Rectangle Place = Partition.ListPlace[P];
                Point PartLink = NoCell;
                if (P == 0 && Link.X >= 0)
                {
                    PartLink = Link - Place.Location;
                }

                DungeonPart Part = new DungeonPart(ListTheme[P], ListPlan[P], Place, CreateRock(Floor.Index, Place.Width, Place.Height, Floor.VisualSeed));
                Part.Theme.Architect.DigRooms(Part.Floor, Part.ListPlannedRoom, PartLink, Dice);
                JoinRooms(Part.Floor, Part.Theme.Architect, Dice);
                if (P == 0)
                {
                    DigEntry(Part, PartLink, Dice);
                }

                ListPart.Add(Part);
            }

            List<DungeonJoint> ListJoint = Partition.CreateJoints(ListPart);
            foreach (DungeonJoint Joint in ListJoint)
            {
                Joint.DigHalves(Dice);
            }

            foreach (DungeonPart DugPart in ListPart)
            {
                DugPart.Theme.Architect.AdornRooms(DugPart.Floor, DugPart.Entry, DugPart.ArrayPillarChoice, Dice);
                DugPart.MoveTo(Floor, ArrayPillarChoice);
            }

            foreach (DungeonJoint Joint in ListJoint)
            {
                Joint.DigMiddle(Floor);
            }

            Point Entry = ListPart[0].Entry + ListPart[0].Place.Location;
            Floor.EntryX = Entry.X;
            Floor.EntryY = Entry.Y;
            Floor.UpX = Entry.X;
            Floor.UpY = Entry.Y;
            Floor.EntryLeaves = Floor.Index == 0;
            RaiseWalls(Floor);
            return ListPart;
        }

        // Where people arrive, in the part under the stairs of the floor above.
        static void DigEntry(DungeonPart Part, Point PartLink, Random Dice)
        {
            Part.Entry = Part.Theme.Architect.DigEntry(Part.Floor, PartLink, Dice);
            Part.Floor.At(Part.Entry.X, Part.Entry.Y).Role = DungeonRole.StairUp;
            Part.Floor.RoomDetails[GetNearestRoomId(Part.Floor, Part.Entry)].Purpose = DungeonPurpose.Entrance;
        }

        // Joins every room to the nearest one already joined, then a few more.
        static void JoinRooms(DungeonFloor Floor, DungeonArchitect Architect, Random Dice)
        {
            HashSet<int> SetPair = new HashSet<int>();
            List<int> ListJoined = new List<int>();
            List<int> ListApart = new List<int>();
            ListJoined.Add(0);
            for (int R = 1; R < Floor.Rooms.Count; R++)
            {
                ListApart.Add(R);
            }

            while (ListApart.Count > 0)
            {
                int NearestJoined = 0;
                int NearestApart = 0;
                int ShortestLength = int.MaxValue;
                foreach (int JoinedId in ListJoined)
                {
                    foreach (int ApartId in ListApart)
                    {
                        int Length = GetWalkLength(Floor.Rooms[JoinedId].Center, Floor.Rooms[ApartId].Center) + Dice.Next(5);
                        if (Length < ShortestLength)
                        {
                            ShortestLength = Length;
                            NearestJoined = JoinedId;
                            NearestApart = ApartId;
                        }
                    }
                }

                ListApart.Remove(NearestApart);
                ListJoined.Add(NearestApart);
                ListJoined.Sort();
                SetPair.Add(GetPairKey(NearestJoined, NearestApart));
                int Width = HallWidth;
                if (Dice.Next(NarrowHallEvery) == 0)
                {
                    Width = NarrowHallWidth;
                }

                AddHall(Floor, Architect, NearestJoined, NearestApart, Width, false, Dice);
            }

            int ShortcutCount = Math.Max(1, Floor.Rooms.Count / RoomsPerShortcut);
            for (int R = 0; R < Floor.Rooms.Count * 4 && ShortcutCount > 0; R++)
            {
                int FirstId = Dice.Next(Floor.Rooms.Count);
                int SecondId = Dice.Next(Floor.Rooms.Count);
                if (FirstId != SecondId && SetPair.Add(GetPairKey(FirstId, SecondId)))
                {
                    AddHall(Floor, Architect, FirstId, SecondId, HallWidth, true, Dice);
                    ShortcutCount--;
                }
            }
        }

        static void AddHall(DungeonFloor Floor, DungeonArchitect Architect, int FirstId, int SecondId, int Width, bool IsShortcut, Random Dice)
        {
            DungeonLink Hall = new DungeonLink();
            Hall.A = FirstId;
            Hall.B = SecondId;
            Hall.Width = Width;
            Hall.Shortcut = IsShortcut;
            Floor.Connections.Add(Hall);
            Architect.DigHall(Floor, Hall, Dice);
        }

        static int GetPairKey(int FirstId, int SecondId)
        {
            return Math.Min(FirstId, SecondId) * 64 + Math.Max(FirstId, SecondId);
        }

        // A group never arrives in a room drawn by hand, and the first room is not one.
        static int GetNearestRoomId(DungeonFloor Floor, Point Cell)
        {
            int NearestId = 0;
            for (int R = 1; R < Floor.Rooms.Count; R++)
            {
                if (!Floor.RoomDetails[R].IsDrawn && GetWalkLength(Cell, Floor.Rooms[R].Center) < GetWalkLength(Cell, Floor.Rooms[NearestId].Center))
                {
                    NearestId = R;
                }
            }

            return NearestId;
        }

        public static void RaiseWalls(DungeonFloor Floor)
        {
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                if (!FloorCell.Walkable())
                {
                    continue;
                }

                foreach (Point Side in ArraySide)
                {
                    DungeonCell NearCell = Floor.At(FloorCell.X + Side.X, FloorCell.Y + Side.Y);
                    if (NearCell != null && NearCell.Role == DungeonRole.Empty)
                    {
                        NearCell.Role = DungeonRole.Wall;
                    }
                }
            }
        }

        // The room drawn for the chief of the dungeon, or the last one that is large enough. -1 when the drawn one is too near the entry.
        static int GetLairId(DungeonFloor Floor, int FirstChoice)
        {
            int[] ArrayDistance = Distances(Floor);
            int LongestDistance = 0;
            foreach (int Distance in ArrayDistance)
            {
                LongestDistance = Math.Max(LongestDistance, Distance);
            }

            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                if (!Floor.RoomDetails[R].IsDrawn || Floor.RoomDetails[R].Purpose != DungeonPurpose.Lair)
                {
                    continue;
                }

                if (GetLongestWalk(Floor, R, ArrayDistance) * 2 < LongestDistance)
                {
                    return -1;
                }

                return R;
            }

            int LastRoomId = GetLastRoomId(Floor, FirstChoice, SmallestLair);
            if (LastRoomId < 0)
            {
                LastRoomId = GetLastRoomId(Floor, FirstChoice, 0);
            }

            return LastRoomId;
        }

        static int GetLongestWalk(DungeonFloor Floor, int RoomId, int[] ArrayDistance)
        {
            int LongestWalk = 0;
            foreach (DungeonCell RoomCell in Floor.Cells)
            {
                if (RoomCell.RoomId == RoomId)
                {
                    LongestWalk = Math.Max(LongestWalk, ArrayDistance[RoomCell.Y * Floor.Width + RoomCell.X]);
                }
            }

            return LongestWalk;
        }

        // The room whose middle is the longest walk from the entry, among the ones from the first choice on that are this large and that people can still walk through with a flight of
        // stairs in the middle. Those drawn by hand are what they are for.
        static int GetLastRoomId(DungeonFloor Floor, int FirstChoice, int SmallestArea)
        {
            int[] ArrayDistance = Distances(Floor);
            bool HasWalledRoom = Floor.RoomDetails.Exists(DugRoom => DugRoom.IsWalled);
            int LastRoomId = -1;
            int LongestDistance = -1;
            for (int R = FirstChoice; R < Floor.Rooms.Count; R++)
            {
                Point Center = Floor.Rooms[R].Center;
                int Distance = ArrayDistance[Center.Y * Floor.Width + Center.X];
                bool IsEntry = Center.X == Floor.UpX && Center.Y == Floor.UpY;
                bool IsLargeEnough = !Floor.RoomDetails[R].IsDrawn && GetArea(Floor, R) >= SmallestArea;
                bool IsClosed = Floor.RoomDetails[R].IsWalled || !HasWalledRoom;
                if (Distance > LongestDistance && !IsEntry && IsLargeEnough && IsClosed && IsWalkedAround(Floor, Center))
                {
                    LongestDistance = Distance;
                    LastRoomId = R;
                }
            }

            return LastRoomId;
        }

        // Whether people go from any open side of the cell to any other through the corners around it.
        static bool IsWalkedAround(DungeonFloor Floor, Point Center)
        {
            int OpenSideCount = 0;
            int CornerWayCount = 0;
            for (int S = 0; S < ArraySide.Length; S++)
            {
                Point SideCell = Center + ArraySide[S];
                Point NextSide = ArraySide[(S + 1) % ArraySide.Length];
                Point CornerCell = SideCell + NextSide;
                Point NextCell = Center + NextSide;
                if (Floor.IsSolid(SideCell.X, SideCell.Y))
                {
                    continue;
                }

                OpenSideCount++;
                if (!Floor.IsSolid(NextCell.X, NextCell.Y) && !Floor.IsSolid(CornerCell.X, CornerCell.Y))
                {
                    CornerWayCount++;
                }
            }

            return OpenSideCount - CornerWayCount <= 1;
        }

        static void DigExit(DungeonFloor Floor, int RoomId)
        {
            Floor.DownX = Floor.Rooms[RoomId].Center.X;
            Floor.DownY = Floor.Rooms[RoomId].Center.Y;
            DungeonCell ExitCell = Floor.At(Floor.DownX, Floor.DownY);
            ExitCell.Role = DungeonRole.StairDown;
            ExitCell.Reserved = true;
        }

        // The largest room of each part is guarded and the smallest one holds a treasure, unless one was drawn for that.
        static void AssignPurposes(DungeonFloor Floor, DungeonPart Part, int LastRoomId)
        {
            List<int> ListRoomId = new List<int>();
            bool HasDrawnGuard = false;
            bool HasDrawnTreasure = false;
            for (int R = Part.FirstRoomId; R < Part.FirstRoomId + Part.GetRoomCount(); R++)
            {
                DungeonRoom Room = Floor.RoomDetails[R];
                if (Room.IsDrawn)
                {
                    HasDrawnGuard = HasDrawnGuard || Room.Purpose == DungeonPurpose.Guard;
                    HasDrawnTreasure = HasDrawnTreasure || Room.Purpose == DungeonPurpose.Treasure;
                }
                else if (Room.Purpose != DungeonPurpose.Entrance && R != LastRoomId)
                {
                    ListRoomId.Add(R);
                }
            }

            ListRoomId.Sort((FirstId, SecondId) => CompareRooms(Floor, FirstId, SecondId));
            if (ListRoomId.Count > 0 && !HasDrawnGuard)
            {
                Floor.RoomDetails[ListRoomId[0]].Purpose = DungeonPurpose.Guard;
            }

            if (ListRoomId.Count > 1 && !HasDrawnTreasure)
            {
                Floor.RoomDetails[ListRoomId[ListRoomId.Count - 1]].Purpose = DungeonPurpose.Treasure;
            }

            if (ListRoomId.Count >= RoomsForSecondGuard)
            {
                Floor.RoomDetails[ListRoomId[1]].Purpose = DungeonPurpose.Guard;
            }
        }

        // The largest first, and those with walls around them after all the others: they are kept for what is worth it.
        static int CompareRooms(DungeonFloor Floor, int FirstId, int SecondId)
        {
            int Order = Floor.RoomDetails[FirstId].IsWalled.CompareTo(Floor.RoomDetails[SecondId].IsWalled);
            if (Order == 0)
            {
                Order = GetArea(Floor, SecondId).CompareTo(GetArea(Floor, FirstId));
            }

            return Order;
        }

        static bool HasRoomFor(DungeonFloor Floor, DungeonPurpose Purpose)
        {
            foreach (DungeonRoom DugRoom in Floor.RoomDetails)
            {
                if (DugRoom.Purpose == Purpose)
                {
                    return true;
                }
            }

            return false;
        }

        static int GetArea(DungeonFloor Floor, int RoomId)
        {
            return Floor.Rooms[RoomId].Width * Floor.Rooms[RoomId].Height;
        }

        // Where a hall one cell wide touches a room whose theme has doorways.
        public static void OpenDoorways(DungeonFloor Floor)
        {
            foreach (DungeonCell HallCell in Floor.Cells)
            {
                if (HallCell.Role != DungeonRole.Floor || HallCell.RoomId >= 0)
                {
                    continue;
                }

                bool IsBesideRoom = false;
                foreach (Point Side in ArraySide)
                {
                    DungeonCell NearCell = Floor.At(HallCell.X + Side.X, HallCell.Y + Side.Y);
                    IsBesideRoom = IsBesideRoom || (NearCell != null && NearCell.RoomId >= 0 && Floor.RoomDetails[NearCell.RoomId].Theme.Architect.HasDoorways);
                }

                bool IsOpenAcross = !Floor.IsSolid(HallCell.X - 1, HallCell.Y) && !Floor.IsSolid(HallCell.X + 1, HallCell.Y);
                bool IsOpenAlong = !Floor.IsSolid(HallCell.X, HallCell.Y - 1) && !Floor.IsSolid(HallCell.X, HallCell.Y + 1);
                bool IsClosedAcross = Floor.IsSolid(HallCell.X - 1, HallCell.Y) && Floor.IsSolid(HallCell.X + 1, HallCell.Y);
                bool IsClosedAlong = Floor.IsSolid(HallCell.X, HallCell.Y - 1) && Floor.IsSolid(HallCell.X, HallCell.Y + 1);
                if (IsBesideRoom && ((IsOpenAcross && IsClosedAlong) || (IsOpenAlong && IsClosedAcross)))
                {
                    HallCell.Role = DungeonRole.Door;
                }
            }
        }

        // How many cells the walk from the entry to each cell crosses. -1 where no walk leads.
        public static int[] Distances(DungeonFloor Floor)
        {
            int[] ArrayDistance = new int[Floor.Cells.Length];
            Array.Fill(ArrayDistance, -1);
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            DungeonCell EntryCell = Floor.At(Floor.EntryX, Floor.EntryY);
            if (EntryCell == null || !EntryCell.Walkable())
            {
                return ArrayDistance;
            }

            ArrayDistance[EntryCell.Y * Floor.Width + EntryCell.X] = 0;
            ListReached.Enqueue(EntryCell);
            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (Point Side in ArraySide)
                {
                    DungeonCell NextCell = Floor.At(Reached.X + Side.X, Reached.Y + Side.Y);
                    if (DungeonFloor.CanCross(Reached, NextCell) && ArrayDistance[NextCell.Y * Floor.Width + NextCell.X] < 0)
                    {
                        ArrayDistance[NextCell.Y * Floor.Width + NextCell.X] = ArrayDistance[Reached.Y * Floor.Width + Reached.X] + 1;
                        ListReached.Enqueue(NextCell);
                    }
                }
            }

            return ArrayDistance;
        }

        // Whether people can walk to every open cell, up steps that lead somewhere, and rock closes the floor on every side.
        public static bool Validate(DungeonFloor Floor)
        {
            int[] ArrayDistance = Distances(Floor);
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                bool IsAtEdge = FloorCell.X < 1 || FloorCell.Y < 1 || FloorCell.X >= Floor.Width - 1 || FloorCell.Y >= Floor.Height - 1;
                if (FloorCell.Walkable() && (IsAtEdge || ArrayDistance[FloorCell.Y * Floor.Width + FloorCell.X] < 0))
                {
                    return false;
                }

                if (FloorCell.Role == DungeonRole.Step && !Floor.ClimbsSomewhere(FloorCell))
                {
                    return false;
                }
            }

            return true;
        }

        // How many cells a walk along the rows and columns crosses.
        public static int GetWalkLength(Point Start, Point End)
        {
            return Math.Abs(Start.X - End.X) + Math.Abs(Start.Y - End.Y);
        }
    }
}
