using System.Collections;
using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A list of the edited Dark Cloud 2 dungeon. It knows which of its elements name a monster, an item or a group that there is not.
    /// </summary>
    public class DarkCloud2DungeonSource : ElementSource
    {
        private readonly GridDungeonDefinition Dungeon;

        public DarkCloud2DungeonSource(GridDungeonDefinition Dungeon, string GroupName, IList ListElement, bool IsFixed)
            : base(GroupName, ListElement, IsFixed)
        {
            this.Dungeon = Dungeon;
        }

        /// <summary>
        /// A new floor or a new group takes the first number after those there are.
        /// </summary>
        public override object CreateElement()
        {
            if (ListElement == Dungeon.ListFloor)
            {
                int FloorNumber = 0;
                foreach (GridFloorDefinition ActiveFloor in Dungeon.ListFloor)
                {
                    FloorNumber = System.Math.Max(FloorNumber, ActiveFloor.Number);
                }

                return new GridFloorDefinition(FloorNumber + 1);
            }

            if (ListElement == Dungeon.ListTreasureGroup)
            {
                int GroupNumber = 0;
                foreach (DarkCloud2TreasureGroup ActiveGroup in Dungeon.ListTreasureGroup)
                {
                    GroupNumber = System.Math.Max(GroupNumber, ActiveGroup.Number);
                }

                return new DarkCloud2TreasureGroup(GroupNumber + 1);
            }

            return base.CreateElement();
        }

        public override bool IsMissing(object ShownObject)
        {
            GridFloorMonster CheckedMonster = ShownObject as GridFloorMonster;
            if (CheckedMonster != null)
            {
                return !DarkCloud2Names.HasMonster(CheckedMonster.Number);
            }

            DarkCloud2TreasureItem CheckedItem = ShownObject as DarkCloud2TreasureItem;
            if (CheckedItem != null)
            {
                return !DarkCloud2Names.HasItem(CheckedItem.ItemNumber);
            }

            GridFloorDefinition CheckedFloor = ShownObject as GridFloorDefinition;
            if (CheckedFloor != null)
            {
                foreach (int GroupNumber in CheckedFloor.ListTreasureGroupNumber)
                {
                    if (Dungeon.GetTreasureGroup(GroupNumber) == null)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// A floor's Spheda always has its three prizes.
        /// </summary>
        protected override ElementSource CreateChildSource(string ChildGroupName, IList ListChild)
        {
            return new DarkCloud2DungeonSource(Dungeon, ChildGroupName, ListChild, ListChild is List<GridFloorPrize>);
        }
    }
}
