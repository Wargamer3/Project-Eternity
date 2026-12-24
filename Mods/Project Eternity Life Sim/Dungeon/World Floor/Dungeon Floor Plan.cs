using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a generated floor becomes once built: how high each cell stands and its ceiling hangs, which way its steps climb, where its walls,
    // and ledges go, and which room each hall is built with. Every length is in the floor's units, from its first cell's corner.
    public sealed class DungeonFloorPlan
    {
        // How many cells make a room large enough for a higher vault.
        const int LargeRoomCells = 64;

        public readonly DungeonFloor Floor;
        // The room each cell is built with, by cell. -1 for rock.
        readonly int[] ArrayGroup;
        // Whether each room has the higher vault.
        readonly bool[] ArrayHighRoom;
        // How many rises each cell stands above the floor.
        readonly int[] ArrayRiseCount;
        readonly bool[] ArrayStep;

        public DungeonFloorPlan(DungeonFloor Floor)
        {
            this.Floor = Floor;
            ArrayGroup = new int[Floor.Cells.Length];
            ArrayHighRoom = new bool[Floor.Rooms.Count];
            ArrayRiseCount = new int[Floor.Cells.Length];
            ArrayStep = new bool[Floor.Cells.Length];
            RaisePlatforms();
            RaiseVaults();
            ShareHalls();
        }

        public int GetGroupCount()
        {
            return Floor.Rooms.Count;
        }

        public int GetGroupIndex(DungeonCell Cell)
        {
            return ArrayGroup[GetIndex(Cell)];
        }

        // The level people stand at on the cell, at the foot of its steps for a step.
        public float GetLevel(DungeonCell Cell)
        {
            return ArrayRiseCount[GetIndex(Cell)] * DungeonKit.Rise;
        }

        public bool IsStep(DungeonCell Cell)
        {
            return ArrayStep[GetIndex(Cell)];
        }

        public float GetCeiling(DungeonCell Cell)
        {
            if (IsUnderHighVault(Cell))
            {
                return DungeonKit.HallHeight + DungeonKit.CourseHeight;
            }

            return DungeonKit.HallHeight;
        }

        // The side a step climbs toward: straight on from the lower ground it is reached from when it can.
        public DungeonSides.Sides GetClimbSide(DungeonCell Step)
        {
            DungeonSides.Sides ClimbSide = DungeonSides.Sides.North;
            Point StepCell = new Point(Step.X, Step.Y);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                if (IsHigher(StepCell, Side, Step))
                {
                    ClimbSide = Side;
                    DungeonSides.Sides Behind = DungeonSides.GetOpposite(Side);
                    if (IsOpen(StepCell, Behind) && !IsHigher(StepCell, Behind, Step))
                    {
                        return Side;
                    }
                }
            }

            return ClimbSide;
        }

        // The sides where the floor meets the rock, up to the height of the halls.
        public DungeonSides GetWallSides()
        {
            DungeonSides Marks = new DungeonSides(Floor.Width, Floor.Height);
            foreach (DungeonCell OpenCell in Floor.Cells)
            {
                if (!OpenCell.Walkable())
                {
                    continue;
                }

                Point Cell = new Point(OpenCell.X, OpenCell.Y);
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (!IsOpen(Cell, Side))
                    {
                        Marks.Mark(Cell, Side, 0f, DungeonKit.HallHeight);
                    }
                }
            }

            return Marks;
        }

        // Whether the cell looks at the edge of higher ground on the side, except where its steps climb it.
        bool HasLedge(DungeonCell LowCell, DungeonSides.Sides Side)
        {
            Point Cell = new Point(LowCell.X, LowCell.Y);
            bool Climbs = IsStep(LowCell) && GetClimbSide(LowCell) == Side;
            return IsOpen(Cell, Side) && GetLevel(GetNeighbor(Cell, Side)) > GetLevel(LowCell) && !Climbs;
        }

        // Whether the raised cell ends at a ledge on the side, seen from the lower ground.
        public bool EndsAtLedge(DungeonCell RaisedCell, DungeonSides.Sides Side)
        {
            Point Cell = new Point(RaisedCell.X, RaisedCell.Y);
            return IsOpen(Cell, Side) && HasLedge(GetNeighbor(Cell, Side), DungeonSides.GetOpposite(Side));
        }

        // The sides where a cell looks at the edge of higher ground.
        public DungeonSides GetLedgeSides()
        {
            DungeonSides Marks = new DungeonSides(Floor.Width, Floor.Height);
            foreach (DungeonCell LowCell in Floor.Cells)
            {
                if (!LowCell.Walkable())
                {
                    continue;
                }

                Point Cell = new Point(LowCell.X, LowCell.Y);
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (HasLedge(LowCell, Side))
                    {
                        Marks.Mark(Cell, Side, GetLevel(LowCell), GetLevel(GetNeighbor(Cell, Side)));
                    }
                }
            }

            return Marks;
        }

        // The sides where the space under a high vault ends, above the height of the halls: at the rock and over the ways in.
        public DungeonSides GetVaultSides()
        {
            DungeonSides Marks = new DungeonSides(Floor.Width, Floor.Height);
            foreach (DungeonCell HighCell in Floor.Cells)
            {
                if (!IsUnderHighVault(HighCell))
                {
                    continue;
                }

                Point Cell = new Point(HighCell.X, HighCell.Y);
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (!IsOpen(Cell, Side) || !IsUnderHighVault(GetNeighbor(Cell, Side)))
                    {
                        Marks.Mark(Cell, Side, DungeonKit.HallHeight, GetCeiling(HighCell));
                    }
                }
            }

            return Marks;
        }

        // Whether people walk from the cell to the one past this side: on level ground, or up and down the steps' own way, never over their sides.
        public bool CanWalkAcross(DungeonCell From, DungeonSides.Sides Side)
        {
            Point Cell = new Point(From.X, From.Y);
            if (!IsOpen(Cell, Side))
            {
                return false;
            }

            DungeonCell To = GetNeighbor(Cell, Side);
            DungeonSides.Sides Back = DungeonSides.GetOpposite(Side);
            if (GetLevel(To) > GetLevel(From))
            {
                return IsStep(From) && GetClimbSide(From) == Side;
            }

            if (GetLevel(To) < GetLevel(From))
            {
                return IsStep(To) && GetClimbSide(To) == Back;
            }

            if (IsStep(From) && IsStep(To))
            {
                return GetClimbSide(From) == GetClimbSide(To);
            }

            if (IsStep(From))
            {
                return GetClimbSide(From) == Back;
            }

            return !IsStep(To) || GetClimbSide(To) == Side;
        }

        // The cells people walk to straight from this one, and back: across its sides, and over the top of two flights to the raised corner
        // between them.
        public List<DungeonCell> GetNextCells(DungeonCell From)
        {
            List<DungeonCell> ListNextCell = new List<DungeonCell>();
            Point Cell = new Point(From.X, From.Y);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                if (CanWalkAcross(From, Side))
                {
                    ListNextCell.Add(GetNeighbor(Cell, Side));
                }

                DungeonSides.Sides NextSide = DungeonSides.GetNext(Side);
                if (HasFlightUpTo(From, Side, NextSide) && HasFlightUpTo(From, NextSide, Side))
                {
                    ListNextCell.Add(GetNeighbor(Cell + DungeonSides.GetOutward(Side), NextSide));
                }
            }

            return ListNextCell;
        }

        // Whether steps on that side of the cell climb to its level, toward it or toward the cell on their other side, which is as high.
        bool HasFlightUpTo(DungeonCell RaisedCell, DungeonSides.Sides Side, DungeonSides.Sides OtherSide)
        {
            DungeonCell Step = GetNeighbor(new Point(RaisedCell.X, RaisedCell.Y), Side);
            if (Step == null || !Step.Walkable() || !IsStep(Step) || IsStep(RaisedCell) || GetLevel(Step) >= GetLevel(RaisedCell))
            {
                return false;
            }

            DungeonCell Corner = GetNeighbor(new Point(Step.X, Step.Y), OtherSide);
            DungeonSides.Sides ClimbSide = GetClimbSide(Step);
            return Corner != null && Corner.Walkable() && !IsStep(Corner) && GetLevel(Corner) == GetLevel(RaisedCell)
                && (ClimbSide == DungeonSides.GetOpposite(Side) || ClimbSide == OtherSide);
        }

        public DungeonCell GetNeighbor(Point Cell, DungeonSides.Sides Side)
        {
            Point Neighbor = Cell + DungeonSides.GetOutward(Side);
            return Floor.At(Neighbor.X, Neighbor.Y);
        }

        public bool IsOpen(Point Cell, DungeonSides.Sides Side)
        {
            Point Neighbor = Cell + DungeonSides.GetOutward(Side);
            return !Floor.IsSolid(Neighbor.X, Neighbor.Y);
        }

        int GetIndex(DungeonCell Cell)
        {
            return Cell.Y * Floor.Width + Cell.X;
        }

        bool IsHigher(Point Cell, DungeonSides.Sides Side, DungeonCell LowCell)
        {
            return IsOpen(Cell, Side) && GetNeighbor(Cell, Side).Height > LowCell.Height;
        }

        // A platform whose steps would close the way to a hall is left out, and its room stays flat.
        void RaisePlatforms()
        {
            foreach (DungeonCell PlannedCell in Floor.Cells)
            {
                ArrayRiseCount[GetIndex(PlannedCell)] = PlannedCell.Height;
                ArrayStep[GetIndex(PlannedCell)] = PlannedCell.Role == DungeonRole.Step;
            }

            HashSet<DungeonCell> SetWalked = GetWalkedCells();
            DungeonCell ClosingStep = GetClosingStep(SetWalked);
            while (ClosingStep != null)
            {
                FlattenRoom(ClosingStep.RoomId);
                SetWalked = GetWalkedCells();
                ClosingStep = GetClosingStep(SetWalked);
            }

            RaiseCorners(SetWalked);
        }

        // The corners between the flights of steps around a platform can't be walked to, so they stand as high as the platform and are stepped on
        // from the top of the flights.
        void RaiseCorners(HashSet<DungeonCell> SetWalked)
        {
            foreach (DungeonCell CornerCell in Floor.Cells)
            {
                if (CornerCell.Walkable() && !SetWalked.Contains(CornerCell))
                {
                    ArrayRiseCount[GetIndex(CornerCell)]++;
                }
            }
        }

        void FlattenRoom(int RoomId)
        {
            foreach (DungeonCell RoomCell in Floor.Cells)
            {
                if (RoomCell.RoomId == RoomId)
                {
                    ArrayRiseCount[GetIndex(RoomCell)] = 0;
                    ArrayStep[GetIndex(RoomCell)] = false;
                }
            }
        }

        // A step whose side stands between the cells people walk to and a hall they can't get to, or null.
        DungeonCell GetClosingStep(HashSet<DungeonCell> SetWalked)
        {
            HashSet<DungeonCell> SetClosed = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            foreach (DungeonCell HallCell in Floor.Cells)
            {
                if (HallCell.Walkable() && HallCell.RoomId < 0 && !SetWalked.Contains(HallCell))
                {
                    SetClosed.Add(HallCell);
                    ListReached.Enqueue(HallCell);
                }
            }

            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                Point Cell = new Point(Reached.X, Reached.Y);
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (!IsOpen(Cell, Side))
                    {
                        continue;
                    }

                    DungeonCell Next = GetNeighbor(Cell, Side);
                    if (IsStep(Next))
                    {
                        return Next;
                    }

                    if (SetClosed.Add(Next))
                    {
                        ListReached.Enqueue(Next);
                    }
                }
            }

            return null;
        }

        HashSet<DungeonCell> GetWalkedCells()
        {
            HashSet<DungeonCell> SetWalked = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            DungeonCell Entry = Floor.At(Floor.EntryX, Floor.EntryY);
            SetWalked.Add(Entry);
            ListReached.Enqueue(Entry);
            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    DungeonCell Next = GetNeighbor(new Point(Reached.X, Reached.Y), Side);
                    if (CanWalkAcross(Reached, Side) && SetWalked.Add(Next))
                    {
                        ListReached.Enqueue(Next);
                    }
                }
            }

            return SetWalked;
        }

        bool IsUnderHighVault(DungeonCell Cell)
        {
            return Cell.Walkable() && Cell.RoomId >= 0 && ArrayHighRoom[Cell.RoomId];
        }

        // Large rooms and those with raised ground get a course of stones more.
        void RaiseVaults()
        {
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                ArrayHighRoom[R] = Floor.Rooms[R].Width * Floor.Rooms[R].Height >= LargeRoomCells;
            }

            foreach (DungeonCell RoomCell in Floor.Cells)
            {
                if (RoomCell.RoomId >= 0 && GetLevel(RoomCell) > 0f)
                {
                    ArrayHighRoom[RoomCell.RoomId] = true;
                }
            }
        }

        // Each hall goes with the room it is the shortest walk from, so a room and the halls that leave it are built, lit and drawn together.
        void ShareHalls()
        {
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            for (int C = 0; C < Floor.Cells.Length; C++)
            {
                ArrayGroup[C] = -1;
                if (Floor.Cells[C].Walkable() && Floor.Cells[C].RoomId >= 0)
                {
                    ArrayGroup[C] = Floor.Cells[C].RoomId;
                    ListReached.Enqueue(Floor.Cells[C]);
                }
            }

            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                Point Cell = new Point(Reached.X, Reached.Y);
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (!IsOpen(Cell, Side))
                    {
                        continue;
                    }

                    DungeonCell Next = GetNeighbor(Cell, Side);
                    if (GetGroupIndex(Next) < 0)
                    {
                        ArrayGroup[GetIndex(Next)] = GetGroupIndex(Reached);
                        ListReached.Enqueue(Next);
                    }
                }
            }
        }
    }
}
