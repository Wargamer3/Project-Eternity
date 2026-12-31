using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Nobody walks on the cells of the sea nor on those of the sky, which close nothing: people see over them. They swim in the sea.
    public enum DungeonRole { Empty, Floor, Wall, Door, StairUp, StairDown, Step, Sea, Sky }

    public class DungeonCell
    {
        public int X;
        public int Y;
        public DungeonRole Role;
        public int Height;
        public int RoomId = -1;
        public bool Reserved;

        public bool Walkable()
        {
            return Role == DungeonRole.Floor || Role == DungeonRole.Door || Role == DungeonRole.StairUp || Role == DungeonRole.StairDown || Role == DungeonRole.Step;
        }

        // Whether something is built on the cell, in the rock or on open ground.
        public bool IsBuilt()
        {
            return Role != DungeonRole.Empty && !IsGap();
        }

        // Whether nothing stands there to walk on, nor to stop anyone.
        public bool IsGap()
        {
            return Role == DungeonRole.Sea || Role == DungeonRole.Sky;
        }
    }

    public class DungeonFloor
    {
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
        // Null until someone asks for it.
        List<PatrolRoute> ListPatrolRoute;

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

        // Whether the cell is closed by rock. The sea is not, nor are the walls of a ruin, which belong to the place they stand around.
        public bool IsRock(int X, int Y)
        {
            DungeonCell Cell = At(X, Y);
            return Cell == null || (!Cell.Walkable() && Cell.RoomId < 0 && !Cell.IsGap());
        }

        // Whether the step goes up to a cell beside it.
        public bool ClimbsSomewhere(DungeonCell StepCell)
        {
            Point[] ArrayOffset = new Point[] { new Point(1, 0), new Point(-1, 0), new Point(0, 1), new Point(0, -1) };
            foreach (Point ActiveOffset in ArrayOffset)
            {
                DungeonCell NextCell = At(StepCell.X + ActiveOffset.X, StepCell.Y + ActiveOffset.Y);
                if (NextCell != null && NextCell.Walkable() && NextCell.Height > StepCell.Height)
                {
                    return true;
                }
            }

            return false;
        }

        // The rounds that creatures go on a floor under the open sky. None on the others.
        public List<PatrolRoute> GetPatrolRoutes()
        {
            if (ListPatrolRoute == null)
            {
                ListPatrolRoute = new List<PatrolRoute>();
                if (GetLand() != null)
                {
                    ListPatrolRoute.AddRange(new PatrolRouteFinder(this).GetRoutes());
                }
            }

            return ListPatrolRoute;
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

        // Whoever comes up the stairs behind closed gates opens them from there, and then those further on, until the way to the stairs up is free.
        public void OpenAround(DungeonCell StairCell)
        {
            DungeonGateFinder Finder = new DungeonGateFinder(this);
            HashSet<DungeonCell> SetReached = Finder.GetReachedCells(StairCell);
            for (int L = 0; L < ListLock.Count && !SetReached.Contains(At(UpX, UpY)); L++)
            {
                foreach (DungeonLock FloorLock in ListLock)
                {
                    FloorLock.IsOpen = FloorLock.IsOpen || SetReached.Contains(Finder.GetCellBehind(FloorLock.ListGate[0]));
                }

                SetReached = Finder.GetReachedCells(StairCell);
            }

            // A closed place can stand across the way itself. Only the lock that lets people through opens, not those of the places beside it.
            for (int L = 0; L < ListLock.Count && !SetReached.Contains(At(UpX, UpY)); L++)
            {
                if (!ListLock[L].IsOpen)
                {
                    ListLock[L].IsOpen = true;
                    SetReached = Finder.GetReachedCells(StairCell);
                    ListLock[L].IsOpen = SetReached.Contains(At(UpX, UpY));
                }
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

        // What the land of a floor under the open sky is like. Null for one closed by rock. All its rooms are either in the open or not.
        public LandShape GetLand()
        {
            return RoomDetails[0].Theme.Land;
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

        // Picks the decoration of a cell, the same one each time the floor is built.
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
}
