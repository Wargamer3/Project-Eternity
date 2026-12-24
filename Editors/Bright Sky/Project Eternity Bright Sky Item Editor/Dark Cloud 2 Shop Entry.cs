using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// A shop of Dark Cloud 2 as the editor shows it: its name and what it sells through the story.
    /// </summary>
    public class DarkCloud2ShopEntry
    {
        private readonly int _Number;
        private readonly MenuMessageFile Names;
        private readonly MessageGlyphTable Glyphs;
        private readonly List<DarkCloud2ShopGood> _ListGood;

        public DarkCloud2ShopEntry(int Number, MenuMessageFile Names, MessageGlyphTable Glyphs)
        {
            _Number = Number;
            this.Names = Names;
            this.Glyphs = Glyphs;
            _ListGood = new List<DarkCloud2ShopGood>();
        }

        #region Properties

        [Category("Shop"),
        Description("The number the story names the shop by.")]
        public int Number
        {
            get
            {
                return _Number;
            }
        }

        [Category("Shop"),
        Description("The shop's name, at the top of its menu.")]
        public string Name
        {
            get
            {
                return Names.GetText(_Number, Glyphs);
            }
            set
            {
                Names.SetText(_Number, value, Glyphs);
            }
        }

        [Category("Shop"),
        Description("What the shop is paid with.")]
        public DarkCloud2Shop.Currencies Currency
        {
            get
            {
                return DarkCloud2Shop.GetCurrency(_Number);
            }
        }

        [Category("Shop"),
        DisplayName("Goods"),
        Description("What the shop sells, in its order.")]
        public List<DarkCloud2ShopGood> ListGood
        {
            get
            {
                return _ListGood;
            }
        }

        #endregion
    }
}
