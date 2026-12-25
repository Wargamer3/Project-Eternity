using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Hangs the gates drawn on a floor. Each one closes off the side people get to last, and those around the same part open together.
    public sealed class DungeonDrawnGates
    {
        readonly DungeonFloor Floor;
        readonly DungeonGateFinder Finder;
        // By the cells they stand on. The side they close off is chosen last.
        readonly Dictionary<DungeonCell, DungeonGate> DicGateByCell;

        public DungeonDrawnGates(DungeonDrawnFloor Drawn, DungeonFloor Floor)
        {
            this.Floor = Floor;
            Finder = new DungeonGateFinder(Floor);
            DicGateByCell = new Dictionary<DungeonCell, DungeonGate>();
            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                if (FloorMark.Kind == DungeonDrawnMark.Kinds.Gate)
                {
                    AddGate(Finder.FindAcross(Floor.At(FloorMark.Cell.X, FloorMark.Cell.Y)));
                }
            }
        }

        // Those drawn where none can stand are left out.
        public void Hang()
        {
            // They are all needed to tell the parts they close off.
            DungeonLock FirstLock = new DungeonLock(GetHungGates());
            Floor.ListLock.Add(FirstLock);
            List<DungeonLock> ListPartLock = new List<DungeonLock>();
            List<HashSet<DungeonCell>> ListPart = new List<HashSet<DungeonCell>>();
            foreach (DungeonGate HungGate in FirstLock.ListGate)
            {
                DungeonCell CellBehind = Finder.GetCellBehind(HungGate);
                int PartIndex = ListPart.FindIndex(ClosedPart => ClosedPart.Contains(CellBehind));
                if (PartIndex < 0)
                {
                    PartIndex = ListPart.Count;
                    ListPart.Add(Finder.GetReachedCells(CellBehind));
                    ListPartLock.Add(new DungeonLock(new List<DungeonGate>()));
                }

                ListPartLock[PartIndex].ListGate.Add(HungGate);
            }

            Floor.ListLock.Remove(FirstLock);
            Floor.ListLock.AddRange(ListPartLock);
        }

        void AddGate(DungeonGate DrawnGate)
        {
            if (DrawnGate == null || DicGateByCell.ContainsKey(Floor.At(DrawnGate.FirstCell.X, DrawnGate.FirstCell.Y)))
            {
                return;
            }

            foreach (Point GateCell in DrawnGate.GetCells())
            {
                DicGateByCell[Floor.At(GateCell.X, GateCell.Y)] = DrawnGate;
            }
        }

        List<DungeonGate> GetHungGates()
        {
            Dictionary<DungeonCell, int> DicGateCountByCell = GetGateCounts();
            List<DungeonGate> ListHungGate = new List<DungeonGate>();
            foreach (DungeonGate DrawnGate in new HashSet<DungeonGate>(DicGateByCell.Values))
            {
                DungeonGate TurnedGate = DrawnGate.GetTurned();
                DungeonCell CellBehind = Finder.GetCellBehind(DrawnGate);
                DungeonCell OtherCell = Finder.GetCellBehind(TurnedGate);
                bool ClosesBehind = IsReachedLater(CellBehind, OtherCell, DicGateCountByCell);
                if (ClosesBehind && IsHallBetweenGates(CellBehind) && GetGateCount(OtherCell, DicGateCountByCell) > 0)
                {
                    ClosesBehind = false;
                }
                else if (!ClosesBehind && IsHallBetweenGates(OtherCell) && GetGateCount(CellBehind, DicGateCountByCell) > 0)
                {
                    ClosesBehind = true;
                }

                if (ClosesBehind)
                {
                    ListHungGate.Add(DrawnGate);
                }
                else
                {
                    ListHungGate.Add(TurnedGate);
                }
            }

            return ListHungGate;
        }

        // Through more gates, or else further from the stairs.
        bool IsReachedLater(DungeonCell FirstCell, DungeonCell SecondCell, Dictionary<DungeonCell, int> DicGateCountByCell)
        {
            int FirstGateCount = GetGateCount(FirstCell, DicGateCountByCell);
            int SecondGateCount = GetGateCount(SecondCell, DicGateCountByCell);
            if (FirstGateCount != SecondGateCount)
            {
                return FirstGateCount > SecondGateCount;
            }

            int[] ArrayDistance = DungeonGenerator.Distances(Floor);
            return ArrayDistance[FirstCell.Y * Floor.Width + FirstCell.X] >= ArrayDistance[SecondCell.Y * Floor.Width + SecondCell.X];
        }

        // Whether there is no room there before the next gates: these gates close the rooms on both ends of the hall, and not the hall.
        bool IsHallBetweenGates(DungeonCell FirstCell)
        {
            List<DungeonCell> ListFirstCell = new List<DungeonCell>();
            ListFirstCell.Add(FirstCell);
            Dictionary<DungeonCell, int> DicCountByPartCell = new Dictionary<DungeonCell, int>();
            CountCells(ListFirstCell, 0, DicCountByPartCell);
            foreach (DungeonCell PartCell in DicCountByPartCell.Keys)
            {
                if (PartCell.RoomId >= 0)
                {
                    return false;
                }
            }

            return true;
        }

        // None where nobody gets to.
        static int GetGateCount(DungeonCell FloorCell, Dictionary<DungeonCell, int> DicGateCountByCell)
        {
            int GateCount;
            DicGateCountByCell.TryGetValue(FloorCell, out GateCount);
            return GateCount;
        }

        // How many gates people go through to get to each cell.
        Dictionary<DungeonCell, int> GetGateCounts()
        {
            Dictionary<DungeonCell, int> DicGateCountByCell = new Dictionary<DungeonCell, int>();
            List<DungeonCell> ListFirstCell = new List<DungeonCell>();
            ListFirstCell.Add(Floor.At(Floor.EntryX, Floor.EntryY));
            int GateCount = 0;
            while (ListFirstCell.Count > 0)
            {
                ListFirstCell = CountCells(ListFirstCell, GateCount, DicGateCountByCell);
                GateCount++;
            }

            return DicGateCountByCell;
        }

        // Returns the cells of the gates people come to from there.
        List<DungeonCell> CountCells(List<DungeonCell> ListFirstCell, int GateCount, Dictionary<DungeonCell, int> DicGateCountByCell)
        {
            List<DungeonCell> ListGateCell = new List<DungeonCell>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            foreach (DungeonCell FirstCell in ListFirstCell)
            {
                if (DicGateCountByCell.TryAdd(FirstCell, GateCount))
                {
                    ListReached.Enqueue(FirstCell);
                }
            }

            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    Point Outward = DungeonSides.GetOutward(Side);
                    DungeonCell NextCell = Floor.At(Reached.X + Outward.X, Reached.Y + Outward.Y);
                    if (!DungeonFloor.CanCross(Reached, NextCell))
                    {
                        continue;
                    }

                    if (IsAnotherGate(Reached, NextCell))
                    {
                        ListGateCell.Add(NextCell);
                    }
                    else if (DicGateCountByCell.TryAdd(NextCell, GateCount))
                    {
                        ListReached.Enqueue(NextCell);
                    }
                }
            }

            return ListGateCell;
        }

        bool IsAnotherGate(DungeonCell Reached, DungeonCell NextCell)
        {
            DungeonGate ReachedGate;
            DungeonGate NextGate;
            DicGateByCell.TryGetValue(Reached, out ReachedGate);
            DicGateByCell.TryGetValue(NextCell, out NextGate);
            return NextGate != null && NextGate != ReachedGate;
        }
    }
}
