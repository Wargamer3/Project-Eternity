using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds where gates can stand on a floor that is dug, and who is left on which side of them.
    public sealed class DungeonGateFinder
    {
        // A room stays open when its halls go on this long before a gate can stand in them.
        const int MostHallCells = 48;

        readonly DungeonFloor Floor;

        public DungeonGateFinder(DungeonFloor Floor)
        {
            this.Floor = Floor;
        }

        // The nearest gate that can close each way into the room. Empty when one of the ways is too wide, or leads straight to another room.
        public List<DungeonGate> FindAround(int RoomId)
        {
            List<DungeonGate> ListGate = new List<DungeonGate>();
            HashSet<DungeonCell> SetInside = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            foreach (DungeonCell RoomCell in Floor.Cells)
            {
                if (RoomCell.RoomId == RoomId && RoomCell.Walkable())
                {
                    SetInside.Add(RoomCell);
                    ListReached.Enqueue(RoomCell);
                }
            }

            int MostCells = SetInside.Count + MostHallCells;
            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    DungeonCell NextCell = GetNeighbor(Reached, Side);
                    if (!IsWalkable(NextCell) || SetInside.Contains(NextCell))
                    {
                        continue;
                    }

                    DungeonGate Gate = FindAt(NextCell, DungeonSides.GetOpposite(Side));
                    if (Gate != null && !IsOccupied(Gate))
                    {
                        AddGate(ListGate, Gate);
                        continue;
                    }

                    if (NextCell.RoomId >= 0 || SetInside.Count >= MostCells)
                    {
                        return new List<DungeonGate>();
                    }

                    SetInside.Add(NextCell);
                    ListReached.Enqueue(NextCell);
                }
            }

            // Those the way went around are of no use.
            ListGate.RemoveAll(LooseGate => SetInside.Contains(Floor.At(LooseGate.FirstCell.X, LooseGate.FirstCell.Y)));
            return ListGate;
        }

        // The gate across the hall at the cell, that closes off that side. Null where it can't stand: in a room, or where the hall is too wide.
        public DungeonGate FindAt(DungeonCell HallCell, DungeonSides.Sides ClosedSide)
        {
            Point Along = DungeonGate.GetAlong(ClosedSide);
            Point First = new Point(HallCell.X, HallCell.Y);
            while (IsHall(First - Along) && IsWithin(First, HallCell))
            {
                First -= Along;
            }

            int CellCount = 0;
            Point Next = First;
            while (IsHall(Next) && CellCount <= DungeonGate.WidestCells)
            {
                Next += Along;
                CellCount++;
            }

            bool IsWalled = Floor.IsSolid(First.X - Along.X, First.Y - Along.Y) && Floor.IsSolid(Next.X, Next.Y);
            if (CellCount == 0 || CellCount > DungeonGate.WidestCells || !IsWalled)
            {
                return null;
            }

            return new DungeonGate(First, CellCount, ClosedSide);
        }

        // The narrowest gate across the hall at the cell, whichever side it closes off. Null where none can stand between two places.
        public DungeonGate FindAcross(DungeonCell HallCell)
        {
            DungeonGate NarrowestGate = null;
            foreach (DungeonSides.Sides Side in new DungeonSides.Sides[] { DungeonSides.Sides.North, DungeonSides.Sides.East })
            {
                DungeonGate Gate = FindAt(HallCell, Side);
                if (Gate == null || GetCellBehind(Gate) == null || GetCellBehind(Gate.GetTurned()) == null)
                {
                    continue;
                }

                if (NarrowestGate == null || Gate.CellCount < NarrowestGate.CellCount)
                {
                    NarrowestGate = Gate;
                }
            }

            return NarrowestGate;
        }

        // Where people get to from the cell while the gates are closed.
        public HashSet<DungeonCell> GetReachedCells(DungeonCell FirstCell)
        {
            HashSet<DungeonCell> SetReached = new HashSet<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            SetReached.Add(FirstCell);
            ListReached.Enqueue(FirstCell);
            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    DungeonCell NextCell = GetNeighbor(Reached, Side);
                    if (DungeonFloor.CanCross(Reached, NextCell) && !Floor.IsBarred(DungeonFloorLayout.GetCenter(Reached), DungeonFloorLayout.GetCenter(NextCell)) && SetReached.Add(NextCell))
                    {
                        ListReached.Enqueue(NextCell);
                    }
                }
            }

            return SetReached;
        }

        // Whether someone or something already stands where the gate would.
        bool IsOccupied(DungeonGate Gate)
        {
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (Gate.Holds(new Point(WaitingSpawn.X, WaitingSpawn.Y)))
                {
                    return true;
                }
            }

            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (Gate.Holds(new Point(FloorChest.X, FloorChest.Y)))
                {
                    return true;
                }
            }

            return false;
        }

        // The cell right behind the gate.
        public DungeonCell GetCellBehind(DungeonGate Gate)
        {
            foreach (Point GateCell in Gate.GetCells())
            {
                DungeonCell CellBehind = GetNeighbor(Floor.At(GateCell.X, GateCell.Y), Gate.ClosedSide);
                if (IsWalkable(CellBehind))
                {
                    return CellBehind;
                }
            }

            return null;
        }

        static void AddGate(List<DungeonGate> ListGate, DungeonGate NewGate)
        {
            foreach (DungeonGate KnownGate in ListGate)
            {
                if (KnownGate.FirstCell == NewGate.FirstCell && KnownGate.ClosedSide == NewGate.ClosedSide)
                {
                    return;
                }
            }

            ListGate.Add(NewGate);
        }

        // No need to look further along a hall that is too wide anyway.
        static bool IsWithin(Point First, DungeonCell HallCell)
        {
            return Math.Abs(First.X - HallCell.X) + Math.Abs(First.Y - HallCell.Y) < DungeonGate.WidestCells;
        }

        bool IsHall(Point Cell)
        {
            DungeonCell FloorCell = Floor.At(Cell.X, Cell.Y);
            return FloorCell != null && FloorCell.RoomId < 0 && (FloorCell.Role == DungeonRole.Floor || FloorCell.Role == DungeonRole.Door);
        }

        static bool IsWalkable(DungeonCell FloorCell)
        {
            return FloorCell != null && FloorCell.Walkable();
        }

        DungeonCell GetNeighbor(DungeonCell FloorCell, DungeonSides.Sides Side)
        {
            Point Outward = DungeonSides.GetOutward(Side);
            return Floor.At(FloorCell.X + Outward.X, FloorCell.Y + Outward.Y);
        }
    }
}
