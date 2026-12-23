using System.Collections;
using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// A list of the edited dungeon. It knows which of the dungeon's elements name an item or a monster the game would not find.
    /// </summary>
    public class DungeonElementSource : ElementSource
    {
        private readonly DungeonDefinition Dungeon;

        public DungeonElementSource(DungeonDefinition Dungeon, string GroupName, IList ListElement, bool IsFixed)
            : base(GroupName, ListElement, IsFixed)
        {
            this.Dungeon = Dungeon;
        }

        public override object CreateElement()
        {
            if (ListElement == Dungeon.ListBackFloorMonsterSet)
            {
                return new DungeonMonsterSet(1, DungeonMonsterSet.BackFloorMonsterCount);
            }

            // The only lists of numbers are the Happy Clown's presents.
            if (ListElement is List<int> && Dungeon.ListScriptItem.Count > 0)
            {
                return Dungeon.ListScriptItem[0].Number;
            }

            return base.CreateElement();
        }

        public override object GetShownObject(int ElementIndex)
        {
            List<int> ListItemNumber = ListElement as List<int>;
            if (ListItemNumber != null)
            {
                return new ClownItemNumber(Dungeon, ListItemNumber, ElementIndex);
            }

            return base.GetShownObject(ElementIndex);
        }

        public override bool IsMissing(object ShownObject)
        {
            DungeonBoxItem CheckedItem = GetBoxItem(ShownObject);
            if (CheckedItem != null)
            {
                return !CheckedItem.IsFileFound();
            }

            DungeonMonsterChoice CheckedMonster = ShownObject as DungeonMonsterChoice;
            if (CheckedMonster != null)
            {
                return !CheckedMonster.IsFileFound();
            }

            ClownItemNumber CheckedNumber = ShownObject as ClownItemNumber;
            return CheckedNumber != null && !CheckedNumber.IsKnown();
        }

        /// <summary>
        /// The box item an element is, or the one it numbers for the event script; null for any other element.
        /// </summary>
        public static DungeonBoxItem GetBoxItem(object ShownObject)
        {
            DungeonScriptItem ScriptItem = ShownObject as DungeonScriptItem;
            if (ScriptItem != null)
            {
                return ScriptItem.Item;
            }

            return ShownObject as DungeonBoxItem;
        }

        protected override ElementSource CreateChildSource(string ChildGroupName, IList ListChild)
        {
            return new DungeonElementSource(Dungeon, ChildGroupName, ListChild, false);
        }
    }
}
