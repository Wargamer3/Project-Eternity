using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a floor becomes once built: how high each cell stands and its ceiling hangs, which way its steps climb, where its walls,
    // and ledges go, and which room each hall is built with. Every length is in the floor's units, from its first cell's corner.
    public sealed class DungeonFloorPlan
    {
        // How many cells make a room large enough for a higher vault.
        const int LargeRoomCells = 64;

        public readonly DungeonFloor Floor;
        // The room each cell is built with.
        readonly DungeonHallShares HallShares;
        // Whether each room has the higher vault.
        readonly bool[] ArrayHighRoom;
        // How many rises each cell stands above the floor.
        readonly int[] ArrayRiseCount;
        readonly bool[] ArrayStep;
        // Where the walls stand, and the ground before them.
        public readonly DungeonGround Ground;

        public DungeonFloorPlan(DungeonFloor Floor)
        {
            this.Floor = Floor;
            HallShares = new DungeonHallShares(Floor);
            ArrayHighRoom = new bool[Floor.Rooms.Count];
            ArrayRiseCount = new int[Floor.Cells.Length];
            ArrayStep = new bool[Floor.Cells.Length];
            RaisePlatforms();
            RaiseVaults();
            Ground = new DungeonGround(this);
        }

        public int GetGroupCount()
        {
            return Floor.Rooms.Count;
        }

        public int GetGroupIndex(DungeonCell Cell)
        {
            return HallShares.GetRoom(Cell);
        }

        // What a room, and the halls that go with it, are built like.
        public DungeonTheme GetTheme(int GroupIndex)
        {
            return Floor.RoomDetails[GroupIndex].Theme;
        }

        public DungeonTheme GetTheme(DungeonCell Cell)
        {
            return GetTheme(GetGroupIndex(Cell));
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
            return GetRoomCeiling(Cell.RoomId);
        }

        // -1 for the halls.
        public float GetRoomCeiling(int RoomId)
        {
            if (RoomId >= 0 && ArrayHighRoom[RoomId])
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

        // The sides where the open cells meet the rock.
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

        // Whether the ground of the cell ends at the edge of higher ground on the side, except where its steps climb it. The ground before a slanted wall counts too.
        bool HasLedge(Point Cell, DungeonSides.Sides Side)
        {
            DungeonCell LowCell = Ground.GetGroundCell(Cell);
            DungeonCell HighCell = Ground.GetGroundCell(Cell + DungeonSides.GetOutward(Side));
            if (LowCell == null || HighCell == null || GetLevel(HighCell) <= GetLevel(LowCell))
            {
                return false;
            }

            DungeonCell FloorCell = Floor.At(Cell.X, Cell.Y);
            return !IsStep(FloorCell) || GetClimbSide(FloorCell) != Side;
        }

        // Whether the raised cell ends at a ledge on the side, seen from the lower ground.
        public bool EndsAtLedge(DungeonCell RaisedCell, DungeonSides.Sides Side)
        {
            return HasLedge(new Point(RaisedCell.X, RaisedCell.Y) + DungeonSides.GetOutward(Side), DungeonSides.GetOpposite(Side));
        }

        // The sides where a cell looks at the edge of higher ground.
        public DungeonSides GetLedgeSides()
        {
            DungeonSides Marks = new DungeonSides(Floor.Width, Floor.Height);
            foreach (DungeonCell LowCell in Floor.Cells)
            {
                Point Cell = new Point(LowCell.X, LowCell.Y);
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (HasLedge(Cell, Side))
                    {
                        DungeonCell HighCell = Ground.GetGroundCell(Cell + DungeonSides.GetOutward(Side));
                        Marks.Mark(Cell, Side, GetLevel(Ground.GetGroundCell(Cell)), GetLevel(HighCell));
                    }
                }
            }

            return Marks;
        }

        // The sides where a hall or a lower room enters a room, from the height of its ceiling up to the one of the room.
        public DungeonSides GetMouthSides()
        {
            DungeonSides Marks = new DungeonSides(Floor.Width, Floor.Height);
            foreach (DungeonCell RoomCell in Floor.Cells)
            {
                if (!RoomCell.Walkable() || RoomCell.RoomId < 0)
                {
                    continue;
                }

                Point Cell = new Point(RoomCell.X, RoomCell.Y);
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    if (IsOpen(Cell, Side) && IsMouth(GetNeighbor(Cell, Side), RoomCell))
                    {
                        Marks.Mark(Cell, Side, DungeonKit.HallHeight, GetCeiling(RoomCell));
                    }
                }
            }

            return Marks;
        }

        // The sides where a hall goes from one theme to another, seen from the one that builds a frame there. None where neither does.
        public DungeonSides GetThresholdSides()
        {
            DungeonSides Marks = new DungeonSides(Floor.Width, Floor.Height);
            foreach (DungeonCell HallCell in Floor.Cells)
            {
                foreach (DungeonSides.Sides Side in new DungeonSides.Sides[] { DungeonSides.Sides.East, DungeonSides.Sides.South })
                {
                    if (!HallShares.IsThreshold(HallCell, Side) || Floor.HasGate(HallCell) || Floor.HasGate(GetNeighbor(new Point(HallCell.X, HallCell.Y), Side)))
                    {
                        continue;
                    }

                    DungeonCell PastCell = GetNeighbor(new Point(HallCell.X, HallCell.Y), Side);
                    if (GetTheme(HallCell).Masonry.FramesHalls)
                    {
                        Marks.Mark(new Point(HallCell.X, HallCell.Y), Side, DungeonKit.HallHeight, DungeonKit.HallHeight);
                    }
                    else if (GetTheme(PastCell).Masonry.FramesHalls)
                    {
                        Marks.Mark(new Point(PastCell.X, PastCell.Y), DungeonSides.GetOpposite(Side), DungeonKit.HallHeight, DungeonKit.HallHeight);
                    }
                }
            }

            return Marks;
        }

        bool IsMouth(DungeonCell MouthCell, DungeonCell RoomCell)
        {
            return MouthCell.RoomId < 0 || GetCeiling(MouthCell) < GetCeiling(RoomCell);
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

        // A platform whose steps would close the way to a hall, to itself or to a part of its room is left out, and the room stays flat.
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

        // The corners between the flights of steps around a platform stand as high as the platform and are stepped on from the top of the flights: those that can't be walked
        // to, and those people walk around.
        void RaiseCorners(HashSet<DungeonCell> SetWalked)
        {
            foreach (DungeonCell CornerCell in Floor.Cells)
            {
                if (CornerCell.Walkable() && (!SetWalked.Contains(CornerCell) || IsBetweenFlights(CornerCell)))
                {
                    ArrayRiseCount[GetIndex(CornerCell)]++;
                }
            }
        }

        // Whether the ends of two flights to the same platform stand against the cell, with level ground on its other sides.
        bool IsBetweenFlights(DungeonCell CornerCell)
        {
            Point Cell = new Point(CornerCell.X, CornerCell.Y);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                DungeonSides.Sides NextSide = DungeonSides.GetNext(Side);
                DungeonSides.Sides OuterSide = DungeonSides.GetOpposite(NextSide);
                Point OuterCell = Cell + DungeonSides.GetOutward(DungeonSides.GetOpposite(Side));
                bool HasFlights = ClimbsToward(GetNeighbor(Cell, Side), NextSide) && ClimbsToward(GetNeighbor(Cell, NextSide), Side);
                if (HasFlights && IsLevelGround(GetNeighbor(Cell, OuterSide)) && IsLevelGround(Floor.At(OuterCell.X, OuterCell.Y)) && IsLevelGround(GetNeighbor(OuterCell, OuterSide)))
                {
                    return true;
                }
            }

            return false;
        }

        bool ClimbsToward(DungeonCell Step, DungeonSides.Sides Side)
        {
            return Step != null && Step.Walkable() && IsStep(Step) && GetClimbSide(Step) == Side;
        }

        bool IsLevelGround(DungeonCell Ground)
        {
            return Ground != null && Ground.Walkable() && !IsStep(Ground) && ArrayRiseCount[GetIndex(Ground)] == 0;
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

        // A step whose side stands between the cells people walk to and those they can't get to, or null.
        DungeonCell GetClosingStep(HashSet<DungeonCell> SetWalked)
        {
            HashSet<DungeonCell> SetClosed = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            foreach (DungeonCell ClosedCell in Floor.Cells)
            {
                if (ClosedCell.Walkable() && !IsStep(ClosedCell) && !SetWalked.Contains(ClosedCell) && !IsCorner(ClosedCell))
                {
                    SetClosed.Add(ClosedCell);
                    ListReached.Enqueue(ClosedCell);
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

        // Whether the cell is on level ground, in the corner between two flights of steps.
        bool IsCorner(DungeonCell LevelCell)
        {
            Point Cell = new Point(LevelCell.X, LevelCell.Y);
            foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
            {
                if (HasStep(Cell, Side) && HasStep(Cell, DungeonSides.GetNext(Side)))
                {
                    return GetLevel(LevelCell) == 0f;
                }
            }

            return false;
        }

        bool HasStep(Point Cell, DungeonSides.Sides Side)
        {
            return IsOpen(Cell, Side) && IsStep(GetNeighbor(Cell, Side));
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
    }
}
