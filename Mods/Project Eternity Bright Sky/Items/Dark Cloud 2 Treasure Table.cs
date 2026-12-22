using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// TRESURE_BOX_FLOOR_INFO: what the treasure boxes of a dungeon may hold (dungeon/cfg_file/tbox_d0n.cfg): groups of items (GROUP then its
    /// ITEM lines of item, rank and count) and the groups of each floor (FLOOR, its number, its count of groups and the groups).
    /// </summary>
    public class DarkCloud2TreasureTable
    {
        /// <summary>
        /// PickupRandomItem draws until an item suits; here the last item drawn is kept after this many.
        /// </summary>
        private const int PickTries = 1000;
        private const int ItemArgumentCount = 3;

        private readonly Dictionary<int, List<DarkCloud2TreasureItem>> DicItemByGroup;
        private readonly Dictionary<int, List<int>> DicGroupByFloor;

        public DarkCloud2TreasureTable(int Dungeon, List<string> ListLoadError)
        {
            DicItemByGroup = new Dictionary<int, List<DarkCloud2TreasureItem>>();
            DicGroupByFloor = new Dictionary<int, List<int>>();
            string TablePath = BrightSky2Content.GetTreasureTablePath(Dungeon);
            if (!File.Exists(TablePath))
            {
                ListLoadError.Add("Missing " + TablePath);
                return;
            }

            List<DarkCloud2TreasureItem> ListItem = new List<DarkCloud2TreasureItem>();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(Encoding.Latin1.GetString(File.ReadAllBytes(TablePath))))
            {
                if (ActiveStatement.Tag == "GROUP")
                {
                    ListItem = new List<DarkCloud2TreasureItem>();
                    DicItemByGroup[ActiveStatement.GetInteger(0)] = ListItem;
                }
                else if (ActiveStatement.Tag == "ITEM")
                {
                    for (int A = 0; A + ItemArgumentCount <= ActiveStatement.ListArgument.Count; A += ItemArgumentCount)
                    {
                        ListItem.Add(new DarkCloud2TreasureItem(ActiveStatement.GetInteger(A), ActiveStatement.GetInteger(A + 1), ActiveStatement.GetInteger(A + 2)));
                    }
                }
                else if (ActiveStatement.Tag == "FLOOR")
                {
                    List<int> ListGroup = new List<int>();
                    int GroupCount = ActiveStatement.GetInteger(1);
                    for (int G = 0; G < GroupCount && 2 + G < ActiveStatement.ListArgument.Count; ++G)
                    {
                        ListGroup.Add(ActiveStatement.GetInteger(2 + G));
                    }

                    DicGroupByFloor[ActiveStatement.GetInteger(0)] = ListGroup;
                }
            }
        }

        /// <summary>
        /// PickupRandomItem: an item of a random group of the floor, ranked at least Value, or at most -Value when it is negative; the rank asked
        /// for stops at the highest of the floor (PickupRandomItemCheckMax). Null for a floor the table does not list.
        /// </summary>
        public DarkCloud2TreasureItem GetRandomItem(int FloorNumber, int Value, Random TreasureRandom)
        {
            List<int> ListGroup;
            if (!DicGroupByFloor.TryGetValue(FloorNumber, out ListGroup))
            {
                return null;
            }

            int HighestRank = 0;
            List<List<DarkCloud2TreasureItem>> ListFloorGroup = new List<List<DarkCloud2TreasureItem>>();
            foreach (int GroupNumber in ListGroup)
            {
                List<DarkCloud2TreasureItem> ListItem;
                if (DicItemByGroup.TryGetValue(GroupNumber, out ListItem) && ListItem.Count > 0)
                {
                    ListFloorGroup.Add(ListItem);
                    foreach (DarkCloud2TreasureItem ActiveItem in ListItem)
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
