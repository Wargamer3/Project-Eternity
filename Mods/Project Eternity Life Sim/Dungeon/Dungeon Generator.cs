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
        // What the room is built like. It comes from the seed or the drawing of the run, so it is not saved with the floor.
        public DungeonTheme Theme;
        // The kind of tiles the room gets where a floor is drawn tile by tile.
        public int TileStyle;
        public int Elevation;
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
    }
    public static class DungeonGenerator
    {
        public const int Version = 3;
        public const int MaximumSize = 128;
        public const int MaximumAttempts = 8;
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

        public static DungeonFloor Build(int Seed, int Index, int Count, int Width, int Height, int LinkX, int LinkY)
        {
            if (Count < 1 || Index < 0 || Index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(Index));
            }

            if (Width > MaximumSize || Height > MaximumSize)
            {
                throw new ArgumentOutOfRangeException(nameof(Width), "Dungeon generation is bounded to 128 cells per side.");
            }

            DungeonTheme Theme = DungeonTheme.GetTheme(Seed);
            DungeonArchitect Architect = Theme.Architect;
            for (int A = 0; A < MaximumAttempts; A++)
            {
                int Key = unchecked(Seed * 73856093 ^ Index * 19349663 ^ A * 83492791);
                DungeonFloor Floor = CreateRock(Index, Math.Max(MinimumSize, Width), Math.Max(MinimumSize, Height), Key);
                bool[] ArrayPillarChoice = new bool[Floor.Cells.Length];
                DigFloor(Floor, Architect, new Point(LinkX, LinkY), ArrayPillarChoice, new Random(Key));
                DungeonWfc Solver = new DungeonWfc(Floor, Key ^ 0x297f2a, ArrayPillarChoice);
                if (Floor.Rooms.Count < FewestRooms || !Validate(Floor) || !Solver.Solve(Validate))
                {
                    continue;
                }

                int LastRoomId = GetLastRoomId(Floor, 0);
                if (Index == Count - 1 && GetLastRoomId(Floor, SmallestLair) >= 0)
                {
                    LastRoomId = GetLastRoomId(Floor, SmallestLair);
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

                AssignPurposes(Floor, LastRoomId);
                foreach (DungeonRoom DugRoom in Floor.RoomDetails)
                {
                    DugRoom.Theme = Theme;
                }

                OpenDoorways(Floor);
                foreach (DungeonCell FloorCell in Floor.Cells)
                {
                    if (FloorCell.ModuleId >= 0)
                    {
                        FloorCell.Model = DungeonModules.Model(FloorCell, FloorCell.ModuleId);
                    }
                }

                return Floor;
            }

            throw new InvalidOperationException("Dungeon generation exhausted its bounded WFC/validation retries.");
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

        static void DigFloor(DungeonFloor Floor, DungeonArchitect Architect, Point Link, bool[] ArrayPillarChoice, Random Dice)
        {
            Architect.DigRooms(Floor, Link, Dice);
            JoinRooms(Floor, Architect, Dice);

            Point Entry = Architect.DigEntry(Floor, Link, Dice);
            Floor.EntryX = Entry.X;
            Floor.EntryY = Entry.Y;
            Floor.UpX = Entry.X;
            Floor.UpY = Entry.Y;
            Floor.EntryLeaves = Floor.Index == 0;
            Floor.At(Entry.X, Entry.Y).Role = DungeonRole.StairUp;
            Floor.RoomDetails[GetNearestRoomId(Floor, Entry)].Purpose = DungeonPurpose.Entrance;

            Architect.AdornRooms(Floor, Entry, ArrayPillarChoice, Dice);
            RaiseWalls(Floor);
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

        static int GetNearestRoomId(DungeonFloor Floor, Point Cell)
        {
            int NearestId = 0;
            for (int R = 1; R < Floor.Rooms.Count; R++)
            {
                if (GetWalkLength(Cell, Floor.Rooms[R].Center) < GetWalkLength(Cell, Floor.Rooms[NearestId].Center))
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

        // The room whose middle is the longest walk from the entry, among the ones this large that people can still walk through with a flight of stairs in the middle.
        static int GetLastRoomId(DungeonFloor Floor, int SmallestArea)
        {
            int[] ArrayDistance = Distances(Floor);
            int LastRoomId = -1;
            int LongestDistance = -1;
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                Point Center = Floor.Rooms[R].Center;
                int Distance = ArrayDistance[Center.Y * Floor.Width + Center.X];
                bool IsEntry = Center.X == Floor.UpX && Center.Y == Floor.UpY;
                if (Distance > LongestDistance && !IsEntry && GetArea(Floor, R) >= SmallestArea && IsWalkedAround(Floor, Center))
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

        // The largest room is guarded and the smallest one holds a treasure.
        static void AssignPurposes(DungeonFloor Floor, int LastRoomId)
        {
            List<int> ListRoomId = new List<int>();
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                if (Floor.RoomDetails[R].Purpose != DungeonPurpose.Entrance && R != LastRoomId)
                {
                    ListRoomId.Add(R);
                }
            }

            ListRoomId.Sort((FirstId, SecondId) => GetArea(Floor, SecondId).CompareTo(GetArea(Floor, FirstId)));
            if (ListRoomId.Count > 0)
            {
                Floor.RoomDetails[ListRoomId[0]].Purpose = DungeonPurpose.Guard;
            }

            if (ListRoomId.Count > 1)
            {
                Floor.RoomDetails[ListRoomId[ListRoomId.Count - 1]].Purpose = DungeonPurpose.Treasure;
            }

            if (ListRoomId.Count >= RoomsForSecondGuard)
            {
                Floor.RoomDetails[ListRoomId[1]].Purpose = DungeonPurpose.Guard;
            }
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

                if (FloorCell.Role == DungeonRole.Step && !DungeonRun.StairAim(Floor, FloorCell, true, out _, out _, out _, out _))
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
