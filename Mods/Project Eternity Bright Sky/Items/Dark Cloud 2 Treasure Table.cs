using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the treasure boxes of a dungeon hold: an item drawn from the groups of the floor.
    /// </summary>
    public class DarkCloud2TreasureTable
    {
        /// <summary>
        /// PickupRandomItem draws until an item suits; here the last item drawn is kept after this many.
        /// </summary>
        private const int PickTries = 1000;

        private readonly GridDungeonDefinition Definition;

        public DarkCloud2TreasureTable(GridDungeonDefinition Definition)
        {
            this.Definition = Definition;
        }

        /// <summary>
        /// PickupRandomItem: an item of a random group of the floor, ranked at least Value, or at most -Value when it is negative; the rank asked
        /// for stops at the highest of the floor (PickupRandomItemCheckMax). Null for a floor the table does not list.
        /// </summary>
        public DarkCloud2TreasureItem GetRandomItem(int FloorNumber, int Value, Random TreasureRandom)
        {
            GridFloorDefinition TreasureFloor = Definition.GetFloor(FloorNumber);
            if (TreasureFloor == null)
            {
                return null;
            }

            int HighestRank = 0;
            List<List<DarkCloud2TreasureItem>> ListFloorGroup = new List<List<DarkCloud2TreasureItem>>();
            foreach (int GroupNumber in TreasureFloor.ListTreasureGroupNumber)
            {
                DarkCloud2TreasureGroup FloorGroup = Definition.GetTreasureGroup(GroupNumber);
                if (FloorGroup != null && FloorGroup.ListItem.Count > 0)
                {
                    ListFloorGroup.Add(FloorGroup.ListItem);
                    foreach (DarkCloud2TreasureItem ActiveItem in FloorGroup.ListItem)
                    {
                        HighestRank = Math.Max(HighestRank, ActiveItem.Rank);
                    }
                }
            }

            if (ListFloorGroup.Count == 0)
            {
                return null;
            }

            bool IsHigherWanted = Value >= 0;
            int Rank = Math.Min(Math.Abs(Value), HighestRank);
            DarkCloud2TreasureItem Picked = null;
            for (int T = 0; T < PickTries; ++T)
            {
                List<DarkCloud2TreasureItem> ListItem = ListFloorGroup[TreasureRandom.Next(ListFloorGroup.Count)];
                Picked = ListItem[TreasureRandom.Next(ListItem.Count)];
                if ((IsHigherWanted && Picked.Rank >= Rank) || (!IsHigherWanted && Picked.Rank <= Rank))
                {
                    return Picked;
                }
            }

            return Picked;
        }
    }
}
