using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the Happy Clown's two presents can hold (PIERO_ITEM_SET): one list for the big present and one for the small one, by game item
    /// number. A dungeon has a set for the floors before its dividing floor and one for the floors from it on (GetPieroItem).
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonClownItemSet
    {
        private DungeonBoxItemSet.BoxItemSetFloors _Floors;
        private List<int> _ListBigItemNumber;
        private List<int> _ListSmallItemNumber;

        public DungeonClownItemSet()
        {
            _Floors = DungeonBoxItemSet.BoxItemSetFloors.EarlyFloors;
            _ListBigItemNumber = new List<int>();
            _ListSmallItemNumber = new List<int>();
        }

        public DungeonClownItemSet(DungeonBoxItemSet.BoxItemSetFloors Floors)
        {
            _Floors = Floors;
            _ListBigItemNumber = new List<int>();
            _ListSmallItemNumber = new List<int>();
        }

        public DungeonClownItemSet(BinaryReader BR)
        {
            _ListBigItemNumber = new List<int>();
            _ListSmallItemNumber = new List<int>();
            _Floors = (DungeonBoxItemSet.BoxItemSetFloors)BR.ReadByte();

            int ListBigItemNumberCount = BR.ReadInt32();
            for (int I = 0; I < ListBigItemNumberCount; ++I)
            {
                _ListBigItemNumber.Add(BR.ReadInt32());
            }

            int ListSmallItemNumberCount = BR.ReadInt32();
            for (int I = 0; I < ListSmallItemNumberCount; ++I)
            {
                _ListSmallItemNumber.Add(BR.ReadInt32());
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Floors);

            BW.Write(_ListBigItemNumber.Count);
            foreach (int ItemNumber in _ListBigItemNumber)
            {
                BW.Write(ItemNumber);
            }

            BW.Write(_ListSmallItemNumber.Count);
            foreach (int ItemNumber in _ListSmallItemNumber)
            {
                BW.Write(ItemNumber);
            }
        }

        public override string ToString()
        {
            return DungeonBoxItemSet.GetFloorsText(_Floors) + ", " + _ListBigItemNumber.Count + " big, " + _ListSmallItemNumber.Count + " small";
        }

        #region Properties

        [Category("Floors"),
        Description("Whether the set is the one of the floors before the dungeon's dividing floor or from it on."),
        DefaultValue(DungeonBoxItemSet.BoxItemSetFloors.EarlyFloors)]
        public DungeonBoxItemSet.BoxItemSetFloors Floors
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

        [Browsable(false),
        DisplayName("Big present"),
        Category("Items"),
        Description("Game numbers of the items the big present can hold, as the dungeon's script items list them.")]
        public List<int> ListBigItemNumber
        {
            get
            {
                return _ListBigItemNumber;
            }
            set
            {
                _ListBigItemNumber = value;
            }
        }

        [Browsable(false),
        DisplayName("Small present"),
        Category("Items"),
        Description("Game numbers of the items the small present can hold, as the dungeon's script items list them.")]
        public List<int> ListSmallItemNumber
        {
            get
            {
                return _ListSmallItemNumber;
            }
            set
            {
                _ListSmallItemNumber = value;
            }
        }

        #endregion
    }
}
