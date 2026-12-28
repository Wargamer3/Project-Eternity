using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Tells where something can stand on a floor, out of the way of the people and of all they use.
    public sealed class DungeonClearance
    {
        // The cells around one, in a ring that starts at its north.
        static readonly Point[] ArrayRing = new Point[]
        {
            new Point(0, -1), new Point(1, -1), new Point(1, 0), new Point(1, 1), new Point(0, 1), new Point(-1, 1), new Point(-1, 0), new Point(-1, -1),
        };

        readonly DungeonFloorPlan Plan;
        readonly bool IsInOpen;
        // The cells nobody walks across.
        readonly HashSet<DungeonCell> SetFurnishedCell;
        // The cells of what people use, with the ones around them.
        readonly HashSet<DungeonCell> SetUsedCell;
        // The cells of what only stands there.
        readonly HashSet<DungeonCell> SetStandingCell;
        // The cells creatures wait on. They fight wherever they stand, so something may stand beside them.
        readonly HashSet<DungeonCell> SetGuardedCell;

        public DungeonClearance(DungeonFloorPlan Plan, DungeonFurnishing Furnishing)
        {
            this.Plan = Plan;
            IsInOpen = Plan.Floor.GetLand() != null;
            SetFurnishedCell = Furnishing.SetFurnishedCell;
            SetUsedCell = new HashSet<DungeonCell>(SetFurnishedCell);
            SetStandingCell = new HashSet<DungeonCell>();
            SetGuardedCell = new HashSet<DungeonCell>();
            foreach (DungeonSpawn WaitingSpawn in Plan.Floor.Spawns)
            {
                DungeonCell WaitingCell = Plan.Floor.At(WaitingSpawn.X, WaitingSpawn.Y);
                if (WaitingSpawn.Kind == DungeonPersonKind.Monster)
                {
                    SetGuardedCell.Add(WaitingCell);
                }
                else
                {
                    SetUsedCell.Add(WaitingCell);
                }
            }
        }

        // Something stands on the cell from now on.
        public void Take(DungeonCell Cell)
        {
            SetFurnishedCell.Add(Cell);
            SetStandingCell.Add(Cell);
        }

        // Whether nothing uses the cell or one around it, and people still go from any side of it to any other. What stands there may have to keep apart from the rest.
        public bool IsFree(DungeonCell Cell, bool KeepsApart)
        {
            if (Cell.Role != DungeonRole.Floor || Plan.IsStep(Cell) || IsTaken(Cell) || SetStandingCell.Contains(Cell))
            {
                return false;
            }

            int EdgeCount = 0;
            for (int R = 0; R < ArrayRing.Length; R++)
            {
                DungeonCell RingCell = GetRingCell(Cell, R);
                if (RingCell != null && RingCell.Walkable() && (IsKeptClear(Cell.RoomId, RingCell) || SetGuardedCell.Contains(RingCell)))
                {
                    return false;
                }

                if (KeepsApart && SetStandingCell.Contains(RingCell))
                {
                    return false;
                }

                if (IsPassable(RingCell, Cell) != IsPassable(GetRingCell(Cell, R + 1), Cell))
                {
                    EdgeCount++;
                }
            }

            return EdgeCount <= 2;
        }

        // The same, once something stands on the first cell.
        public bool IsFreeBeside(DungeonCell Cell, DungeonCell FirstCell, bool KeepsApart)
        {
            SetFurnishedCell.Add(FirstCell);
            bool StaysFree = IsFree(Cell, KeepsApart);
            SetFurnishedCell.Remove(FirstCell);
            return StaysFree;
        }

        // Whether nothing stands on these cells of a room, and people walk around them on the same level, from any side to any other.
        public bool IsFreeBlock(Rectangle Block, int RoomId)
        {
            DungeonCell FirstCell = Plan.Floor.At(Block.X, Block.Y);
            for (int Y = Block.Top; Y < Block.Bottom; Y++)
            {
                for (int X = Block.Left; X < Block.Right; X++)
                {
                    DungeonCell GroundCell = Plan.Floor.At(X, Y);
                    if (!IsGroundOf(GroundCell, FirstCell, RoomId) || IsTaken(GroundCell))
                    {
                        return false;
                    }
                }
            }

            List<DungeonCell> ListRingCell = GetRing(Block);
            int EdgeCount = 0;
            int OpenCount = 0;
            for (int R = 0; R < ListRingCell.Count; R++)
            {
                DungeonCell RingCell = ListRingCell[R];
                if (RingCell != null && RingCell.Walkable() && (IsKeptClear(RoomId, RingCell) || SetStandingCell.Contains(RingCell)))
                {
                    return false;
                }

                bool IsOpen = IsGroundOf(RingCell, FirstCell, RoomId);
                if (IsOpen)
                {
                    OpenCount++;
                }

                if (IsOpen != IsGroundOf(ListRingCell[(R + 1) % ListRingCell.Count], FirstCell, RoomId))
                {
                    EdgeCount++;
                }
            }

            return EdgeCount <= 2 && OpenCount * 2 >= ListRingCell.Count;
        }

        // Whether the cell is level ground of the room, as high as the first one.
        bool IsGroundOf(DungeonCell Cell, DungeonCell FirstCell, int RoomId)
        {
            return Cell != null && Cell.RoomId == RoomId && Cell.Role == DungeonRole.Floor && !Plan.IsStep(Cell) && Plan.GetLevel(Cell) == Plan.GetLevel(FirstCell);
        }

        // The cells around the block, one after the other from its north-west corner. Null past the edge of the floor.
        List<DungeonCell> GetRing(Rectangle Block)
        {
            List<DungeonCell> ListRingCell = new List<DungeonCell>();
            for (int X = Block.Left - 1; X < Block.Right; X++)
            {
                ListRingCell.Add(Plan.Floor.At(X, Block.Top - 1));
            }

            for (int Y = Block.Top - 1; Y < Block.Bottom; Y++)
            {
                ListRingCell.Add(Plan.Floor.At(Block.Right, Y));
            }

            for (int X = Block.Right; X >= Block.Left; X--)
            {
                ListRingCell.Add(Plan.Floor.At(X, Block.Bottom));
            }

            for (int Y = Block.Bottom; Y >= Block.Top; Y--)
            {
                ListRingCell.Add(Plan.Floor.At(Block.Left - 1, Y));
            }

            return ListRingCell;
        }

        // Halls, doors, steps and what people use have nothing beside them. In the open, the only halls are the trails.
        bool IsKeptClear(int RoomId, DungeonCell RingCell)
        {
            bool IsHall = RingCell.RoomId != RoomId && (!IsInOpen || RingCell.Reserved);
            return IsHall || RingCell.Role != DungeonRole.Floor || Plan.IsStep(RingCell) || SetUsedCell.Contains(RingCell);
        }

        bool IsTaken(DungeonCell Cell)
        {
            return SetUsedCell.Contains(Cell) || SetGuardedCell.Contains(Cell);
        }

        DungeonCell GetRingCell(DungeonCell Cell, int RingIndex)
        {
            Point Offset = ArrayRing[RingIndex % ArrayRing.Length];
            return Plan.Floor.At(Cell.X + Offset.X, Cell.Y + Offset.Y);
        }

        // Whether people walk by the other cell without going up or down.
        bool IsPassable(DungeonCell RingCell, DungeonCell Cell)
        {
            return RingCell != null && RingCell.Walkable() && !SetFurnishedCell.Contains(RingCell) && Plan.GetLevel(RingCell) == Plan.GetLevel(Cell);
        }
    }
}
