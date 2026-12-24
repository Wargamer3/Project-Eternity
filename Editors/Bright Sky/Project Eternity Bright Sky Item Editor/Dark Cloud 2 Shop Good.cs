using System;
using System.ComponentModel;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// An item a shop sells during some chapters.
    /// </summary>
    public class DarkCloud2ShopGood
    {
        private int _ItemNumber;
        private int _FirstChapter;
        private int _LastChapter;

        public DarkCloud2ShopGood()
            : this(0, DarkCloud2ShopFile.FirstChapter, DarkCloud2ShopFile.LastChapter)
        {
        }

        public DarkCloud2ShopGood(int ItemNumber, int FirstChapter, int LastChapter)
        {
            _ItemNumber = ItemNumber;
            _FirstChapter = FirstChapter;
            _LastChapter = LastChapter;
        }

        public bool IsSold(int Chapter)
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
        Description("The item the shop sells. It costs what the Prices tab asks for it.")]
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

        [Category("Chapters"),
        Description("The first chapter of the story, 1 to 8, the shop sells it in.")]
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
        Description("The last chapter of the story, 1 to 8, the shop sells it in.")]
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
