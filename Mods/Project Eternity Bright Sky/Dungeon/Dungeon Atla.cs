using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One line of a dungeon's Atla table (AtraAppearData): the Atla, the floor it lies on, and on how many floors it is put when that floor is
    /// not fixed. Floors count from 1; -1 puts it on floors of the upper half (before the centre floor), -2 on floors of the lower half.
    /// The Atla's number is its line in the table: the floors and the event script (_SET_ATRA) name it so.
    /// Below 40 an Atla is a building of the town (AtraPartsGet), from 40 an element (AtraChipGet, element Id - 40). Its name is the town's
    /// message GetAtraMsgNo gives.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonAtla
    {
        public const int UpperFloors = -1;
        public const int LowerFloors = -2;
        public const int FirstElement = 40;

        private int _Id;
        private int _Floor;
        private int _Count;
        private string _Name;

        public DungeonAtla()
        {
            _Id = 0;
            _Floor = UpperFloors;
            _Count = 1;
            _Name = string.Empty;
        }

        public DungeonAtla(int Id, int Floor, int Count, string Name)
        {
            _Id = Id;
            _Floor = Floor;
            _Count = Count;
            _Name = Name;
        }

        public DungeonAtla(BinaryReader BR)
        {
            _Id = BR.ReadInt32();
            _Floor = BR.ReadInt32();
            _Count = BR.ReadInt32();
            _Name = BR.ReadString();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Id);
            BW.Write(_Floor);
            BW.Write(_Count);
            BW.Write(_Name);
        }

        public override string ToString()
        {
            string FloorText = "floor " + _Floor;
            if (_Floor == UpperFloors)
            {
                FloorText = "upper half x" + _Count;
            }
            else if (_Floor == LowerFloors)
            {
                FloorText = "lower half x" + _Count;
            }

            return _Id + ": " + _Name + " (" + FloorText + ")";
        }

        #region Properties

        [Category("Atla"),
        Description("The Atla's number in its town: below 40 a building, from 40 an element."),
        DefaultValue(0)]
        public int Id
        {
            get
            {
                return _Id;
            }
            set
            {
                _Id = value;
            }
        }

        [Category("Atla"),
        Description("The floor it lies on, counted from 1, or -1 for any floor of the upper half and -2 for any floor of the lower half."),
        DefaultValue(UpperFloors)]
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

        [Category("Atla"),
        Description("On how many floors of its half it is put; the first draw of a dungeon spreads them."),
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

        [Category("Atla"),
        Description("The name its pickup message gives."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        #endregion
    }
}
