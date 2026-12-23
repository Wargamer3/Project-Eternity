using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An item a treasure box may hold: how good it is, from 1 to 100, and how many of it.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DarkCloud2TreasureItem
    {
        private int _ItemNumber;
        private int _Rank;
        private int _Count;

        public DarkCloud2TreasureItem()
            : this(0, 100, 1)
        {
        }

        public DarkCloud2TreasureItem(int ItemNumber, int Rank, int Count)
        {
            _ItemNumber = ItemNumber;
            _Rank = Rank;
            _Count = Count;
        }

        public override string ToString()
        {
            return DarkCloud2Names.GetItemText(_ItemNumber) + " x" + _Count;
        }

        #region Properties

        [Category("Item"),
        Description("The item."),
        DefaultValue(0),
        TypeConverter(typeof(DarkCloud2ItemNumberConverter))]
        public int ItemNumber
        {
            get
            {
                return _ItemNumber;
            }
            set
            {
                _ItemNumber = value;
            }
        }

        [Category("Item"),
        Description("The rank a box asks for: a box wants an item at least this good, or at most when it wants a poor one."),
        DefaultValue(100)]
        public int Rank
        {
            get
            {
                return _Rank;
            }
            set
            {
                _Rank = value;
            }
        }

        [Category("Item"),
        Description("How many of it the box holds."),
        DefaultValue(1)]
        public int Count
        {
            get
            {
                return _Count;
            }
            set
            {
                _Count = value;
            }
        }

        #endregion
    }
}
