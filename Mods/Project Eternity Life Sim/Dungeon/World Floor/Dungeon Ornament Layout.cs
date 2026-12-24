using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Stands ornaments along the walls of the rooms, out of the way of the people and of all they use. The same floor always gets the same ones.
    public sealed class DungeonOrnamentLayout
    {
        // One ornament for this many cells of a room.
        const int CellsPerOrnament = 14;
        const int MostPerRoom = 6;
        // How far a back stands from the front of the wall behind it, which has a plinth.
        const float WallGap = 0.1f * PracticeMath.UnitsPerMeter;
        // How far along a wall nothing stands on either side of a lamp.
        const float LampGap = DungeonKit.CellSize * 0.75f;
        // Hashes of the same cell for its order among the others, for its ornament and for how it is turned.
        const int OrderShift = 1009;
        const int TurnShift = 2003;
        const int TurnSteps = 64;
        // The cells around one, in a ring that starts at its north.
        static readonly Point[] ArrayRing = new Point[]
        {
            new Point(0, -1), new Point(1, -1), new Point(1, 0), new Point(1, 1), new Point(0, 1), new Point(-1, 1), new Point(-1, 0), new Point(-1, -1),
        };

        public readonly List<FurnitureItem> ListOrnament;
        // The cell that each ornament belongs to the room of.
        public readonly List<DungeonCell> ListOrnamentCell;
        readonly DungeonFloorPlan Plan;
        readonly DungeonFurnishing Furnishing;
        // Where the lamps hang, on the front of their walls.
        readonly List<Vector2> ListLampPoint;
        // The cells of rock that the ground before a wall goes into.
        readonly HashSet<Point> SetOpening;
        // The cells that stay free, with the ones around them.
        readonly HashSet<Point> SetUsedCell;

        public DungeonOrnamentLayout(DungeonFloorPlan Plan, DungeonFurnishing Furnishing, List<Vector2> ListLampPoint)
        {
            this.Plan = Plan;
            this.Furnishing = Furnishing;
            this.ListLampPoint = ListLampPoint;
            ListOrnament = new List<FurnitureItem>();
            ListOrnamentCell = new List<DungeonCell>();
            SetOpening = new HashSet<Point>();
            SetUsedCell = new HashSet<Point>();
            foreach (DungeonOpening Opening in Plan.Ground.ListOpening)
            {
                SetOpening.Add(Opening.Cell);
            }

            foreach (DungeonSpawn WaitingSpawn in Plan.Floor.Spawns)
            {
                SetUsedCell.Add(new Point(WaitingSpawn.X, WaitingSpawn.Y));
            }

            foreach (DungeonCell FurnishedCell in Furnishing.SetFurnishedCell)
            {
                SetUsedCell.Add(new Point(FurnishedCell.X, FurnishedCell.Y));
            }

            for (int R = 0; R < Plan.Floor.Rooms.Count; R++)
            {
                StandOrnaments(R);
            }
        }

        void StandOrnaments(int RoomId)
        {
            List<DungeonCell> ListRoomCell = new List<DungeonCell>();
            foreach (DungeonCell FloorCell in Plan.Floor.Cells)
            {
                if (FloorCell.RoomId == RoomId && FloorCell.Walkable())
                {
                    ListRoomCell.Add(FloorCell);
                }
            }

            List<DungeonOrnament> ListChoice = Plan.GetTheme(RoomId).ListOrnament;
            int Left = Math.Min(ListRoomCell.Count / CellsPerOrnament, MostPerRoom);
            ListRoomCell.Sort(CompareOrder);
            foreach (DungeonCell RoomCell in ListRoomCell)
            {
                if (Left == 0)
                {
                    return;
                }

                DungeonOrnament Ornament = ListChoice[Plan.Floor.VisualHash(RoomCell.X, RoomCell.Y) % ListChoice.Count];
                if (StandsOn(Ornament, RoomCell))
                {
                    Left--;
                }
            }
        }

        int CompareOrder(DungeonCell First, DungeonCell Second)
        {
            int Order = Plan.Floor.VisualHash(First.X + OrderShift, First.Y).CompareTo(Plan.Floor.VisualHash(Second.X + OrderShift, Second.Y));
            if (Order == 0)
            {
                Order = (First.Y * Plan.Floor.Width + First.X).CompareTo(Second.Y * Plan.Floor.Width + Second.X);
            }

            return Order;
        }

        // Stands the ornament there if one of the walls beside the cell suits it.
        bool StandsOn(DungeonOrnament Ornament, DungeonCell FirstCell)
        {
            if (!IsFree(FirstCell))
            {
                return false;
            }

            foreach (DungeonSides.Sides WallSide in Enum.GetValues<DungeonSides.Sides>())
            {
                Point Outward = DungeonSides.GetOutward(WallSide);
                if (!HasWall(Ornament, FirstCell, Outward))
                {
                    continue;
                }

                if (Ornament.WallCells == 1)
                {
                    Stand(Ornament, FirstCell, FirstCell, Outward);
                    return true;
                }

                DungeonCell SecondCell = Plan.Floor.At(FirstCell.X - Outward.Y, FirstCell.Y + Outward.X);
                if (SecondCell != null && SecondCell.RoomId == FirstCell.RoomId && Plan.GetLevel(SecondCell) == Plan.GetLevel(FirstCell) && HasWall(Ornament, SecondCell, Outward)
                    && IsFreeBeside(SecondCell, FirstCell))
                {
                    Stand(Ornament, FirstCell, SecondCell, Outward);
                    return true;
                }
            }

            return false;
        }

        // Whether a wall without a lamp stands on that side.
        bool HasWall(DungeonOrnament Ornament, DungeonCell Cell, Point Outward)
        {
            Point Behind = new Point(Cell.X + Outward.X, Cell.Y + Outward.Y);
            DungeonCell CellBehind = Plan.Floor.At(Behind.X, Behind.Y);
            if (CellBehind != null && (CellBehind.Walkable() || Plan.Ground.ListPillar.Contains(Behind)))
            {
                return false;
            }

            Vector2 WallPoint = DungeonFloorLayout.GetCenter(Cell) + Outward.ToVector2() * DungeonKit.CellSize * 0.5f;
            foreach (Vector2 LampPoint in ListLampPoint)
            {
                if (Vector2.Distance(LampPoint, WallPoint) < LampGap)
                {
                    return false;
                }
            }

            return !Ornament.HasBack || !SetOpening.Contains(Behind);
        }

        // Whether nothing uses the cell or one around it, and people still go from any side of it to any other.
        bool IsFree(DungeonCell Cell)
        {
            if (Cell.Role != DungeonRole.Floor || Cell.Reserved || Plan.IsStep(Cell) || SetUsedCell.Contains(new Point(Cell.X, Cell.Y)))
            {
                return false;
            }

            int EdgeCount = 0;
            for (int R = 0; R < ArrayRing.Length; R++)
            {
                DungeonCell RingCell = GetRingCell(Cell, R);
                if (RingCell != null && RingCell.Walkable() && IsKeptClear(Cell, RingCell))
                {
                    return false;
                }

                if (IsPassable(RingCell) != IsPassable(GetRingCell(Cell, R + 1)))
                {
                    EdgeCount++;
                }
            }

            return EdgeCount <= 2;
        }

        // The same, once the first cell of the ornament is taken.
        bool IsFreeBeside(DungeonCell Cell, DungeonCell FirstCell)
        {
            Furnishing.SetFurnishedCell.Add(FirstCell);
            bool StaysFree = IsFree(Cell);
            Furnishing.SetFurnishedCell.Remove(FirstCell);
            return StaysFree;
        }

        // Halls, doors, steps and what people use have nothing beside them.
        bool IsKeptClear(DungeonCell Cell, DungeonCell RingCell)
        {
            return RingCell.RoomId != Cell.RoomId || RingCell.Role != DungeonRole.Floor || Plan.IsStep(RingCell) || SetUsedCell.Contains(new Point(RingCell.X, RingCell.Y));
        }

        DungeonCell GetRingCell(DungeonCell Cell, int RingIndex)
        {
            Point Offset = ArrayRing[RingIndex % ArrayRing.Length];
            return Plan.Floor.At(Cell.X + Offset.X, Cell.Y + Offset.Y);
        }

        bool IsPassable(DungeonCell Cell)
        {
            return Cell != null && Cell.Walkable() && !Furnishing.SetFurnishedCell.Contains(Cell);
        }

        void Stand(DungeonOrnament Ornament, DungeonCell FirstCell, DungeonCell LastCell, Point Outward)
        {
            FurnitureItem Piece = BuildPlan.MakeFurniture(Ornament.Name, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Vector2 Center = (DungeonFloorLayout.GetCenter(FirstCell) + DungeonFloorLayout.GetCenter(LastCell)) * 0.5f;
            if (Ornament.HasBack)
            {
                Center += Outward.ToVector2() * (DungeonKit.CellSize * 0.5f - Piece.Length * 0.5f - WallGap);
                Piece.Angle = DungeonKit.GetAngle(-Outward.ToVector2());
            }
            else
            {
                Piece.Angle = Plan.Floor.VisualHash(FirstCell.X, FirstCell.Y + TurnShift) % TurnSteps * MathHelper.TwoPi / TurnSteps;
            }

            Piece.Position = new Vector3(Center, Plan.GetLevel(FirstCell));
            ListOrnament.Add(Piece);
            ListOrnamentCell.Add(FirstCell);
            Furnishing.SetFurnishedCell.Add(FirstCell);
            Furnishing.SetFurnishedCell.Add(LastCell);
            SetUsedCell.Add(new Point(FirstCell.X, FirstCell.Y));
            SetUsedCell.Add(new Point(LastCell.X, LastCell.Y));
        }
    }
}
