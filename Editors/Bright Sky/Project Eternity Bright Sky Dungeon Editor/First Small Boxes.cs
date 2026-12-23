using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// The items of the dungeon's first small boxes, shown beside the box item lists of its floors.
    /// </summary>
    public class FirstSmallBoxes
    {
        private readonly DungeonDefinition Dungeon;

        public FirstSmallBoxes(DungeonDefinition Dungeon)
        {
            this.Dungeon = Dungeon;
        }

        public override string ToString()
        {
            return "Every floor, " + Dungeon.ListFirstSmallBoxItem.Count + " items";
        }

        #region Properties

        [Browsable(false),
        DisplayName("Items"),
        Category("Items"),
        Description("What the first small boxes put on a floor hold, in order.")]
        public List<DungeonBoxItem> ListItem
        {
            get
            {
                return Dungeon.ListFirstSmallBoxItem;
            }
            set
            {
                Dungeon.ListFirstSmallBoxItem = value;
            }
        }

        #endregion
    }
}
