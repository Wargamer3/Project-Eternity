using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The items the treasure boxes of some floors can hold (ITEM_PUT_SET): one floor's own list, or the list of the floors before the
    /// dungeon's dividing floor, or of the floors from it on, used by the floors without a list of their own.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonBoxItemSet
    {
        public enum BoxItemSetFloors { OneFloor, EarlyFloors, LateFloors }

        private BoxItemSetFloors _Floors;
        private int _Floor;
        private List<DungeonBoxItem> _ListItem;

        public DungeonBoxItemSet()
        {
            _Floors = BoxItemSetFloors.OneFloor;
            _Floor = 1;
            _ListItem = new List<DungeonBoxItem>();
        }

        public DungeonBoxItemSet(BoxItemSetFloors Floors, int Floor)
        {
            _Floors = Floors;
            _Floor = Floor;
            _ListItem = new List<DungeonBoxItem>();
        }

        public DungeonBoxItemSet(BinaryReader BR)
        {
            _ListItem = new List<DungeonBoxItem>();
            _Floors = (BoxItemSetFloors)BR.ReadByte();
            _Floor = BR.ReadInt32();

            int ListItemCount = BR.ReadInt32();
            for (int I = 0; I < ListItemCount; ++I)
            {
                _ListItem.Add(new DungeonBoxItem(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Floors);
            BW.Write(_Floor);

            BW.Write(_ListItem.Count);
            foreach (DungeonBoxItem ActiveItem in _ListItem)
            {
                ActiveItem.Save(BW);
            }
        }

        /// <summary>
        /// The floors a list is for, as the editor shows them.
        /// </summary>
        public static string GetFloorsText(BoxItemSetFloors Floors)
        {
            switch (Floors)
            {
                case BoxItemSetFloors.EarlyFloors:
                    return "Early floors";

                case BoxItemSetFloors.LateFloors:
                    return "Late floors";

                default:
                    return "One floor";
            }
        }

        public override string ToString()
        {
            if (_Floors == BoxItemSetFloors.OneFloor)
            {
                return "Floor " + _Floor + ", " + _ListItem.Count + " items";
            }

            return GetFloorsText(_Floors) + ", " + _ListItem.Count + " items";
        }

        #region Properties

        [Category("Floors"),
        Description("Whether the list is one floor's own, or the one of the floors before or from the dungeon's dividing floor."),
        DefaultValue(BoxItemSetFloors.OneFloor)]
        public BoxItemSetFloors Floors
        {
            get
            {
                return _Floors;
            }
            set
            {
                _Floors = value;
            }
        }

        [Category("Floors"),
        Description("The floor, counted from 1, whose own list this is. Only read for a single floor's list."),
        DefaultValue(1)]
        public int Floor
        {
            get
            {
                return _Floor;
            }
            set
            {
                _Floor = value;
            }
        }

        [Browsable(false),
        DisplayName("Items"),
        Category("Items"),
        Description("The items, attachments and weapons a box can hold. A small box draws among the items and attachments, a large box among the weapons.")]
        public List<DungeonBoxItem> ListItem
        {
            get
            {
                return _ListItem;
            }
            set
            {
                _ListItem = value;
            }
        }

        #endregion
    }
}
