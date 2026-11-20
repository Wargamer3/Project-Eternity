using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum DungeonPurpose { Entrance, Guard, Treasure, Rescue, Rest, Shrine, Exit }
    public sealed class DungeonRoom
    {
        public Rectangle Bounds;
        public DungeonPurpose Purpose;
        public int Theme;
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
        public const int Version = 2;
        public const int MaximumSize = 128;
        public const int MaximumAttempts = 4;
        static readonly int[] DX, DY;

        static DungeonGenerator()
        {
            DX = new int[]
            {
                0,
                1,
                0,
                -1
            };
            DY = new int[]
            {
                -1,
                0,
                1,
                0
            };
        }

        public static DungeonFloor Build(int Seed, int Index, int Count, int Width, int Height, int LinkX, int LinkY)
        {
            if (Count < 1 || Index < 0 || Index >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(Index));
            }
        
            Width = Math.Max(16, Width);
            Height = Math.Max(16, Height);
            if (Width > MaximumSize || Height > MaximumSize)
            {
                throw new ArgumentOutOfRangeException(nameof(Width), "Dungeon generation is bounded to 128 cells per side.");
            }
        
            for (int I = 0; I < MaximumAttempts; I++)
            {
                int Key = unchecked(Seed * 73856093 ^ Index * 19349663 ^ I * 83492791);
                DungeonFloor Floor = Plan(new Random(Key), Key, Index, Count, Width, Height, LinkX, LinkY, out bool[] ArrayOptional);
                DungeonWfc Solver = new DungeonWfc(Floor, Key ^ 0x297f2a, ArrayOptional);
                if (!Solver.Solve(Validate))
                {
                    continue;
                }
        
                int[] ArrayDistance = Distances(Floor);
                int Farthest = -1, ChosenRoom = 0;
                for (int R = 0; R < Floor.Rooms.Count; R++)
                {
                    Rectangle Room = Floor.Rooms[R];
                    int X = Room.Center.X, Y = Room.Center.Y;
                    int D = ArrayDistance[Y * Width + X];
                    if (D > Farthest && (X != Floor.UpX || Y != Floor.UpY))
                    {
                        Farthest = D;
                        ChosenRoom = R;
                    }
                }
        
                if (Index < Count - 1)
                {
                    Rectangle Exit = Floor.Rooms[ChosenRoom];
                    Floor.DownX = Exit.Center.X;
                    Floor.DownY = Exit.Center.Y;
                    DungeonCell Cell = Floor.At(Floor.DownX, Floor.DownY);
                    Cell.Role = DungeonRole.StairDown;
                    Cell.Reserved = true;
                    Cell.Model = DungeonModules.Model(Cell, Cell.ModuleId);
                }
        
                if (Index < Count - 1)
                {
                    Floor.RoomDetails[ChosenRoom].Purpose = DungeonPurpose.Exit;
                }
                else
                {
                    Floor.RoomDetails[ChosenRoom].Purpose = DungeonPurpose.Treasure;
                }
                List<int> ListAvailable = new List<int>();
                for (int R = 0; R < Floor.Rooms.Count; R++)
                {
                    if (Floor.RoomDetails[R].Purpose != DungeonPurpose.Entrance && R != ChosenRoom)
                    {
                        ListAvailable.Add(R);
                    }
                }
        
                ListAvailable.Sort((A, B) => (Floor.Rooms[B].Width * Floor.Rooms[B].Height).CompareTo(Floor.Rooms[A].Width * Floor.Rooms[A].Height));
                if (ListAvailable.Count > 0)
                {
                    Floor.RoomDetails[ListAvailable[0]].Purpose = DungeonPurpose.Guard;
                }
        
                if (ListAvailable.Count > 1)
                {
                    Floor.RoomDetails[ListAvailable[ListAvailable.Count - 1]].Purpose = DungeonPurpose.Treasure;
                }
        
                if (ListAvailable.Count > 5)
                {
                    Floor.RoomDetails[ListAvailable[1]].Purpose = DungeonPurpose.Guard;
                }
        
                foreach (DungeonCell Cell in Floor.Cells)
                {
                    if (Cell.Role == DungeonRole.Floor && Cell.RoomId < 0)
                    {
                        DungeonCell EastCell = Floor.At(Cell.X + 1, Cell.Y);
                        DungeonCell WestCell = Floor.At(Cell.X - 1, Cell.Y);
                        DungeonCell NorthCell = Floor.At(Cell.X, Cell.Y - 1);
                        DungeonCell SouthCell = Floor.At(Cell.X, Cell.Y + 1);
                        bool E = EastCell != null && EastCell.Walkable();
                        bool W = WestCell != null && WestCell.Walkable();
                        bool N = NorthCell != null && NorthCell.Walkable();
                        bool S = SouthCell != null && SouthCell.Walkable();
                        bool EW = E && W;
                        bool NS = N && S;
                        bool AtRoom = false;
                        for (int D = 0; D < 4; D++)
                        {
                            DungeonCell AdjacentCell = Floor.At(Cell.X + DX[D], Cell.Y + DY[D]);
                            if (AdjacentCell != null && AdjacentCell.RoomId >= 0)
                            {
                                AtRoom = true;
                            }
                        }
        
                        if (AtRoom && (EW && !N && !S || NS && !E && !W))
                        {
                            Cell.Role = DungeonRole.Door;
                        }
                    }
        
                    if (Cell.ModuleId >= 0)
                    {
                        Cell.Model = DungeonModules.Model(Cell, Cell.ModuleId);
                    }
                }
        
                return Floor;
            }
        
            throw new InvalidOperationException("Dungeon generation exhausted its bounded WFC/validation retries.");
        }
        static DungeonFloor Plan(Random Random, int Key, int Index, int Count, int Width, int Height, int LinkX, int LinkY, out bool[] Optional)
        {
            DungeonFloor Floor = new DungeonFloor
            { Width = Width, Height = Height, Index = Index, GenerationVersion = Version, VisualSeed = Key, Cells = new DungeonCell[Width * Height] };
            for (int Y = 0; Y < Height; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    Floor.Cells[Y * Width + X] = new DungeonCell
                    { X = X, Y = Y };
                }
            }
        
            List<Rectangle> ListLeaves = new List<Rectangle>
            { new Rectangle(2, 2, Width - 4, Height - 4) };
            int Target = Math.Clamp(Width * Height / 256 + Random.Next(3, 6), 3, 32);
            while (ListLeaves.Count < Target)
            {
                int Best = -1, Area = 0;
                for (int I = 0; I < ListLeaves.Count; I++)
                {
                    if ((ListLeaves[I].Width >= 12 || ListLeaves[I].Height >= 12) && ListLeaves[I].Width * ListLeaves[I].Height > Area)
                    {
                        Best = I;
                        Area = ListLeaves[I].Width * ListLeaves[I].Height;
                    }
                }
        
                if (Best < 0)
                {
                    break;
                }
        
                Rectangle Leaf = ListLeaves[Best];
                ListLeaves.RemoveAt(Best);
                bool AlongX = Leaf.Width >= 12 && (Leaf.Height < 12 || Leaf.Width > Leaf.Height * 1.3f || Leaf.Width >= Leaf.Height / 1.3f && Random.Next(2) == 0);
                int Span;
                if (AlongX)
                {
                    Span = Leaf.Width;
                }
                else
                {
                    Span = Leaf.Height;
                }
                int Cut = Random.Next(6, Span - 5);
                Rectangle Selecteditem;

                if (AlongX)
                {
                    Selecteditem = new Rectangle(Leaf.X, Leaf.Y, Cut, Leaf.Height);
                }
                else
                {
                    Selecteditem = new Rectangle(Leaf.X, Leaf.Y, Leaf.Width, Cut);
                }

                ListLeaves.Add(Selecteditem);
                Rectangle Selecteditem2;

                if (AlongX)
                {
                    Selecteditem2 = new Rectangle(Leaf.X + Cut, Leaf.Y, Leaf.Width - Cut, Leaf.Height);
                }
                else
                {
                    Selecteditem2 = new Rectangle(Leaf.X, Leaf.Y + Cut, Leaf.Width, Leaf.Height - Cut);
                }

                ListLeaves.Add(Selecteditem2);
            }
        
            foreach (Rectangle Leaf in ListLeaves)
            {
                int W = Random.Next(4, Math.Min(13, Leaf.Width - 1));
                int H = Random.Next(4, Math.Min(13, Leaf.Height - 1));
                Rectangle Room = new Rectangle(Leaf.X + Random.Next(1, Leaf.Width - W), Leaf.Y + Random.Next(1, Leaf.Height - H), W, H);
                int Id = Floor.Rooms.Count;
                Floor.Rooms.Add(Room);
                Floor.RoomDetails.Add(new DungeonRoom { Bounds = Room, Purpose = (DungeonPurpose)Random.Next(1, 6), Theme = Random.Next(3) });
                for (int Y = Room.Top; Y < Room.Bottom; Y++)
                {
                    for (int X = Room.Left; X < Room.Right; X++)
                    {
                        Floor.At(X, Y).Role = DungeonRole.Floor;
                        Floor.At(X, Y).RoomId = Id;
                    }
                }
        
                Floor.At(Room.Center.X, Room.Center.Y).Reserved = true;
            }
        
            bool[] ArrayJoined = new bool[Floor.Rooms.Count];
            ArrayJoined[0] = true;
            HashSet<int> Edges = new HashSet<int>();
            for (int N = 1; N < Floor.Rooms.Count; N++)
            {
                int A = 0, B = 0, Best = int.MaxValue;
                for (int I = 0; I < ArrayJoined.Length; I++)
                {
                    if (ArrayJoined[I])
                    {
                        for (int J = 0; J < ArrayJoined.Length; J++)
                        {
                            if (!ArrayJoined[J])
                            {
                                int Cost = Manhattan(Floor.Rooms[I].Center, Floor.Rooms[J].Center) + Random.Next(5);
                                if (Cost < Best)
                                {
                                    Best = Cost;
                                    A = I;
                                    B = J;
                                }
                            }
                        }
                    }
                }
        
                ArrayJoined[B] = true;
                AddLink(Floor, A, B, Random, false);
                Edges.Add(Math.Min(A, B) * 64 + Math.Max(A, B));
            }
        
            int Extras = Math.Max(1, Floor.Rooms.Count / 4);
            for (int R = 0; R < Floor.Rooms.Count * 4 && Extras > 0; R++)
            {
                int A = Random.Next(Floor.Rooms.Count), B = Random.Next(Floor.Rooms.Count);
                if (A == B || !Edges.Add(Math.Min(A, B) * 64 + Math.Max(A, B)))
                {
                    continue;
                }
        
                AddLink(Floor, A, B, Random, true);
                Extras--;
            }
        
            Point Entry;
            if (Index == 0 || LinkX < 0 || LinkY < 0)
            {
                Entry = Floor.Rooms[0].Center;
            }
            else
            {
                Entry = new Point(LinkX, LinkY);
            }
            if (Entry.X < 1 || Entry.Y < 1 || Entry.X >= Width - 1 || Entry.Y >= Height - 1)
            {
                throw new ArgumentOutOfRangeException(nameof(LinkX));
            }
        
            if (Index > 0)
            {
                for (int Y = Math.Max(1, Entry.Y - 2); Y <= Math.Min(Height - 2, Entry.Y + 2); Y++)
                {
                    for (int X = Math.Max(1, Entry.X - 2); X <= Math.Min(Width - 2, Entry.X + 2); X++)
                    {
                        Carve(Floor, X, Y);
                    }
                }
        
                int Nearest = 0;
                for (int R = 1; R < Floor.Rooms.Count; R++)
                {
                    if (Manhattan(Entry, Floor.Rooms[R].Center) < Manhattan(Entry, Floor.Rooms[Nearest].Center))
                    {
                        Nearest = R;
                    }
                }
        
                Hall(Floor, Entry, Floor.Rooms[Nearest].Center, 2, Random.Next(2) == 0);
            }
        
            Floor.EntryX = Floor.UpX = Entry.X;
            Floor.EntryY = Floor.UpY = Entry.Y;
            Floor.EntryLeaves = Index == 0;
            Floor.At(Entry.X, Entry.Y).Role = DungeonRole.StairUp;
            int EntranceRoom = 0;
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                if (Manhattan(Entry, Floor.Rooms[R].Center) < Manhattan(Entry, Floor.Rooms[EntranceRoom].Center))
                {
                    EntranceRoom = R;
                }
            }
        
            Floor.RoomDetails[EntranceRoom].Purpose = DungeonPurpose.Entrance;
            Optional = new bool[Floor.Cells.Length];
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                Rectangle Room = Floor.Rooms[R];
                if (!Room.Contains(Entry) && Random.Next(3) == 0)
                {
                    RaiseRoom(Floor, R);
                }
        
                for (int Y = Room.Top + 1; Y < Room.Bottom - 1; Y++)
                {
                    for (int X = Room.Left + 1; X < Room.Right - 1; X++)
                    {
                        DungeonCell Cell = Floor.At(X, Y);
                        if (Cell.Reserved || Cell.Role != DungeonRole.Floor || Cell.Height != 0 || Manhattan(Entry, new Point(X, Y)) < 4)
                        {
                            continue;
                        }
        
                        // Optional pillars/alcoves are architectural WFC decisions. Never obstruct the reserved route graph.
                        if ((X == Room.Left + 1 || X == Room.Right - 2) && (Y == Room.Top + 1 || Y == Room.Bottom - 2))
                        {
                            Optional[Y * Width + X] = true;
                        }
                    }
                }
            }
        
            foreach (DungeonCell Cell in Floor.Cells)
            {
                if (Cell.Walkable())
                {
                    for (int D = 0; D < 4; D++)
                    {
                        DungeonCell Next = Floor.At(Cell.X + DX[D], Cell.Y + DY[D]);
                        if (Next != null && Next.Role == DungeonRole.Empty)
                        {
                            Next.Role = DungeonRole.Wall;
                        }
                    }
                }
            }
        
            return Floor;
        }
        static void AddLink(DungeonFloor Floor, int A, int B, Random Random, bool Shortcut)
        {
            int Width;
            if (Shortcut || Random.Next(4) != 0)
            {
                Width = 2;
            }
            else
            {
                Width = 1;
            }
            Floor.Connections.Add(new DungeonLink { A = A, B = B, Width = Width, Shortcut = Shortcut });
            Hall(Floor, Floor.Rooms[A].Center, Floor.Rooms[B].Center, Width, Random.Next(2) == 0);
        }
        static void Carve(DungeonFloor Floor, int X, int Y)
        {
            if (X < 1 || Y < 1 || X >= Floor.Width - 1 || Y >= Floor.Height - 1)
            {
                return;
            }
        
            DungeonCell Cell = Floor.At(X, Y);
            Cell.Role = DungeonRole.Floor;
            Cell.Reserved = true;
        }
        static void Hall(DungeonFloor Floor, Point A, Point B, int Width, bool Horizontal)
        {
            Point Bend;
            if (Horizontal)
            {
                Bend = new Point(B.X, A.Y);
            }
            else
            {
                Bend = new Point(A.X, B.Y);
            }
            Line(Floor, A, Bend, Width); Line(Floor, Bend, B, Width);
        }
        static void Line(DungeonFloor Floor, Point A, Point B, int Width)
        {
            int DX = Math.Sign(B.X - A.X), DY = Math.Sign(B.Y - A.Y);
            Point P = A;
            while (true)
            {
                for (int L = 0; L < Width; L++)
                {
                    int Lane2;

                    if (DY != 0)
                    {
                        Lane2 = L;
                    }
                    else
                    {
                        Lane2 = 0;
                    }

                    int Lane3;

                    if (DX != 0)
                    {
                        Lane3 = L;
                    }
                    else
                    {
                        Lane3 = 0;
                    }

                    Carve(Floor, P.X + (Lane2), P.Y + (Lane3));
                }
        
                if (P == B)
                {
                    break;
                }
        
                P.X += DX;
                P.Y += DY;
            }
        }
        static void RaiseRoom(DungeonFloor Floor, int Id)
        {
            Rectangle Room = Floor.Rooms[Id];
            List<DungeonCell> ListSteps = new List<DungeonCell>();
            for (int Y = Room.Top; Y < Room.Bottom; Y++)
            {
                for (int X = Room.Left; X < Room.Right; X++)
                {
                    DungeonCell Cell = Floor.At(X, Y);
                    if (Cell.Role == DungeonRole.StairUp)
                    {
                        return;
                    }
        
                    for (int D = 0; D < 4; D++)
                    {
                        bool CanPlaceDoorOutsideRoom = !Room.Contains(X + DX[D], Y + DY[D]);

                        if (CanPlaceDoorOutsideRoom)
                        {
                            DungeonCell SelectedDungeonCell6 = Floor.At(X + DX[D], Y + DY[D]);
                            bool? Walkable6 = null;
                            if (SelectedDungeonCell6 != null)
                            {
                                Walkable6 = SelectedDungeonCell6.Walkable();
                            }
                        
                            CanPlaceDoorOutsideRoom = Walkable6 == true;
                        }

                        if (CanPlaceDoorOutsideRoom)
                        {
                            ListSteps.Add(Cell);
                            break;
                        }
                    }
                }
            }
        
            if (ListSteps.Count == 0)
            {
                return;
            }
        
            for (int Y = Room.Top; Y < Room.Bottom; Y++)
            {
                for (int X = Room.Left; X < Room.Right; X++)
                {
                    Floor.At(X, Y).Height = 1;
                }
            }
        
            foreach (DungeonCell Step in ListSteps)
            {
                Step.Height = 0;
                Step.Role = DungeonRole.Step;
            }
        
            bool Valid = true;
            foreach (DungeonCell Step in ListSteps)
            {
                int Higher = 0;
                for (int D = 0; D < 4; D++)
                {
                    DungeonCell SelectedDungeonCell7 = Floor.At(Step.X + DX[D], Step.Y + DY[D]);

                    int? Height2 = null;

                    if (SelectedDungeonCell7 != null)
                    {
                        Height2 = SelectedDungeonCell7.Height;
                    }

                    if (Height2 == 1)
                    {
                        Higher++;
                    }
                }
        
                if (Higher != 1)
                {
                    Valid = false;
                }
            }
        
            if (!Valid)
            {
                for (int Y = Room.Top; Y < Room.Bottom; Y++)
                {
                    for (int X = Room.Left; X < Room.Right; X++)
                    {
                        DungeonCell Cell = Floor.At(X, Y);
                        Cell.Height = 0;
                        if (Cell.Role == DungeonRole.Step)
                        {
                            Cell.Role = DungeonRole.Floor;
                        }
                    }
                }
        
                // A compact room can use an inset platform when broad entrances
                // cannot support a whole-room elevation change.
                Rectangle Platform = new Rectangle(Room.Left + 1, Room.Top + 1, Room.Width - 2, Room.Height - 2);
                for (int Y = Platform.Top; Y < Platform.Bottom; Y++)
                {
                    for (int X = Platform.Left; X < Platform.Right; X++)
                    {
                        Floor.At(X, Y).Height = 1;
                    }
                }
        
                for (int Y = Room.Top; Y < Room.Bottom; Y++)
                {
                    for (int X = Room.Left; X < Room.Right; X++)
                    {
                        DungeonCell Cell = Floor.At(X, Y);
                        if (Cell.Height == 1)
                        {
                            continue;
                        }
        
                        int Higher = 0;
                        for (int D = 0; D < 4; D++)
                        {
                            DungeonCell SelectedDungeonCell8 = Floor.At(X + DX[D], Y + DY[D]);

                            int? Height3 = null;

                            if (SelectedDungeonCell8 != null)
                            {
                                Height3 = SelectedDungeonCell8.Height;
                            }

                            if (Height3 == 1)
                            {
                                Higher++;
                            }
                        }
        
                        if (Higher == 1)
                        {
                            Cell.Role = DungeonRole.Step;
                        }
                    }
                }
        
                Floor.RoomDetails[Id].Elevation = 1;
            }
            else
            {
                Floor.RoomDetails[Id].Elevation = 1;
            }
        }
        public static int[] Distances(DungeonFloor Floor)
        {
            int[] ArrayResult = new int[Floor.Cells.Length];
            Array.Fill(ArrayResult, -1);
            Queue<int> Pending = new Queue<int>();
            int Start = Floor.EntryY * Floor.Width + Floor.EntryX;
            if (Start < 0 || Start >= ArrayResult.Length || !Floor.Cells[Start].Walkable())
            {
                return ArrayResult;
            }
        
            ArrayResult[Start] = 0;
            Pending.Enqueue(Start);
            while (Pending.Count > 0)
            {
                int I = Pending.Dequeue();
                DungeonCell Cell = Floor.Cells[I];
                for (int D = 0; D < 4; D++)
                {
                    DungeonCell Next = Floor.At(Cell.X + DX[D], Cell.Y + DY[D]);
                    if (!DungeonFloor.CanCross(Cell, Next))
                    {
                        continue;
                    }
        
                    int J = Next.Y * Floor.Width + Next.X;
                    if (ArrayResult[J] >= 0)
                    {
                        continue;
                    }
        
                    ArrayResult[J] = ArrayResult[I] + 1;
                    Pending.Enqueue(J);
                }
            }
        
            return ArrayResult;
        }
        public static bool Validate(DungeonFloor Floor)
        {
            int[] ArrayReach = Distances(Floor);
            for (int I = 0; I < Floor.Cells.Length; I++)
            {
                DungeonCell Cell = Floor.Cells[I];
                if (Cell.Walkable() && (ArrayReach[I] < 0 || Cell.X < 1 || Cell.Y < 1 || Cell.X >= Floor.Width - 1 || Cell.Y >= Floor.Height - 1))
                {
                    return false;
                }
        
                if (Cell.Role == DungeonRole.Step && !DungeonRun.StairAim(Floor, Cell, true, out _, out _, out float Rise, out _))
                {
                    return false;
                }
            }
        
            return true;
        }
        static int Manhattan(Point A, Point B)
        {
            return Math.Abs(A.X - B.X) + Math.Abs(A.Y - B.Y);
        }
    }
}
