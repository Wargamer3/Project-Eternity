using System;
using System.ComponentModel;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// What the shops ask for an item and give for it during some chapters.
    /// </summary>
    public class DarkCloud2ItemPrice
    {
        private int _ItemNumber;
        private int _BuyPrice;
        private int _SellPrice;
        private int _FirstChapter;
        private int _LastChapter;

        public DarkCloud2ItemPrice()
            : this(0, 0, 0, DarkCloud2ShopFile.FirstChapter, DarkCloud2ShopFile.LastChapter)
        {
        }

        public DarkCloud2ItemPrice(int ItemNumber, int BuyPrice, int SellPrice, int FirstChapter, int LastChapter)
        {
            _ItemNumber = ItemNumber;
            _BuyPrice = BuyPrice;
            _SellPrice = SellPrice;
            _FirstChapter = FirstChapter;
            _LastChapter = LastChapter;
        }

        public bool IsAsked(int Chapter)
        {
            return Chapter >= _FirstChapter && Chapter <= _LastChapter;
        }

        public override string ToString()
        {
            return DarkCloud2Names.GetItemText(_ItemNumber);
        }

        #region Properties

        [Category("Item"),
        TypeConverter(typeof(DarkCloud2ItemNumberConverter)),
        Description("The item. When several lines of a chapter have it, the last one counts.")]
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
        Description("What the shops ask for one: gilda, ABS of the ridepod in the shops of parts, or medals.")]
        public int BuyPrice
        {
            get
            {
                return _BuyPrice;
            }
            set
            {
                _BuyPrice = Math.Max(0, value);
            }
        }

        [Category("Item"),
        Description("What the shops give for one, in gilda. They do not buy an item worth 0. The levels and synth points of a weapon add to it.")]
        public int SellPrice
        {
            get
            {
                return _SellPrice;
            }
            set
            {
                _SellPrice = Math.Max(0, value);
            }
        }

        [Category("Chapters"),
        Description("The first chapter of the story, 1 to 8, of these prices.")]
        public int FirstChapter
        {
            get
            {
                return _FirstChapter;
            }
            set
            {
                _FirstChapter = Math.Clamp(value, DarkCloud2ShopFile.FirstChapter, DarkCloud2ShopFile.LastChapter);
            }
        }

        [Category("Chapters"),
        Description("The last chapter of the story, 1 to 8, of these prices.")]
        public int LastChapter
        {
            get
            {
                return _LastChapter;
            }
            set
            {
                _LastChapter = Math.Clamp(value, DarkCloud2ShopFile.FirstChapter, DarkCloud2ShopFile.LastChapter);
            }
        }

        [Category("Chapters"),
        Browsable(false),
        Description("The chapters in a word.")]
        public string Chapters
        {
            get
            {
                if (_FirstChapter == _LastChapter)
                {
                    return _FirstChapter.ToString();
                }

                return _FirstChapter + " to " + _LastChapter;
            }
        }

        #endregion
    }
}
