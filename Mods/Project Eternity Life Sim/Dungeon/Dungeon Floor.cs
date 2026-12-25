using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum DungeonRole { Empty, Floor, Wall, Door, StairUp, StairDown, Step, }

    public class DungeonCell
    {
        public int X;
        public int Y;
        public DungeonRole Role;
        public int Height;
        public string Model = "";
        public int North;
        public int East;
        public int South;
        public int West;
        public int ModuleId = -1;
        public int Rotation;
        public int RoomId = -1;
        public bool Reserved;

        public bool Walkable()
        {
            return Role == DungeonRole.Floor || Role == DungeonRole.Door || Role == DungeonRole.StairUp || Role == DungeonRole.StairDown || Role == DungeonRole.Step;
        }
    }

    public class DungeonTile
    {
        public string Model;
        public int North;
        public int East;
        public int South;
        public int West;
        public DungeonRole Role;

        public DungeonTile(string Model, int North, int East, int South, int West, DungeonRole Role)
        {
            this.Model = Model;
            this.North = North;
            this.East = East;
            this.South = South;
            this.West = West;
            this.Role = Role;
        }

        public bool Fits(DungeonCell Cell)
        {
            if (Cell == null)
            {
                return false;
            }

            if (Role != DungeonTiles.RoleOf(Cell))
            {
                return false;
            }

            return North == Cell.North && East == Cell.East && South == Cell.South && West == Cell.West;
        }
    }

    public static class DungeonTiles
    {
        public static readonly List<DungeonTile> All;

        static DungeonTiles()
        {
            All = Build();
        }


        public static bool Allows(DungeonCell Cell)
        {
            if (Cell == null)
            {
                return true;
            }

            if (Cell.Role == DungeonRole.Empty)
            {
                return string.IsNullOrEmpty(Cell.Model);
            }
        
        
            if (Cell.ModuleId >= 0)
            {
                return DungeonModules.Allows(Cell);
            }
        
            for (int A = 0; A < All.Count; A++)
            {
                DungeonTile Tile = All[A];
                if (Tile.Model == Cell.Model && Tile.Role == RoleOf(Cell))
                {
                    return true;
                }
            }
        
        
            return false;
        }

        public static DungeonRole RoleOf(DungeonCell Cell)
        {
            if (Cell.Role == DungeonRole.Door)
            {
                return DungeonRole.Door;
            }

            if (Cell.Role == DungeonRole.Step)
            {
                return DungeonRole.Step;
            }

            if (Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
            {
                return Cell.Role;
            }

            if (Cell.Role == DungeonRole.Wall)
            {
                return DungeonRole.Wall;
            }

            return DungeonRole.Floor;
        }

        static List<DungeonTile> Build()
        {
            List<DungeonTile> ListTiles = new List<DungeonTile>();
            ListTiles.Add(new DungeonTile("floor_tile_small", 0, 0, 0, 0, DungeonRole.Floor));
            ListTiles.Add(new DungeonTile("floor_dirt_small_A", 0, 0, 0, 0, DungeonRole.Floor));
            ListTiles.Add(new DungeonTile("floor_wood_small", 0, 0, 0, 0, DungeonRole.Floor));
            AddWall(ListTiles, "wall", 1, 1, 0, 1);
            AddWall(ListTiles, "wall_cracked", 1, 1, 0, 1);
            AddWall(ListTiles, "wall_corner", 1, 0, 0, 1);
            AddWall(ListTiles, "wall_endcap", 1, 1, 0, 1);
            AddWall(ListTiles, "wall_Tsplit", 1, 0, 0, 0);
            AddWall(ListTiles, "wall_crossing", 0, 0, 0, 0);
            AddFacing(ListTiles, "wall_doorway", 1, 1, 0, 1, DungeonRole.Door);
            ListTiles.Add(new DungeonTile("wall_doorway", 0, 0, 0, 0, DungeonRole.Door));
            ListTiles.Add(new DungeonTile("stairs", 0, 0, 0, 0, DungeonRole.StairUp));
            ListTiles.Add(new DungeonTile("stairs_walled", 0, 0, 0, 0, DungeonRole.StairUp));
            ListTiles.Add(new DungeonTile("stairs", 0, 0, 0, 0, DungeonRole.StairDown));
            ListTiles.Add(new DungeonTile("stairs_walled", 0, 0, 0, 0, DungeonRole.StairDown));
            ListTiles.Add(new DungeonTile("stairs_modular_center", 0, 0, 0, 0, DungeonRole.Step));
            return ListTiles;
        }

        static void AddWall(List<DungeonTile> Tiles, string Model, int North, int East, int South, int West)
        {
            AddFacing(Tiles, Model, North, East, South, West, DungeonRole.Wall);
        }

        static void AddFacing(List<DungeonTile> Tiles, string Model, int North, int East, int South, int West, DungeonRole Role)
        {
            int N = North;
            int E = East;
            int S = South;
            int W = West;
            for (int T = 0; T < 4; T++)
            {
                Tiles.Add(new DungeonTile(Model, N, E, S, W, Role));
                int NextN = W;
                int NextE = N;
                int NextS = E;
                int NextW = S;
                N = NextN;
                E = NextE;
                S = NextS;
                W = NextW;
            }
        }
    }

    public class DungeonFloor
    {
        internal Guid EntranceId;
        public int Index;
        public int Width;
        public int Height;
        public DungeonCell[] Cells;
        public int EntryX;
        public int EntryY;
        public int DownX = -1;
        public int DownY = -1;
        public int UpX = -1;
        public int UpY = -1;
        public bool EntryLeaves;
        public bool Populated;
        public int GenerationVersion;
        public int VisualSeed;
        public int WfcBacktracks;
        public int WfcPropagations;
        public readonly List<DungeonLink> Connections;
        public readonly List<DungeonRoom> RoomDetails;
        public readonly List<DungeonObject> Objects;
        public readonly List<Rectangle> Rooms;
        public readonly List<DungeonSpawn> Spawns;
        // What closes parts of the floor. Any key of the floor opens any of them, once.
        public readonly List<DungeonLock> ListLock;
        // The keys the visitors found here and did not use yet.
        public int KeyCount;
        public readonly List<DungeonFountain> ListFountain;
        // The cells of the rooms drawn by hand and the rock around them, which no hall goes through. Only for as long as the floor is dug.
        public readonly HashSet<DungeonCell> SetKeptCell;
        // Candle light for the finished layout, baked on the GPU the first time the floor is shown. It is rebuilt from the cells, so it is not saved.
        public DungeonLightBake LightBake;

        public DungeonFloor()
        {
            Connections = new List<DungeonLink>();
            RoomDetails = new List<DungeonRoom>();
            Objects = new List<DungeonObject>();
            Rooms = new List<Rectangle>();
            Spawns = new List<DungeonSpawn>();
            ListLock = new List<DungeonLock>();
            ListFountain = new List<DungeonFountain>();
            SetKeptCell = new HashSet<DungeonCell>();
        }


        public DungeonCell At(int X, int Y)
        {
            if (X < 0 || Y < 0 || X >= Width || Y >= Height || Cells == null)
            {
                return null;
            }

            return Cells[Y * Width + X];
        }

        public bool IsSolid(int X, int Y)
        {
            DungeonCell Cell = At(X, Y);
            return Cell == null || !Cell.Walkable();
        }

        // Whether a closed gate stands between the two points, in the floor's units.
        public bool IsBarred(Vector2 From, Vector2 To)
        {
            foreach (DungeonLock FloorLock in ListLock)
            {
                if (FloorLock.Bars(From, To))
                {
                    return true;
                }
            }

            return false;
        }

        // Whoever comes up the stairs behind closed gates opens them from there.
        public void OpenAround(DungeonCell StairCell)
        {
            HashSet<DungeonCell> SetReached = new DungeonGateFinder(this).GetReachedCells(StairCell);
            if (SetReached.Contains(At(UpX, UpY)))
            {
                return;
            }

            DungeonGateFinder Finder = new DungeonGateFinder(this);
            foreach (DungeonLock FloorLock in ListLock)
            {
                FloorLock.IsOpen = FloorLock.IsOpen || SetReached.Contains(Finder.GetCellBehind(FloorLock.ListGate[0]));
            }
        }

        public bool HasFountain(DungeonCell RoomCell)
        {
            foreach (DungeonFountain FloorFountain in ListFountain)
            {
                if (FloorFountain.X == RoomCell.X && FloorFountain.Y == RoomCell.Y)
                {
                    return true;
                }
            }

            return false;
        }

        // Whether a gate stands on the edge of the cell, open or closed.
        public bool HasGate(DungeonCell HallCell)
        {
            foreach (DungeonLock FloorLock in ListLock)
            {
                foreach (DungeonGate LockedGate in FloorLock.ListGate)
                {
                    if (LockedGate.Holds(new Point(HallCell.X, HallCell.Y)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public DungeonRoomKind GetRoomKind(int RoomId)
        {
            return RoomDetails[RoomId].Kind;
        }

        // Gives the rooms without a kind one that suits their use.
        public void ChooseRoomKinds()
        {
            // A hash of the rooms' own.
            const int KindShift = 3001;
            for (int R = 0; R < RoomDetails.Count; R++)
            {
                if (RoomDetails[R].Kind == null)
                {
                    RoomDetails[R].Kind = RoomDetails[R].Theme.ChooseShapelessRoomKind(RoomDetails[R].Purpose, Index + 1, VisualHash(R, KindShift));
                }
            }
        }

        // Picks the decoration of a cell. Drawing and baking read the same value, so the candles they place agree.
        public int VisualHash(int X, int Y)
        {
            unchecked
            {
                int N = X * 374761393 + Y * 668265263 + Index * 1442695041 + VisualSeed;
                N = (N ^ (N >> 13)) * 1274126177;
                return N & int.MaxValue;
            }
        }

        public bool Reaches(int X0, int Y0, int X1, int Y1)
        {
            DungeonCell Start = At(X0, Y0);
            DungeonCell Goal = At(X1, Y1);
            if (Start == null || Goal == null || !Start.Walkable() || !Goal.Walkable())
            {
                return false;
            }

            bool[] ArraySeen = new bool[Width * Height];
            int[] ArrayQueueX = new int[Width * Height];
            int[] ArrayQueueY = new int[Width * Height];
            int Head = 0;
            int Tail = 0;
            ArrayQueueX[Tail] = X0;
            ArrayQueueY[Tail] = Y0;
            Tail++;
            ArraySeen[Y0 * Width + X0] = true;
            int[] ArrayDX = new int[] { 1, -1, 0, 0 };
            int[] ArrayDY = new int[] { 0, 0, 1, -1 };
            while (Head < Tail)
            {
                int X = ArrayQueueX[Head];
                int Y = ArrayQueueY[Head];
                Head++;
                if (X == X1 && Y == Y1)
                {
                    return true;
                }

                DungeonCell Here = At(X, Y);
                for (int D = 0; D < 4; D++)
                {
                    int NX = X + ArrayDX[D];
                    int NY = Y + ArrayDY[D];
                    if (NX < 0 || NY < 0 || NX >= Width || NY >= Height || ArraySeen[NY * Width + NX])
                    {
                        continue;
                    }

                    DungeonCell Next = At(NX, NY);
                    if (!CanCross(Here, Next))
                    {
                        continue;
                    }

                    ArraySeen[NY * Width + NX] = true;
                    ArrayQueueX[Tail] = NX;
                    ArrayQueueY[Tail] = NY;
                    Tail++;
                }
            }

            return false;
        }

        public static bool CanCross(DungeonCell From, DungeonCell To)
        {
            if (From == null || To == null || !From.Walkable() || !To.Walkable())
            {
                return false;
            }

            int Rise = From.Height - To.Height;
            if (Rise < 0)
            {
                Rise = -Rise;
            }

            if (Rise == 0)
            {
                return true;
            }

            return Rise == 1 && (From.Role == DungeonRole.Step || To.Role == DungeonRole.Step);
        }
    }

    public static class LegacyDungeonGenerator
    {
        public static DungeonFloor Build(int Seed, int Index, int Count, int Width, int Height, int LinkX, int LinkY)
        {
            if (Width < 16)
            {
                Width = 16;
            }

            if (Height < 16)
            {
                Height = 16;
            }

            DungeonFloor Floor = new DungeonFloor();
            Floor.Index = Index;
            Floor.Width = Width;
            Floor.Height = Height;
            Floor.Cells = new DungeonCell[Width * Height];
            for (int Y = 0; Y < Height; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    DungeonCell Cell = new DungeonCell();
                    Cell.X = X;
                    Cell.Y = Y;
                    Floor.Cells[Y * Width + X] = Cell;
                }
            }

            Random Rng = new Random(Seed + Index * 97);
            List<Room> ListRooms = PlaceRooms(Rng, Width, Height);
            for (int R = 0; R < ListRooms.Count; R++)
            {
                Fill(Floor, ListRooms[R]);
                DungeonRoom Room = new DungeonRoom();
                Room.Bounds = new Rectangle(ListRooms[R].X, ListRooms[R].Y, ListRooms[R].W, ListRooms[R].H);
                Floor.Rooms.Add(Room.Bounds);
                Floor.RoomDetails.Add(Room);
            }

            for (int R = 1; R < ListRooms.Count; R++)
            {
                int SelectedWidth;

                if (R == 1 || R == 3)
                {
                    SelectedWidth = 2;
                }
                else
                {
                    SelectedWidth = 1;
                }

                Connect(Floor, ListRooms[R - 1], ListRooms[R], Rng, SelectedWidth);
            }
            Connect(Floor, ListRooms[ListRooms.Count - 1], ListRooms[0], Rng, 1);
            Cover(Floor, ListRooms);

            if (Index == 0)
            {
                Floor.EntryX = CenterX(ListRooms[0]);
                Floor.EntryY = CenterY(ListRooms[0]);
                Floor.At(Floor.EntryX, Floor.EntryY).Role = DungeonRole.StairUp;
                Floor.UpX = Floor.EntryX;
                Floor.UpY = Floor.EntryY;
                Floor.EntryLeaves = true;
            }
            else
            {
                int X = LinkX;
                int Y = LinkY;
                if (Floor.At(X, Y) == null)
                {
                    X = CenterX(ListRooms[0]);
                    Y = CenterY(ListRooms[0]);
                }

                for (int L = Math.Max(1, Y - 2); L <= Math.Min(Height - 2, Y + 2); L++)
                {
                    for (int I = Math.Max(1, X - 2); I <= Math.Min(Width - 2, X + 2); I++)
                    {
                        Stamp(Floor, I, L);
                    }
                }

                Hall(Floor, CenterX(ListRooms[0]), CenterY(ListRooms[0]), X, Y);
                DungeonCell Up = Floor.At(X, Y);
                Up.Role = DungeonRole.StairUp;
                Up.Height = 0;
                Floor.UpX = X;
                Floor.UpY = Y;
                Floor.EntryX = X;
                Floor.EntryY = Y;
            }

            if (Index < Count - 1)
            {
                Room Last = ListRooms[0];
                int Farthest = -1;
                foreach (Room ActiveRoom in ListRooms)
                {
                    int Distance = Math.Abs(CenterX(ActiveRoom) - Floor.EntryX) + Math.Abs(CenterY(ActiveRoom) - Floor.EntryY);
                    if (Distance > Farthest)
                    {
                        Farthest = Distance;
                        Last = ActiveRoom;
                    }
                }
                int X = CenterX(Last);
                int Y = CenterY(Last);
                if (X == Floor.UpX && Y == Floor.UpY)
                {
                    X = Last.X + 1;
                    Y = Last.Y + 1;
                }

                DungeonCell Down = Floor.At(X, Y);
                if (Down != null)
                {
                    Down.Role = DungeonRole.StairDown;
                    Down.Height = 0;
                    Floor.DownX = X;
                    Floor.DownY = Y;
                }
            }

            Raise(Floor, ListRooms);
            if (Floor.DownX >= 0 && !Floor.Reaches(Floor.EntryX, Floor.EntryY, Floor.DownX, Floor.DownY))
            {
                Flatten(Floor);
                Hall(Floor, Floor.EntryX, Floor.EntryY, Floor.DownX, Floor.DownY);
                Floor.At(Floor.EntryX, Floor.EntryY).Role = DungeonRole.StairUp;
                Floor.At(Floor.DownX, Floor.DownY).Role = DungeonRole.StairDown;
            }

            Ring(Floor);
            MarkDoors(Floor, ListRooms);
            Collapse(Floor, Rng);
            return Floor;
        }

        static void Raise(DungeonFloor Floor, List<Room> Rooms)
        {
            if (Rooms.Count < 2)
            {
                return;
            }

            Room Room = Rooms[1];
            List<DungeonCell> ListDoors = new List<DungeonCell>();
            for (int Y = Room.Y; Y < Room.Y + Room.H; Y++)
            {
                for (int X = Room.X; X < Room.X + Room.W; X++)
                {
                    DungeonCell Cell = Floor.At(X, Y);
                    if (Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
                    {
                        return;
                    }

                    if (!Cell.Walkable())
                    {
                        continue;
                    }

                    if (OutsideWalk(Floor, Room, X, Y))
                    {
                        ListDoors.Add(Cell);
                    }
                }
            }

            if (ListDoors.Count == 0)
            {
                return;
            }

            foreach (DungeonCell ActiveDoor in ListDoors)
            {
                ActiveDoor.Role = DungeonRole.Step;
                ActiveDoor.Height = 0;
            }
            for (int Y = Room.Y; Y < Room.Y + Room.H; Y++)
            {
                for (int X = Room.X; X < Room.X + Room.W; X++)
                {
                    DungeonCell Cell = Floor.At(X, Y);
                    if (Cell == null || Cell.Role == DungeonRole.Step || !Cell.Walkable() || Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
                    {
                        continue;
                    }

                    Cell.Height = 1;
                }
            }
        }

        static bool OutsideWalk(DungeonFloor Floor, Room Room, int X, int Y)
        {
            int[] ArrayDX = new int[] { 1, -1, 0, 0 };
            int[] ArrayDY = new int[] { 0, 0, 1, -1 };
            for (int D = 0; D < 4; D++)
            {
                int NX = X + ArrayDX[D];
                int NY = Y + ArrayDY[D];
                if (NX >= Room.X && NY >= Room.Y && NX < Room.X + Room.W && NY < Room.Y + Room.H)
                {
                    continue;
                }

                DungeonCell Next = Floor.At(NX, NY);
                if (Next != null && Next.Walkable() && Next.Height == 0)
                {
                    return true;
                }
            }

            return false;
        }

        static void Flatten(DungeonFloor Floor)
        {
            for (int C = 0; C < Floor.Cells.Length; C++)
            {
                DungeonCell Cell = Floor.Cells[C];
                if (Cell.Role == DungeonRole.Step)
                {
                    Cell.Role = DungeonRole.Floor;
                }

                Cell.Height = 0;
            }
        }

        static void Ring(DungeonFloor Floor)
        {
            List<DungeonCell> ListEdge = new List<DungeonCell>();
            for (int C = 0; C < Floor.Cells.Length; C++)
            {
                DungeonCell Cell = Floor.Cells[C];
                if (Cell.Role != DungeonRole.Empty || !TouchesWalk(Floor, Cell.X, Cell.Y))
                {
                    continue;
                }

                ListEdge.Add(Cell);
            }

            for (int E = 0; E < ListEdge.Count; E++)
            {
                ListEdge[E].Role = DungeonRole.Wall;
            }
        }

        static bool TouchesWalk(DungeonFloor Floor, int X, int Y)
        {
            DungeonCell East = Floor.At(X + 1, Y);
            DungeonCell West = Floor.At(X - 1, Y);
            DungeonCell South = Floor.At(X, Y + 1);
            DungeonCell North = Floor.At(X, Y - 1);
            return (East != null && East.Walkable()) || (West != null && West.Walkable()) || (South != null && South.Walkable()) || (North != null && North.Walkable());
        }

        static void MarkDoors(DungeonFloor Floor, List<Room> Rooms)
        {
            for (int C = 0; C < Floor.Cells.Length; C++)
            {
                DungeonCell Cell = Floor.Cells[C];
                if (Cell.Role != DungeonRole.Floor || Cell.Height != 0)
                {
                    continue;
                }

                DungeonCell East = Floor.At(Cell.X + 1, Cell.Y);
                DungeonCell West = Floor.At(Cell.X - 1, Cell.Y);
                DungeonCell South = Floor.At(Cell.X, Cell.Y + 1);
                DungeonCell North = Floor.At(Cell.X, Cell.Y - 1);
                bool OpenEast = East != null && East.Walkable();
                bool OpenWest = West != null && West.Walkable();
                bool OpenSouth = South != null && South.Walkable();
                bool OpenNorth = North != null && North.Walkable();
                bool Corridor = (OpenEast && OpenWest && !OpenNorth && !OpenSouth) || (OpenNorth && OpenSouth && !OpenEast && !OpenWest);
                bool Entrance = false;
                foreach (Room ActiveRoom in Rooms)
                {
                    bool AlongX = Cell.X >= ActiveRoom.X && Cell.X < ActiveRoom.X + ActiveRoom.W;
                    bool AlongY = Cell.Y >= ActiveRoom.Y && Cell.Y < ActiveRoom.Y + ActiveRoom.H;
                    if (AlongX && (Cell.Y == ActiveRoom.Y - 1 || Cell.Y == ActiveRoom.Y + ActiveRoom.H) || AlongY && (Cell.X == ActiveRoom.X - 1 || Cell.X == ActiveRoom.X + ActiveRoom.W))
                    {
                        Entrance = true;
                        break;
                    }
                }

                if (Entrance && Corridor)
                {
                    Cell.Role = DungeonRole.Door;
                }
            }
        }

        static void Collapse(DungeonFloor Floor, Random Rng)
        {
            List<DungeonTile>[] ArrayOptions = new List<DungeonTile>[Floor.Cells.Length];
            for (int C = 0; C < Floor.Cells.Length; C++)
            {
                DungeonCell Cell = Floor.Cells[C];
                if (Cell.Role == DungeonRole.Empty)
                {
                    continue;
                }

                Sockets(Floor, Cell);
                ArrayOptions[C] = Fit(Cell);
            }

            int Guard = 0;
            while (Guard < Floor.Cells.Length * 4)
            {
                Guard++;
                int Best = -1;
                int BestCount = int.MaxValue;
                for (int O = 0; O < ArrayOptions.Length; O++)
                {
                    if (ArrayOptions[O] == null || ArrayOptions[O].Count <= 1 || ArrayOptions[O].Count >= BestCount)
                    {
                        continue;
                    }

                    Best = O;
                    BestCount = ArrayOptions[O].Count;
                }

                if (Best < 0)
                {
                    break;
                }

                List<DungeonTile> ListBag = ArrayOptions[Best];
                DungeonTile Pick = ListBag[Rng.Next(ListBag.Count)];
                ListBag.Clear();
                ListBag.Add(Pick);
            }

            for (int C = 0; C < Floor.Cells.Length; C++)
            {
                if (ArrayOptions[C] == null || ArrayOptions[C].Count == 0)
                {
                    continue;
                }

                Floor.Cells[C].Model = ArrayOptions[C][0].Model;
            }
        }

        static void Sockets(DungeonFloor Floor, DungeonCell Cell)
        {
            Cell.North = Socket(Floor, Cell, 0, -1);
            Cell.East = Socket(Floor, Cell, 1, 0);
            Cell.South = Socket(Floor, Cell, 0, 1);
            Cell.West = Socket(Floor, Cell, -1, 0);
        }

        static int Socket(DungeonFloor Floor, DungeonCell Cell, int DX, int DY)
        {
            DungeonCell Other = Floor.At(Cell.X + DX, Cell.Y + DY);
            if (Other == null || Other.Role == DungeonRole.Empty)
            {
                if (Cell.Walkable())
                {
                    return 0;
                }
                else
                {
                    return 1;
                }
            }

            if (Cell.Walkable() && Other.Walkable())
            {
                return 0;
            }

            if (!Cell.Walkable() && !Other.Walkable())
            {
                return 1;
            }

            return 0;
        }

        static List<DungeonTile> Fit(DungeonCell Cell)
        {
            List<DungeonTile> ListFound = new List<DungeonTile>();
            for (int A = 0; A < DungeonTiles.All.Count; A++)
            {
                DungeonTile Tile = DungeonTiles.All[A];
                if (Tile.Fits(Cell))
                {
                    ListFound.Add(Tile);
                }
            }

            if (ListFound.Count == 0)
            {
                ListFound.Add(new DungeonTile(Fallback(Cell.Role), Cell.North, Cell.East, Cell.South, Cell.West, Cell.Role));
            }

            return ListFound;
        }

        static string Fallback(DungeonRole Role)
        {
            if (Role == DungeonRole.Wall)
            {
                return "wall";
            }

            if (Role == DungeonRole.Door)
            {
                return "wall_doorway";
            }

            if (Role == DungeonRole.Step)
            {
                return "stairs_modular_center";
            }

            if (Role == DungeonRole.StairUp || Role == DungeonRole.StairDown)
            {
                return "stairs";
            }

            return "floor_tile_small";
        }

        static List<Room> PlaceRooms(Random Rng, int Width, int Height)
        {
            List<Room> ListRooms = new List<Room>();
            int SplitX = Width / 2 + Rng.Next(-1, 2);
            int SplitY = Height / 2 + Rng.Next(-1, 2);
            AddRoom(ListRooms, Rng, 2, 2, SplitX - 1, SplitY - 1, false);
            AddRoom(ListRooms, Rng, SplitX + 1, 2, Width - 2, SplitY - 1, true);
            AddRoom(ListRooms, Rng, SplitX + 1, SplitY + 1, Width - 2, Height - 2, true);
            AddRoom(ListRooms, Rng, 2, SplitY + 1, SplitX - 1, Height - 2, false);

            return ListRooms;
        }

        static void AddRoom(List<Room> Rooms, Random Rng, int Left, int Top, int Right, int Bottom, bool Encounter)
        {
            int AvailableW = Right - Left;
            int AvailableH = Bottom - Top;
            int RoomWidth;

            if (Encounter)
            {
                RoomWidth = 10 + Rng.Next(3);
            }
            else
            {
                RoomWidth = 6 + Rng.Next(3);
            }

            int W = Math.Min(AvailableW, RoomWidth);
            int RoomHeight;

            if (Encounter)
            {
                RoomHeight = 10 + Rng.Next(3);
            }
            else
            {
                RoomHeight = 6 + Rng.Next(3);
            }

            int H = Math.Min(AvailableH, RoomHeight);
            Rooms.Add(new Room
            {
                X = Left + Rng.Next(AvailableW - W + 1),
                Y = Top + Rng.Next(AvailableH - H + 1),
                W = W,
                H = H,
            });
        }

        static void Connect(DungeonFloor Floor, Room From, Room To, Random Rng, int Width)
        {
            int X0 = CenterX(From);
            int Y0 = CenterY(From);
            int X1 = CenterX(To);
            int Y1 = CenterY(To);
            bool HorizontalFirst = Rng.Next(2) == 0;
            for (int L = 0; L < Width; L++)
            {
                if (HorizontalFirst)
                {
                    Hall(Floor, X0, Y0 + L, X1, Y0 + L);
                    Hall(Floor, X1 + L, Y0, X1 + L, Y1);
                }
                else
                {
                    Hall(Floor, X0 + L, Y0, X0 + L, Y1);
                    Hall(Floor, X0, Y1 + L, X1, Y1 + L);
                }
            }
        }

        static void Cover(DungeonFloor Floor, List<Room> Rooms)
        {
            foreach (Room ActiveRoom in Rooms)
            {
                if (ActiveRoom.W < 9 || ActiveRoom.H < 9)
                {
                    continue;
                }

                Floor.At(ActiveRoom.X + 2, ActiveRoom.Y + 2).Role = DungeonRole.Wall;
                Floor.At(ActiveRoom.X + ActiveRoom.W - 3, ActiveRoom.Y + ActiveRoom.H - 3).Role = DungeonRole.Wall;
            }
        }

        static void Fill(DungeonFloor Floor, Room Room)
        {
            for (int Y = Room.Y; Y < Room.Y + Room.H; Y++)
            {
                for (int X = Room.X; X < Room.X + Room.W; X++)
                {
                    DungeonCell Cell = Floor.At(X, Y);
                    if (Cell != null && Cell.Role == DungeonRole.Empty)
                    {
                        Cell.Role = DungeonRole.Floor;
                    }
                }
            }
        }

        static void Hall(DungeonFloor Floor, int X0, int Y0, int X1, int Y1)
        {
            int X = X0;
            int Y = Y0;
            Stamp(Floor, X, Y);
            while (X != X1)
            {
                int XAdjustment;

                if (X < X1)
                {
                    XAdjustment = 1;
                }
                else
                {
                    XAdjustment = -1;
                }

                X += XAdjustment;
                Stamp(Floor, X, Y);
            }

            while (Y != Y1)
            {
                int YAdjustment;

                if (Y < Y1)
                {
                    YAdjustment = 1;
                }
                else
                {
                    YAdjustment = -1;
                }

                Y += YAdjustment;
                Stamp(Floor, X, Y);
            }
        }

        static void Stamp(DungeonFloor Floor, int X, int Y)
        {
            DungeonCell Cell = Floor.At(X, Y);
            if (Cell == null)
            {
                return;
            }

            if (Cell.Role == DungeonRole.Empty || Cell.Role == DungeonRole.Wall)
            {
                Cell.Role = DungeonRole.Floor;
                Cell.Height = 0;
            }
        }

        static int CenterX(Room Room)
        {
            return Room.X + Room.W / 2;
        }

        static int CenterY(Room Room)
        {
            return Room.Y + Room.H / 2;
        }

        struct Room
        {
            public int X;
            public int Y;
            public int W;
            public int H;
        }
    }
}
