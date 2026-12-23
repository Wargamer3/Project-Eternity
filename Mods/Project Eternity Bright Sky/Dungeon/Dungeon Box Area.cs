using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The rectangles of one map part where treasure boxes and monsters can be put down (ITEM_FREE_AREA). Every cell holding the part
    /// offers them, turned by the part's quarter turns and the cell's direction.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonBoxArea
    {
        private int _PartNumber;
        private int _Direction;
        private List<DungeonBoxRect> _ListRect;

        public DungeonBoxArea()
        {
            _PartNumber = 0;
            _Direction = 0;
            _ListRect = new List<DungeonBoxRect>();
        }

        public DungeonBoxArea(BinaryReader BR)
        {
            _ListRect = new List<DungeonBoxRect>();
            _PartNumber = BR.ReadInt32();
            _Direction = BR.ReadInt32();

            int ListRectCount = BR.ReadInt32();
            for (int R = 0; R < ListRectCount; ++R)
            {
                _ListRect.Add(new DungeonBoxRect(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_PartNumber);
            BW.Write(_Direction);

            BW.Write(_ListRect.Count);
            foreach (DungeonBoxRect ActiveRect in _ListRect)
            {
                ActiveRect.Save(BW);
            }
        }

        public override string ToString()
        {
            return "Part " + _PartNumber + ", " + _ListRect.Count + " rectangles";
        }

        #region Properties

        [Category("Area"),
        Description("Map part the rectangles lie on, as the floor layout numbers its cells' parts."),
        DefaultValue(0)]
        public int PartNumber
        {
            get
            {
                return _PartNumber;
            }
            set
            {
                _PartNumber = value;
            }
        }

        [Category("Area"),
        Description("Quarter turns the rectangles are given in, added to the cell's direction."),
        DefaultValue(0)]
        public int Direction
        {
            get
            {
                return _Direction;
            }
            set
            {
                _Direction = value;
            }
        }

        [Browsable(false),
        DisplayName("Rectangles"),
        Category("Area"),
        Description("Where a box or a monster can stand on the part. Each rectangle is one choice, whatever its size.")]
        public List<DungeonBoxRect> ListRect
        {
            get
            {
                return _ListRect;
            }
            set
            {
                _ListRect = value;
            }
        }

        #endregion
    }
}
