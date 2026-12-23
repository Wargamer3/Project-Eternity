using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A group of items the treasure boxes of a dungeon draw from (a GROUP of tbox_d0n.cfg and its ITEM lines).
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DarkCloud2TreasureGroup
    {
        private int _Number;
        private readonly List<DarkCloud2TreasureItem> _ListItem;

        public DarkCloud2TreasureGroup()
            : this(1)
        {
        }

        public DarkCloud2TreasureGroup(int Number)
        {
            _Number = Number;
            _ListItem = new List<DarkCloud2TreasureItem>();
        }

        public override string ToString()
        {
            return "Group " + _Number;
        }

        #region Properties

        [Category("Group"),
        Description("The number the floors name the group by."),
        DefaultValue(1)]
        public int Number
        {
            get
            {
                return _Number;
            }
            set
            {
                _Number = value;
            }
        }

        [Category("Group"),
        DisplayName("Items"),
        Description("The items of the group.")]
        public List<DarkCloud2TreasureItem> ListItem
        {
            get
            {
                return _ListItem;
            }
        }

        #endregion
    }
}
