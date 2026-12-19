using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An item the dungeon's event script names by its game number: the Treasure Chest Key program 15 looks for and takes, the items the
    /// Happy Clown hands out. The item keeps its refusal chance in the dungeon (ItemSetRateTbl), which the clown's draw also uses.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonScriptItem
    {
        private int _Number;
        private DungeonBoxItem _Item;

        public DungeonScriptItem()
        {
            _Number = 0;
            _Item = new DungeonBoxItem();
        }

        public DungeonScriptItem(int Number, DungeonBoxItem Item)
        {
            _Number = Number;
            _Item = Item;
        }

        public DungeonScriptItem(BinaryReader BR)
        {
            _Number = BR.ReadInt32();
            _Item = new DungeonBoxItem(BR);
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Number);
            _Item.Save(BW);
        }

        public override string ToString()
        {
            return _Number + ": " + _Item;
        }

        #region Properties

        [Category("Item"),
        Description("The item's number in the game, as the script names it."),
        DefaultValue(0)]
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

        [Category("Item"),
        Description("The imported item, attachment or weapon and its refusal chance in the dungeon.")]
        public DungeonBoxItem Item
        {
            get
            {
                return _Item;
            }
            set
            {
                _Item = value;
            }
        }

        #endregion
    }
}
