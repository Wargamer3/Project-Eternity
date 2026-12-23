using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One item a treasure box can hold: an item, an attachment or a weapon, and the chance out of 100 that it is turned down when drawn
    /// (ItemSetRateTbl). A small box holds items and attachments, a large box weapons. The dungeon's Map and Magical Crystal are items the
    /// game never puts in the bag: taking them only lets the map or the crystal work (BtEquipMap, BtEquipMasuisyou). An item or attachment
    /// rises from its box as the model ITEM_NAME_TBL_NEW names for it; a weapon as the model its character holds.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonBoxItem
    {
        public enum BoxItemKinds { Item, Attachment, Weapon, Map, MagicalCrystal }

        private BoxItemKinds _Kind;
        private string _Path;
        private string _ModelPath;
        private int _RefusalRate;

        public DungeonBoxItem()
        {
            _Kind = BoxItemKinds.Item;
            _Path = string.Empty;
            _ModelPath = string.Empty;
            _RefusalRate = 0;
        }

        public DungeonBoxItem(BoxItemKinds Kind, string Path, int RefusalRate)
        {
            _Kind = Kind;
            _Path = Path;
            _ModelPath = string.Empty;
            _RefusalRate = RefusalRate;
        }

        public DungeonBoxItem(BoxItemKinds Kind, string Path, string ModelPath, int RefusalRate)
        {
            _Kind = Kind;
            _Path = Path;
            _ModelPath = ModelPath;
            _RefusalRate = RefusalRate;
        }

        public DungeonBoxItem(BinaryReader BR)
        {
            _Kind = (BoxItemKinds)BR.ReadByte();
            _Path = BR.ReadString();
            _ModelPath = BR.ReadString();
            _RefusalRate = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Kind);
            BW.Write(_Path);
            BW.Write(_ModelPath);
            BW.Write(_RefusalRate);
        }

        /// <summary>
        /// The content folder the paths of a kind are relative to. The Map and the Magical Crystal are items.
        /// </summary>
        public static string GetContentPath(BoxItemKinds Kind)
        {
            switch (Kind)
            {
                case BoxItemKinds.Attachment:
                    return Attachment.ContentPath;

                case BoxItemKinds.Weapon:
                    return Weapon.ContentPath;

                default:
                    return Item.ContentPath;
            }
        }

        public static string GetFileExtension(BoxItemKinds Kind)
        {
            switch (Kind)
            {
                case BoxItemKinds.Attachment:
                    return Attachment.FileExtension;

                case BoxItemKinds.Weapon:
                    return Weapon.FileExtension;

                default:
                    return Item.FileExtension;
            }
        }

        /// <summary>
        /// Whether the item, attachment or weapon the path names is in the content.
        /// </summary>
        public bool IsFileFound()
        {
            return _Path.Length > 0 && File.Exists(GetContentPath(_Kind) + _Path + GetFileExtension(_Kind));
        }

        public override string ToString()
        {
            string ItemText = _Kind + " " + _Path;
            if (_Path.Length == 0)
            {
                ItemText = _Kind + " without a path";
            }

            if (_RefusalRate > 0)
            {
                ItemText += " (refused " + _RefusalRate + "%)";
            }

            return ItemText;
        }

        #region Properties

        [Category("Item"),
        Description("Whether the path names an item, an attachment or a weapon, or the dungeon's Map or Magical Crystal (an item kept out of the bag)."),
        DefaultValue(BoxItemKinds.Item)]
        public BoxItemKinds Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Item"),
        Description("The item, attachment or weapon, relative to its own content folder and without the extension (Toan/Baselard for a weapon)."),
        DefaultValue(""),
        TypeConverter(typeof(DungeonBoxItemPathConverter))]
        public string Path
        {
            get
            {
                return _Path;
            }
            set
            {
                _Path = value;
            }
        }

        [Category("Item"),
        Description("The game's model of an item or attachment, such as dun/item/main_data/chicken, shown rising from its box. Empty for a weapon,"
            + " which shows the model its character holds, and for an item without a model."),
        DefaultValue("")]
        public string ModelPath
        {
            get
            {
                return _ModelPath;
            }
            set
            {
                _ModelPath = value;
            }
        }

        [Category("Item"),
        Description("Chance out of 100 that the item is turned down when a box draws it; the box then draws again. A weapon the party already holds once"
            + " has 10 less, twice or more 20 less."),
        DefaultValue(0)]
        public int RefusalRate
        {
            get
            {
                return _RefusalRate;
            }
            set
            {
                _RefusalRate = value;
            }
        }

        #endregion
    }
}
