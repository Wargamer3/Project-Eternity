using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Closes the way to the stairs down of a floor the game made and, on some floors, one more room. Every key is hidden where people get to with the gates closed.
    public sealed class DungeonLocksmith
    {
        // One floor out of this many has another closed room.
        const int ClosedRoomEvery = 2;

        readonly DungeonFloor Floor;
        readonly DungeonGateFinder Finder;
        readonly Random Dice;

        public DungeonLocksmith(DungeonFloor Floor, int Seed)
        {
            this.Floor = Floor;
            Finder = new DungeonGateFinder(Floor);
            Dice = new Random(Seed);
        }

        // Once everyone waits and every chest stands where they do.
        public void Close()
        {
            DungeonCell EntryCell = Floor.At(Floor.EntryX, Floor.EntryY);
            if (Floor.DownX >= 0)
            {
                CloseExit(EntryCell);
            }

            if (Dice.Next(ClosedRoomEvery) == 0)
            {
                CloseOneRoom(EntryCell);
            }
        }

        // One of the creatures people get to has the key.
        void CloseExit(DungeonCell EntryCell)
        {
            DungeonLock ExitLock = AddLock(Floor.At(Floor.DownX, Floor.DownY).RoomId, EntryCell);
            if (ExitLock == null)
            {
                return;
            }

            List<DungeonSpawn> ListKeeper = GetKeepers(Finder.GetReachedCells(EntryCell));
            if (ListKeeper.Count == 0)
            {
                Floor.ListLock.Remove(ExitLock);
                return;
            }

            ListKeeper[Dice.Next(ListKeeper.Count)].HoldsKey = true;
        }

        // A room worth opening, that nobody goes through on the way to another. Its key is in a chest people get to, or else with a creature.
        void CloseOneRoom(DungeonCell EntryCell)
        {
            List<int> ListRoomId = new List<int>();
            for (int R = 0; R < Floor.Rooms.Count; R++)
            {
                if (IsWorthClosing(R))
                {
                    ListRoomId.Add(R);
                }
            }

            while (ListRoomId.Count > 0)
            {
                int RoomId = ListRoomId[Dice.Next(ListRoomId.Count)];
                ListRoomId.Remove(RoomId);
                int ReachedRoomCount = CountRooms(Finder.GetReachedCells(EntryCell));
                DungeonLock RoomLock = AddLock(RoomId, EntryCell);
                if (RoomLock == null)
                {
                    continue;
                }

                HashSet<DungeonCell> SetReached = Finder.GetReachedCells(EntryCell);
                if (CountRooms(SetReached) == ReachedRoomCount - 1 && HidesKey(SetReached))
                {
                    return;
                }

                Floor.ListLock.Remove(RoomLock);
            }
        }

        // The key that opens the exit stays where people get to it.
        bool HidesKey(HashSet<DungeonCell> SetReached)
        {
            List<DungeonObject> ListChest = new List<DungeonObject>();
            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                if (SetReached.Contains(Floor.At(FloorChest.X, FloorChest.Y)))
                {
                    ListChest.Add(FloorChest);
                }
            }

            if (ListChest.Count > 0)
            {
                ListChest[Dice.Next(ListChest.Count)].HoldsKey = true;
                return true;
            }

            List<DungeonSpawn> ListKeeper = GetKeepers(SetReached);
            if (ListKeeper.Count == 0)
            {
                return false;
            }

            ListKeeper[Dice.Next(ListKeeper.Count)].HoldsKey = true;
            return true;
        }

        // Null when the room can't be closed.
        DungeonLock AddLock(int RoomId, DungeonCell EntryCell)
        {
            if (RoomId < 0 || RoomId == EntryCell.RoomId)
            {
                return null;
            }

            List<DungeonGate> ListGate = Finder.FindAround(RoomId);
            if (ListGate.Count == 0)
            {
                return null;
            }

            DungeonLock NewLock = new DungeonLock(ListGate);
            RemoveHiddenGates(NewLock, EntryCell);
            Floor.ListLock.Add(NewLock);
            return NewLock;
        }

        // The gates that lead further on from the closed room stand in nobody's way, even once the other locks are open.
        void RemoveHiddenGates(DungeonLock NewLock, DungeonCell EntryCell)
        {
            foreach (DungeonLock FloorLock in Floor.ListLock)
            {
                FloorLock.IsOpen = true;
            }

            Floor.ListLock.Add(NewLock);
            HashSet<DungeonCell> SetReached = Finder.GetReachedCells(EntryCell);
            Floor.ListLock.Remove(NewLock);
            NewLock.ListGate.RemoveAll(LockedGate => !SetReached.Contains(Floor.At(LockedGate.FirstCell.X, LockedGate.FirstCell.Y)));
            foreach (DungeonLock FloorLock in Floor.ListLock)
            {
                FloorLock.IsOpen = false;
            }
        }

        // A chest or a captive waits there, and no creature.
        bool IsWorthClosing(int RoomId)
        {
            bool HoldsSomething = false;
            foreach (DungeonObject FloorChest in Floor.Objects)
            {
                HoldsSomething = HoldsSomething || Floor.At(FloorChest.X, FloorChest.Y).RoomId == RoomId;
            }

            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (Floor.At(WaitingSpawn.X, WaitingSpawn.Y).RoomId != RoomId)
                {
                    continue;
                }

                if (WaitingSpawn.Kind == DungeonPersonKind.Monster)
                {
                    return false;
                }

                HoldsSomething = HoldsSomething || WaitingSpawn.Kind == DungeonPersonKind.Captive;
            }

            return HoldsSomething && Floor.At(Floor.EntryX, Floor.EntryY).RoomId != RoomId && (Floor.DownX < 0 || Floor.At(Floor.DownX, Floor.DownY).RoomId != RoomId);
        }

        // The creatures people get to, in the rooms where nobody has a key yet: those of a room become one group.
        List<DungeonSpawn> GetKeepers(HashSet<DungeonCell> SetReached)
        {
            HashSet<int> SetKeyRoomId = new HashSet<int>();
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                if (WaitingSpawn.HoldsKey)
                {
                    SetKeyRoomId.Add(Floor.At(WaitingSpawn.X, WaitingSpawn.Y).RoomId);
                }
            }

            List<DungeonSpawn> ListKeeper = new List<DungeonSpawn>();
            foreach (DungeonSpawn WaitingSpawn in Floor.Spawns)
            {
                DungeonCell WaitingCell = Floor.At(WaitingSpawn.X, WaitingSpawn.Y);
                if (WaitingSpawn.Kind == DungeonPersonKind.Monster && SetReached.Contains(WaitingCell) && !SetKeyRoomId.Contains(WaitingCell.RoomId))
                {
                    ListKeeper.Add(WaitingSpawn);
                }
            }

            return ListKeeper;
        }

        static int CountRooms(HashSet<DungeonCell> SetReached)
        {
            HashSet<int> SetRoomId = new HashSet<int>();
            foreach (DungeonCell Reached in SetReached)
            {
                if (Reached.RoomId >= 0)
                {
                    SetRoomId.Add(Reached.RoomId);
                }
            }

            return SetRoomId.Count;
        }
    }
}
