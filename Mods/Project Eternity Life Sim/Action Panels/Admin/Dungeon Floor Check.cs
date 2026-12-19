using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Checks one dungeon floor: the way back to the surface or the floor above, the stairs down, and whether chests and occupants can be
    // reached. Distances are walked from the entry as the dungeon dressing walks them, with chest cells counted as reachable.
    sealed class DungeonFloorCheck
    {
        public readonly List<DungeonIssue> ListIssues;
        readonly Queue<DungeonCell> QueuePending;
        int[] ArrayDistance;
        DungeonFloor DistanceFloor;

        public DungeonFloorCheck()
        {
            ListIssues = new List<DungeonIssue>();
            QueuePending = new Queue<DungeonCell>();
        }

        public void Clear()
        {
            ListIssues.Clear();
            DistanceFloor = null;
        }

        // How many steps a cell is from the entry, or -1 when it cannot be reached. The walk is redone when the floor changes.
        public int GetDistance(DungeonFloor Floor, int X, int Y)
        {
            if (DistanceFloor != Floor)
            {
                WalkFromEntry(Floor);
            }
            if (Floor.At(X, Y) == null)
            {
                return -1;
            }
            return ArrayDistance[Y * Floor.Width + X];
        }

        void WalkFromEntry(DungeonFloor Floor)
        {
            DistanceFloor = Floor;
            ArrayDistance = new int[Floor.Cells.Length];
            Array.Fill(ArrayDistance, -1);
            DungeonCell Entry = Floor.At(Floor.EntryX, Floor.EntryY);
            if (Entry == null || !Entry.Walkable())
            {
                return;
            }
            QueuePending.Clear();
            QueuePending.Enqueue(Entry);
            ArrayDistance[Entry.Y * Floor.Width + Entry.X] = 0;
            while (QueuePending.Count > 0)
            {
                DungeonCell Current = QueuePending.Dequeue();
                AddNeighbour(Floor, Current, Current.X + 1, Current.Y);
                AddNeighbour(Floor, Current, Current.X - 1, Current.Y);
                AddNeighbour(Floor, Current, Current.X, Current.Y + 1);
                AddNeighbour(Floor, Current, Current.X, Current.Y - 1);
            }
        }

        void AddNeighbour(DungeonFloor Floor, DungeonCell Current, int X, int Y)
        {
            DungeonCell Next = Floor.At(X, Y);
            if (!DungeonFloor.CanCross(Current, Next) || ArrayDistance[Next.Y * Floor.Width + Next.X] >= 0)
            {
                return;
            }
            ArrayDistance[Next.Y * Floor.Width + Next.X] = ArrayDistance[Current.Y * Floor.Width + Current.X] + 1;
            QueuePending.Enqueue(Next);
        }

        public void Run(DungeonRun Run, DungeonFloor Floor)
        {
            ListIssues.Clear();
            WalkFromEntry(Floor);
            DungeonCell Entry = Floor.At(Floor.EntryX, Floor.EntryY);
            Point EntryCell = new Point(Floor.EntryX, Floor.EntryY);
            if (Entry == null || !Entry.Walkable())
            {
                ListIssues.Add(new DungeonIssue("The entry is not on open floor.", EntryCell));
                return;
            }
            if (Floor.Index == 0)
            {
                CheckReturnPath(Floor, Entry, EntryCell);
            }
            else
            {
                CheckUpStair(Run, Floor);
            }
            CheckDownStair(Run, Floor);
            if (!DungeonObjects.Traversable(Floor))
            {
                ListIssues.Add(new DungeonIssue("Chests cut off part of the floor.", EntryCell));
            }
            CheckChests(Floor);
            CheckOccupants(Floor);
        }

        // The first floor's entry is the stair back to the surface stair that opened this dungeon.
        void CheckReturnPath(DungeonFloor Floor, DungeonCell Entry, Point EntryCell)
        {
            if (!Floor.EntryLeaves || Entry.Role != DungeonRole.StairUp)
            {
                ListIssues.Add(new DungeonIssue("The entry does not lead back to the surface.", EntryCell));
            }
        }

        void CheckUpStair(DungeonRun Run, DungeonFloor Floor)
        {
            Point UpCell = new Point(Floor.UpX, Floor.UpY);
            DungeonCell Up = Floor.At(Floor.UpX, Floor.UpY);
            if (Up == null || Up.Role != DungeonRole.StairUp)
            {
                ListIssues.Add(new DungeonIssue("There is no stair up to floor " + Floor.Index + ".", UpCell));
                return;
            }
            if (ArrayDistance[Up.Y * Floor.Width + Up.X] < 0)
            {
                ListIssues.Add(new DungeonIssue("The stair up cannot be reached from the entry.", UpCell));
            }
            DungeonFloor Above;
            if (Run.Floors.TryGetValue(Floor.Index - 1, out Above) && (Above.DownX != Floor.UpX || Above.DownY != Floor.UpY))
            {
                ListIssues.Add(new DungeonIssue("The stair up does not line up with floor " + Floor.Index + "'s stair down.", UpCell));
            }
        }

        void CheckDownStair(DungeonRun Run, DungeonFloor Floor)
        {
            if (Floor.Index >= Run.FloorCount - 1)
            {
                return;
            }
            Point DownCell = new Point(Floor.DownX, Floor.DownY);
            DungeonCell Down = Floor.At(Floor.DownX, Floor.DownY);
            if (Down == null || Down.Role != DungeonRole.StairDown)
            {
                ListIssues.Add(new DungeonIssue("There is no stair down to floor " + (Floor.Index + 2) + ".", new Point(Floor.EntryX, Floor.EntryY)));
                return;
            }
            if (ArrayDistance[Down.Y * Floor.Width + Down.X] < 0)
            {
                ListIssues.Add(new DungeonIssue("The stair down cannot be reached from the entry.", DownCell));
            }
        }

        void CheckChests(DungeonFloor Floor)
        {
            for (int C = 0; C < Floor.Objects.Count; C++)
            {
                DungeonObject Chest = Floor.Objects[C];
                Point ChestCell = new Point(Chest.X, Chest.Y);
                DungeonCell Cell = Floor.At(Chest.X, Chest.Y);
                if (Cell == null || !Cell.Walkable())
                {
                    ListIssues.Add(new DungeonIssue("A chest stands inside a wall.", ChestCell));
                    continue;
                }
                if (ArrayDistance[Chest.Y * Floor.Width + Chest.X] < 0)
                {
                    ListIssues.Add(new DungeonIssue("A chest cannot be reached.", ChestCell));
                }
                if (Cell.Role == DungeonRole.StairUp || Cell.Role == DungeonRole.StairDown)
                {
                    ListIssues.Add(new DungeonIssue("A chest blocks a stair.", ChestCell));
                }
                for (int O = C + 1; O < Floor.Objects.Count; O++)
                {
                    if (Floor.Objects[O].X == Chest.X && Floor.Objects[O].Y == Chest.Y)
                    {
                        ListIssues.Add(new DungeonIssue("Two chests share a cell.", ChestCell));
                    }
                }
            }
        }

        void CheckOccupants(DungeonFloor Floor)
        {
            foreach (DungeonSpawn FloorOccupant in Floor.Spawns)
            {
                if (FloorOccupant.Body != null && FloorOccupant.Body.CurrentHP <= 0)
                {
                    continue;
                }
                Point OccupantCell = new Point(FloorOccupant.X, FloorOccupant.Y);
                DungeonCell Cell = Floor.At(FloorOccupant.X, FloorOccupant.Y);
                if (Cell == null || !Cell.Walkable())
                {
                    ListIssues.Add(new DungeonIssue(FloorOccupant.Name + " stands inside a wall.", OccupantCell));
                    continue;
                }
                if (ArrayDistance[FloorOccupant.Y * Floor.Width + FloorOccupant.X] < 0)
                {
                    ListIssues.Add(new DungeonIssue(FloorOccupant.Name + " cannot be reached.", OccupantCell));
                }
                if (DungeonObjects.Occupied(Floor, Cell))
                {
                    ListIssues.Add(new DungeonIssue(FloorOccupant.Name + " stands on a chest.", OccupantCell));
                }
            }
        }
    }
}
