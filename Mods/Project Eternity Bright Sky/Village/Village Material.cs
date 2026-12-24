using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// PARTS_MATERIAL: an item a village part is made from, and how many of it.
    /// </summary>
    public class VillageMaterial
    {
        private const int FirstMaterial = 210;

        private int _ItemNumber;
        private int _Count;

        public VillageMaterial()
            : this(FirstMaterial, 1)
        {
        }

        public VillageMaterial(int ItemNumber, int Count)
        {
            _ItemNumber = ItemNumber;
            _Count = Count;
        }

        public override string ToString()
        {
            return DarkCloud2Names.GetItemText(_ItemNumber);
        }

        #region Properties

        [Category("Material"),
        TypeConverter(typeof(DarkCloud2ItemNumberConverter)),
        Description("The item the part is made from.")]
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

        [Category("Material"),
        Description("How many of it one part takes.")]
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
