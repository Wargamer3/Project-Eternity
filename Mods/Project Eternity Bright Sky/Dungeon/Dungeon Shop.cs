using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An item shop of the game by its number (ItemShopList2, 0 to 17): the goods it sells, in the order its board shows them. A town's talk
    /// opens one by that number (EdSetShopNo, ShopNoInput below 100); what each costs is the goods' own buy price.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonShop
    {
        private int _Number;
        private List<DungeonBoxItem> _ListGoods;

        public DungeonShop()
        {
            _Number = 0;
            _ListGoods = new List<DungeonBoxItem>();
        }

        public DungeonShop(int Number)
        {
            _Number = Number;
            _ListGoods = new List<DungeonBoxItem>();
        }

        public DungeonShop(BinaryReader BR)
        {
            _ListGoods = new List<DungeonBoxItem>();
            _Number = BR.ReadInt32();
            int ListGoodsCount = BR.ReadInt32();
            for (int G = 0; G < ListGoodsCount; ++G)
            {
                _ListGoods.Add(new DungeonBoxItem(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Number);
            BW.Write(_ListGoods.Count);
            foreach (DungeonBoxItem ActiveGoods in _ListGoods)
            {
                ActiveGoods.Save(BW);
            }
        }

        public override string ToString()
        {
            return "Shop " + _Number + ": " + _ListGoods.Count + " goods";
        }

        #region Properties

        [Category("Shop"),
        Description("The shop's number in the game, as a talk names it (talk_messages[0] on a shop row)."),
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

        [Browsable(false),
        DisplayName("Goods"),
        Category("Shop"),
        Description("What the shop sells, in its board's order.")]
        public List<DungeonBoxItem> ListGoods
        {
            get
            {
                return _ListGoods;
            }
            set
            {
                _ListGoods = value;
            }
        }

        #endregion
    }
}
