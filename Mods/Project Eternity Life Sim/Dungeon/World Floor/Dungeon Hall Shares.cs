using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Says which room each hall is built with: the one it is the shortest walk from, so a room and the halls that leave it are built, lit and drawn together. Where a hall goes from
    // one theme to another, the line between the two is moved to where it runs straight across the hall.
    public sealed class DungeonHallShares
    {
        // A hall wider than this has no such place.
        const int WidestHall = 4;
        // How many cells the line moves at most.
        const int FarthestMove = 8;

        static readonly DungeonSides.Sides[] ArrayLineSide = new DungeonSides.Sides[] { DungeonSides.Sides.East, DungeonSides.Sides.South };

        readonly DungeonFloor Floor;
        // By cell. -1 for rock.
        readonly int[] ArrayRoom;

        public DungeonHallShares(DungeonFloor Floor)
        {
            this.Floor = Floor;
            ArrayRoom = new int[Floor.Cells.Length];
            ShareHalls();
            foreach (DungeonCell HallCell in Floor.Cells)
            {
                foreach (DungeonSides.Sides Side in ArrayLineSide)
                {
                    if (ChangesTheme(HallCell, Side) && !IsStraight(HallCell, Side))
                    {
                        MoveLine(HallCell, Side);
                    }
                }
            }
        }

        public int GetRoom(DungeonCell Cell)
        {
            return ArrayRoom[Cell.Y * Floor.Width + Cell.X];
        }

        // Whether two themes meet on this side of the cell, along a line that runs straight across the hall from rock to rock.
        public bool IsThreshold(DungeonCell HallCell, DungeonSides.Sides Side)
        {
            return ChangesTheme(HallCell, Side) && IsStraight(HallCell, Side);
        }

        void ShareHalls()
        {
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            foreach (DungeonCell FloorCell in Floor.Cells)
            {
                SetRoom(FloorCell, -1);
                if (FloorCell.Walkable() && FloorCell.RoomId >= 0)
                {
                    SetRoom(FloorCell, FloorCell.RoomId);
                    ListReached.Enqueue(FloorCell);
                }
            }

            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    DungeonCell NextCell = GetNeighbor(Reached, Side);
                    if (NextCell != null && NextCell.Walkable() && GetRoom(NextCell) < 0)
                    {
                        SetRoom(NextCell, GetRoom(Reached));
                        ListReached.Enqueue(NextCell);
                    }
                }
            }
        }

        bool ChangesTheme(DungeonCell HallCell, DungeonSides.Sides Side)
        {
            DungeonCell NextCell = GetNeighbor(HallCell, Side);
            return IsHall(HallCell) && IsHall(NextCell) && GetTheme(HallCell) != GetTheme(NextCell);
        }

        // Whether the two themes meet all along the line past this side of the cell.
        bool IsStraight(DungeonCell HallCell, DungeonSides.Sides Side)
        {
            List<DungeonCell> ListLineCell = GetLine(HallCell, Side);
            foreach (DungeonCell LineCell in ListLineCell)
            {
                if (GetTheme(LineCell) != GetTheme(HallCell) || GetTheme(GetNeighbor(LineCell, Side)) != GetTheme(GetNeighbor(HallCell, Side)))
                {
                    return false;
                }
            }

            return ListLineCell.Count > 0;
        }

        // The cells before the line that runs past this side of the cell, when it goes from rock to rock across a hall. Empty when it doesn't.
        List<DungeonCell> GetLine(DungeonCell HallCell, DungeonSides.Sides Side)
        {
            List<DungeonCell> ListLineCell = new List<DungeonCell>();
            DungeonCell FirstCell = HallCell;
            while (IsHall(FirstCell) && IsHall(GetNeighbor(FirstCell, Side)))
            {
                ListLineCell.Add(FirstCell);
                FirstCell = GetNeighbor(FirstCell, DungeonSides.GetPrevious(Side));
            }

            DungeonCell LastCell = GetNeighbor(HallCell, DungeonSides.GetNext(Side));
            while (IsHall(LastCell) && IsHall(GetNeighbor(LastCell, Side)))
            {
                ListLineCell.Add(LastCell);
                LastCell = GetNeighbor(LastCell, DungeonSides.GetNext(Side));
            }

            if (ListLineCell.Count > WidestHall || !IsRock(FirstCell, Side) || !IsRock(LastCell, Side))
            {
                ListLineCell.Clear();
            }

            return ListLineCell;
        }

        // Whether there is rock on both sides of the line where it ends.
        bool IsRock(DungeonCell EndCell, DungeonSides.Sides Side)
        {
            return !EndCell.Walkable() && !GetNeighbor(EndCell, Side).Walkable();
        }

        // Tries the nearest places first.
        void MoveLine(DungeonCell HallCell, DungeonSides.Sides Side)
        {
            DungeonTheme FirstTheme = GetTheme(HallCell);
            DungeonTheme SecondTheme = GetTheme(GetNeighbor(HallCell, Side));
            Dictionary<DungeonCell, int> DicMoveByCell = new Dictionary<DungeonCell, int>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            DicMoveByCell.Add(HallCell, 0);
            ListReached.Enqueue(HallCell);
            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                foreach (DungeonSides.Sides LineSide in ArrayLineSide)
                {
                    List<DungeonCell> ListLineCell = GetLine(Reached, LineSide);
                    if (ListLineCell.Count > 0 && (SetLine(ListLineCell, LineSide, FirstTheme, SecondTheme) || SetLine(ListLineCell, LineSide, SecondTheme, FirstTheme)))
                    {
                        return;
                    }
                }

                foreach (DungeonSides.Sides NextSide in Enum.GetValues<DungeonSides.Sides>())
                {
                    DungeonCell NextCell = GetNeighbor(Reached, NextSide);
                    if (IsHall(NextCell) && DicMoveByCell[Reached] < FarthestMove && DicMoveByCell.TryAdd(NextCell, DicMoveByCell[Reached] + 1))
                    {
                        ListReached.Enqueue(NextCell);
                    }
                }
            }
        }

        // Has one theme before the line and the other past it. False, and nothing changes, when a room of the wrong theme is on either side.
        bool SetLine(List<DungeonCell> ListLineCell, DungeonSides.Sides Side, DungeonTheme ThemeBefore, DungeonTheme ThemePast)
        {
            List<DungeonCell> ListPastCell = new List<DungeonCell>();
            foreach (DungeonCell LineCell in ListLineCell)
            {
                ListPastCell.Add(GetNeighbor(LineCell, Side));
            }

            int RoomBefore = GetNearestRoom(ListLineCell, ListPastCell);
            int RoomPast = GetNearestRoom(ListPastCell, ListLineCell);
            if (RoomBefore < 0 || RoomPast < 0 || Floor.RoomDetails[RoomBefore].Theme != ThemeBefore || Floor.RoomDetails[RoomPast].Theme != ThemePast)
            {
                return false;
            }

            List<DungeonCell> ListStrayBefore = new List<DungeonCell>();
            List<DungeonCell> ListStrayPast = new List<DungeonCell>();
            if (!FindStrays(ListLineCell, ListPastCell, ThemePast, ListStrayBefore) || !FindStrays(ListPastCell, ListLineCell, ThemeBefore, ListStrayPast))
            {
                return false;
            }

            foreach (DungeonCell StrayCell in ListStrayBefore)
            {
                SetRoom(StrayCell, RoomBefore);
            }

            foreach (DungeonCell StrayCell in ListStrayPast)
            {
                SetRoom(StrayCell, RoomPast);
            }

            return true;
        }

        // The first room on the way from these cells that doesn't go through the closed ones. -1 when there is none.
        int GetNearestRoom(List<DungeonCell> ListFirstCell, List<DungeonCell> ListClosedCell)
        {
            HashSet<DungeonCell> SetReached = new HashSet<DungeonCell>(ListClosedCell);
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>(ListFirstCell);
            SetReached.UnionWith(ListFirstCell);
            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                if (Reached.RoomId >= 0)
                {
                    return Reached.RoomId;
                }

                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    DungeonCell NextCell = GetNeighbor(Reached, Side);
                    if (NextCell != null && NextCell.Walkable() && SetReached.Add(NextCell))
                    {
                        ListReached.Enqueue(NextCell);
                    }
                }
            }

            return -1;
        }

        // Adds the cells of the hall that have the theme and go on from the first ones without the closed ones. False when they lead to a room of that theme.
        bool FindStrays(List<DungeonCell> ListFirstCell, List<DungeonCell> ListClosedCell, DungeonTheme StrayTheme, List<DungeonCell> ListStrayCell)
        {
            HashSet<DungeonCell> SetReached = new HashSet<DungeonCell>(ListClosedCell);
            foreach (DungeonCell FirstCell in ListFirstCell)
            {
                if (GetTheme(FirstCell) == StrayTheme && SetReached.Add(FirstCell))
                {
                    ListStrayCell.Add(FirstCell);
                }
            }

            for (int S = 0; S < ListStrayCell.Count; S++)
            {
                foreach (DungeonSides.Sides Side in Enum.GetValues<DungeonSides.Sides>())
                {
                    DungeonCell NextCell = GetNeighbor(ListStrayCell[S], Side);
                    if (NextCell == null || !NextCell.Walkable() || GetTheme(NextCell) != StrayTheme || !SetReached.Add(NextCell))
                    {
                        continue;
                    }

                    if (NextCell.RoomId >= 0)
                    {
                        return false;
                    }

                    ListStrayCell.Add(NextCell);
                }
            }

            return true;
        }

        bool IsHall(DungeonCell Cell)
        {
            return Cell != null && Cell.Walkable() && Cell.RoomId < 0;
        }

        DungeonTheme GetTheme(DungeonCell OpenCell)
        {
            return Floor.RoomDetails[GetRoom(OpenCell)].Theme;
        }

        void SetRoom(DungeonCell Cell, int RoomId)
        {
            ArrayRoom[Cell.Y * Floor.Width + Cell.X] = RoomId;
        }

        DungeonCell GetNeighbor(DungeonCell Cell, DungeonSides.Sides Side)
        {
            Point Neighbor = new Point(Cell.X, Cell.Y) + DungeonSides.GetOutward(Side);
            return Floor.At(Neighbor.X, Neighbor.Y);
        }
    }
}
