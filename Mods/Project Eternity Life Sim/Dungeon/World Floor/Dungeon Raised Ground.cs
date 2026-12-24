using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which room the rock under each raised cell goes with. The world only looks for the raised floors of a building that has steps, so a raised room without any goes with the
    // room whose steps lead to it.
    public sealed class DungeonRaisedGround
    {
        readonly DungeonFloorPlan Plan;
        // The rooms with steps of their own.
        readonly HashSet<int> SetClimbedGroup;
        readonly Dictionary<DungeonCell, int> DicGroupByCell;

        public DungeonRaisedGround(DungeonFloorPlan Plan)
        {
            this.Plan = Plan;
            SetClimbedGroup = new HashSet<int>();
            DicGroupByCell = new Dictionary<DungeonCell, int>();
            Queue<DungeonCell> ListReached = new Queue<DungeonCell>();
            foreach (DungeonCell StepCell in Plan.Floor.Cells)
            {
                if (StepCell.Walkable() && Plan.IsStep(StepCell))
                {
                    int GroupIndex = Plan.GetGroupIndex(StepCell);
                    SetClimbedGroup.Add(GroupIndex);
                    ReachNextCells(StepCell, GroupIndex, ListReached);
                }
            }

            while (ListReached.Count > 0)
            {
                DungeonCell Reached = ListReached.Dequeue();
                ReachNextCells(Reached, DicGroupByCell[Reached], ListReached);
            }
        }

        public int GetGroupIndex(DungeonCell RaisedCell)
        {
            int GroupIndex = Plan.GetGroupIndex(RaisedCell);
            if (SetClimbedGroup.Contains(GroupIndex))
            {
                return GroupIndex;
            }

            return DicGroupByCell[RaisedCell];
        }

        void ReachNextCells(DungeonCell From, int GroupIndex, Queue<DungeonCell> ListReached)
        {
            foreach (DungeonCell NextCell in Plan.GetNextCells(From))
            {
                if (Plan.GetLevel(NextCell) > 0f && !DicGroupByCell.ContainsKey(NextCell))
                {
                    DicGroupByCell.Add(NextCell, GroupIndex);
                    ListReached.Enqueue(NextCell);
                }
            }
        }
    }
}
