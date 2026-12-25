using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Goes through a drawn floor the way people do, and opens its gates with the keys it finds.
    public sealed class DungeonKeySurvey
    {
        // Its gates open while people go through.
        readonly DungeonFloor Floor;
        readonly DungeonDrawnKeys Keys;
        readonly DungeonGateFinder Finder;

        public DungeonKeySurvey(DungeonFloor Floor, DungeonDrawnKeys Keys)
        {
            this.Floor = Floor;
            this.Keys = Keys;
            Finder = new DungeonGateFinder(Floor);
        }

        // The gates people come to without a key left to open them, when something lies behind.
        public List<DungeonGate> FindKeylessGates()
        {
            int UsedKeyCount = 0;
            List<DungeonLock> ListClosedLock = GetNextLocks();
            while (ListClosedLock.Count > 0 && CountKeys() > UsedKeyCount)
            {
                GetBestLock(ListClosedLock).IsOpen = true;
                UsedKeyCount++;
                ListClosedLock = GetNextLocks();
            }

            List<DungeonGate> ListKeylessGate = new List<DungeonGate>();
            foreach (DungeonLock ClosedLock in ListClosedLock)
            {
                ListKeylessGate.AddRange(ClosedLock.ListGate);
            }

            return ListKeylessGate;
        }

        // The closed ones people come to, that keep them from some place.
        List<DungeonLock> GetNextLocks()
        {
            HashSet<DungeonCell> SetReached = GetReachedCells();
            List<DungeonLock> ListNextLock = new List<DungeonLock>();
            foreach (DungeonLock FloorLock in Floor.ListLock)
            {
                bool IsReached = false;
                foreach (DungeonGate LockedGate in FloorLock.ListGate)
                {
                    IsReached = IsReached || SetReached.Contains(Floor.At(LockedGate.FirstCell.X, LockedGate.FirstCell.Y));
                }

                if (IsReached && !FloorLock.IsOpen && !SetReached.Contains(Finder.GetCellBehind(FloorLock.ListGate[0])))
                {
                    ListNextLock.Add(FloorLock);
                }
            }

            return ListNextLock;
        }

        // The one with the most keys behind.
        DungeonLock GetBestLock(List<DungeonLock> ListClosedLock)
        {
            DungeonLock BestLock = null;
            int MostKeyCount = -1;
            foreach (DungeonLock ClosedLock in ListClosedLock)
            {
                ClosedLock.IsOpen = true;
                int KeyCount = CountKeys();
                ClosedLock.IsOpen = false;
                if (KeyCount > MostKeyCount)
                {
                    BestLock = ClosedLock;
                    MostKeyCount = KeyCount;
                }
            }

            return BestLock;
        }

        // Those people get to, used or not.
        int CountKeys()
        {
            HashSet<DungeonCell> SetReached = GetReachedCells();
            int KeyCount = 0;
            foreach (DungeonDrawnMark KeeperMark in Keys.ListKeeper)
            {
                if (SetReached.Contains(Floor.At(KeeperMark.Cell.X, KeeperMark.Cell.Y)))
                {
                    KeyCount++;
                }
            }

            return KeyCount;
        }

        HashSet<DungeonCell> GetReachedCells()
        {
            return Finder.GetReachedCells(Floor.At(Floor.EntryX, Floor.EntryY));
        }
    }
}
