using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// One item number of a Happy Clown present, edited in place in its list and named after the dungeon's script item of that number.
    /// </summary>
    public class ClownItemNumber
    {
        private readonly DungeonDefinition Dungeon;
        private readonly List<int> ListNumber;
        private readonly int NumberIndex;

        public ClownItemNumber(DungeonDefinition Dungeon, List<int> ListNumber, int NumberIndex)
        {
            this.Dungeon = Dungeon;
            this.ListNumber = ListNumber;
            this.NumberIndex = NumberIndex;
        }

        public bool IsKnown()
        {
            return Dungeon.GetScriptItem(ListNumber[NumberIndex]) != null;
        }

        /// <summary>
        /// The number of every script item of the dungeon, in their order.
        /// </summary>
        public List<int> GetListScriptItemNumber()
        {
            List<int> ListScriptItemNumber = new List<int>();
            foreach (DungeonScriptItem ActiveItem in Dungeon.ListScriptItem)
            {
                ListScriptItemNumber.Add(ActiveItem.Number);
            }

            return ListScriptItemNumber;
        }

        /// <summary>
        /// A number followed by the item it stands for, such as "259: Item Bread".
        /// </summary>
        public string GetText(int ItemNumber)
        {
            DungeonBoxItem NamedItem = Dungeon.GetScriptItem(ItemNumber);
            if (NamedItem == null)
            {
                return ItemNumber.ToString();
            }

            return ItemNumber.ToString() + ClownItemNumberConverter.NameSeparator + " " + NamedItem.Kind + " " + NamedItem.Path;
        }

        public override string ToString()
        {
            return GetText(ListNumber[NumberIndex]);
        }

        #region Properties

        [DisplayName("Item"),
        Category("Item"),
        Description("The item the present can hold, among the dungeon's script items. Its refusal chance is the script item's."),
        TypeConverter(typeof(ClownItemNumberConverter))]
        public int Number
        {
            get
            {
                return ListNumber[NumberIndex];
            }
            set
            {
                ListNumber[NumberIndex] = value;
            }
        }

        #endregion
    }
}
