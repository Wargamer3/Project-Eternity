using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the prizes of a floor's Spheda (RF_INFO).
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class GridFloorPrize
    {
        private int _ItemNumber;
        private int _Count;

        public GridFloorPrize()
        {
            _ItemNumber = 0;
            _Count = 0;
        }

        public override string ToString()
        {
            if (_ItemNumber == 0)
            {
                return "No prize";
            }

            return DarkCloud2Names.GetItemText(_ItemNumber) + " x" + _Count;
        }

        #region Properties

        [Category("Prize"),
        Description("The item, 0 for none."),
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

        [Category("Prize"),
        Description("How many of it."),
        DefaultValue(0)]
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
