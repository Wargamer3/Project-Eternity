using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Stands ornaments along the walls of the rooms, out of the way of the people and of all they use. The same floor always gets the same ones.
    public sealed class DungeonOrnamentLayout
    {
        // A room holds this many, or in a great one as many as go with its ground.
        const int MostPerRoom = 9;
        const int CellsPerLastOrnament = 16;
        // How far a back stands from the front of the wall behind it, which has a plinth.
        const float WallGap = 0.1f * PracticeMath.UnitsPerMeter;
        // The same for what hangs on the wall, over the plinth.
        const float HangingGap = 0.03f * PracticeMath.UnitsPerMeter;
        // How far up it may reach: under the beams, so it hangs lower over raised ground.
        const float HangingTop = 2.85f * PracticeMath.UnitsPerMeter;
        // How far along a wall nothing tall stands on either side of a lamp, and how much of a height, in meters, passes below one.
        const float LampGap = DungeonKit.CellSize * 0.75f;
        const float HeightBelowLamps = 1.6f;
        // Hashes of the same cell for its order among the others, for its ornament and for how it is turned.
        const int OrderShift = 1009;
        const int TurnShift = 2003;
        const int TurnSteps = 64;

        public readonly List<FurnitureItem> ListOrnament;
        // The cell that each ornament belongs to the room of.
        public readonly List<DungeonCell> ListOrnamentCell;
        readonly DungeonFloorPlan Plan;
        readonly DungeonClearance Clearance;
        // Where the lamps hang, on the front of their walls.
        readonly List<Vector2> ListLampPoint;
        // The cells of rock that the ground before a wall goes into.
        readonly HashSet<Point> SetOpening;

        public DungeonOrnamentLayout(DungeonFloorPlan Plan, DungeonClearance Clearance, List<Vector2> ListLampPoint)
        {
            this.Plan = Plan;
            this.Clearance = Clearance;
            this.ListLampPoint = ListLampPoint;
            ListOrnament = new List<FurnitureItem>();
            ListOrnamentCell = new List<DungeonCell>();
            SetOpening = new HashSet<Point>();
            foreach (DungeonOpening Opening in Plan.Ground.ListOpening)
            {
                SetOpening.Add(Opening.Cell);
            }

            for (int R = 0; R < Plan.Floor.Rooms.Count; R++)
            {
                StandOrnaments(R);
            }
        }

        // The ornaments of the room take turns until there are enough, or until none finds a place.
        void StandOrnaments(int RoomId)
        {
            DungeonRoomKind RoomKind = Plan.Floor.GetRoomKind(RoomId);
            List<DungeonCell> ListRoomCell = GetRoomCells(RoomId);
            DungeonRoomFacing Facing = new DungeonRoomFacing(Plan, RoomId);
            int First = 0;
            if (RoomKind.IsMixed)
            {
                First = Plan.Floor.VisualHash(RoomId, OrderShift) % RoomKind.ListOrnament.Count;
            }

            int Left = Math.Min(ListRoomCell.Count / RoomKind.CellsPerOrnament, Math.Max(MostPerRoom, ListRoomCell.Count / CellsPerLastOrnament));
            int[] ArrayCount = new int[RoomKind.ListOrnament.Count];
            bool HasPlace = true;
            while (HasPlace)
            {
                HasPlace = false;
                for (int O = 0; O < ArrayCount.Length; O++)
                {
                    int OrnamentIndex = (First + O) % ArrayCount.Length;
                    DungeonOrnament Ornament = RoomKind.ListOrnament[OrnamentIndex];
                    bool KeepsApart = RoomKind.IsMixed || !Ornament.HasBack;
                    if (Left > 0 && ArrayCount[OrnamentIndex] < Ornament.MostPerRoom && StandsInRoom(Ornament, KeepsApart, ListRoomCell, Facing))
                    {
                        ArrayCount[OrnamentIndex]++;
                        Left--;
                        HasPlace = true;
                    }
                }
            }
        }

        // The ground of the room, in the order its ornaments look for a place.
        List<DungeonCell> GetRoomCells(int RoomId)
        {
            List<DungeonCell> ListRoomCell = new List<DungeonCell>();
            foreach (DungeonCell FloorCell in Plan.Floor.Cells)
            {
                if (FloorCell.RoomId == RoomId && FloorCell.Walkable())
                {
                    ListRoomCell.Add(FloorCell);
                }
            }

            ListRoomCell.Sort(CompareOrder);
            return ListRoomCell;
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

        // Stands the ornament on the first cell that suits it. Those with their backs to a wall may stand side by side.
        bool StandsInRoom(DungeonOrnament Ornament, bool KeepsApart, List<DungeonCell> ListRoomCell, DungeonRoomFacing Facing)
        {
            // Where halls come in on every side, what the room faces stands somewhere else.
            if (Ornament.IsFaced && StandsBeforeFacedWall(Ornament, KeepsApart, ListRoomCell, Facing))
            {
                return true;
            }

            foreach (DungeonCell RoomCell in ListRoomCell)
            {
                if (!Clearance.IsFree(RoomCell, KeepsApart))
                {
                    continue;
                }

                foreach (DungeonSides.Sides WallSide in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (StandsOn(Ornament, KeepsApart, RoomCell, WallSide))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // As near as it can to the middle of the wall.
        bool StandsBeforeFacedWall(DungeonOrnament Ornament, bool KeepsApart, List<DungeonCell> ListRoomCell, DungeonRoomFacing Facing)
        {
            List<DungeonCell> ListNearCell = new List<DungeonCell>(ListRoomCell);
            ListNearCell.Sort((First, Second) => GetWallDistance(First, Facing).CompareTo(GetWallDistance(Second, Facing)));
            foreach (DungeonCell NearCell in ListNearCell)
            {
                if (Clearance.IsFree(NearCell, KeepsApart) && StandsOn(Ornament, KeepsApart, NearCell, Facing.Side))
                {
                    return true;
                }
            }

            return false;
        }

        static float GetWallDistance(DungeonCell RoomCell, DungeonRoomFacing Facing)
        {
            return Facing.GetDistance(new Vector2(RoomCell.X + 0.5f, RoomCell.Y + 0.5f), 1f);
        }

        // Stands the ornament on the free cell if the wall on that side suits it.
        bool StandsOn(DungeonOrnament Ornament, bool KeepsApart, DungeonCell FirstCell, DungeonSides.Sides WallSide)
        {
            Point Outward = DungeonSides.GetOutward(WallSide);
            if (!HasWall(Ornament, FirstCell, Outward))
            {
                return false;
            }

            if (Ornament.WallCells == 1)
            {
                Stand(Ornament, FirstCell, FirstCell, Outward);
                return true;
            }

            DungeonCell SecondCell = Plan.Floor.At(FirstCell.X - Outward.Y, FirstCell.Y + Outward.X);
            if (SecondCell != null && SecondCell.RoomId == FirstCell.RoomId && Plan.GetLevel(SecondCell) == Plan.GetLevel(FirstCell) && HasWall(Ornament, SecondCell, Outward)
                && Clearance.IsFreeBeside(SecondCell, FirstCell, KeepsApart))
            {
                Stand(Ornament, FirstCell, SecondCell, Outward);
                return true;
            }

            return false;
        }

        // Whether a wall stands on that side, without a lamp in the way.
        bool HasWall(DungeonOrnament Ornament, DungeonCell Cell, Point Outward)
        {
            Point Behind = new Point(Cell.X + Outward.X, Cell.Y + Outward.Y);
            DungeonCell CellBehind = Plan.Floor.At(Behind.X, Behind.Y);
            if (CellBehind != null && (CellBehind.Walkable() || Plan.Ground.ListPillar.Contains(Behind)))
            {
                // In the open, ornaments also stand along the edge of a place that has no walls, out of the trails.
                return Plan.Floor.GetLand() != null && CellBehind.RoomId < 0 && !CellBehind.Reserved;
            }

            Vector2 WallPoint = DungeonFloorLayout.GetCenter(Cell) + Outward.ToVector2() * DungeonKit.CellSize * 0.5f;
            bool IsTall = BuildCatalog.Find(Ornament.Name).Rise > HeightBelowLamps;
            foreach (Vector2 LampPoint in ListLampPoint)
            {
                if (IsTall && Vector2.Distance(LampPoint, WallPoint) < LampGap)
                {
                    return false;
                }
            }

            // What the room faces stands out from the wall, which may be a round one.
            return !Ornament.HasBack || Ornament.IsFaced || !SetOpening.Contains(Behind);
        }

        void Stand(DungeonOrnament Ornament, DungeonCell FirstCell, DungeonCell LastCell, Point Outward)
        {
            FurnitureItem Piece = BuildPlan.MakeFurniture(Ornament.Name, Vector3.Zero, 0, false, PracticeMath.UnitsPerMeter);
            Vector2 Center = (DungeonFloorLayout.GetCenter(FirstCell) + DungeonFloorLayout.GetCenter(LastCell)) * 0.5f;
            CatalogItem Card = BuildCatalog.Find(Ornament.Name);
            float Level = Plan.GetLevel(FirstCell);
            float Gap = WallGap;
            if (Card.Rule == PlaceRule.Wall)
            {
                Level = Math.Min(Level + Card.Mount * PracticeMath.UnitsPerMeter, Math.Max(Level, HangingTop - Piece.Height));
                Gap = HangingGap;
            }

            if (Ornament.HasBack)
            {
                Center += Outward.ToVector2() * (DungeonKit.CellSize * 0.5f - Piece.Length * 0.5f - Gap);
                Piece.Angle = DungeonKit.GetAngle(-Outward.ToVector2());
            }
            else
            {
                Piece.Angle = Plan.Floor.VisualHash(FirstCell.X, FirstCell.Y + TurnShift) % TurnSteps * MathHelper.TwoPi / TurnSteps;
            }

            Piece.Position = new Vector3(Center, Level);
            ListOrnament.Add(Piece);
            ListOrnamentCell.Add(FirstCell);
            Clearance.Take(FirstCell);
            Clearance.Take(LastCell);
        }
    }
}
