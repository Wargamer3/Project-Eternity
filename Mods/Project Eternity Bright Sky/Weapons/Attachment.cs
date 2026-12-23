using System;
using System.IO;
using System.Text;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An attachment put in a weapon slot: what it adds to the weapon's stats and attributes.
    /// </summary>
    public class Attachment
    {
        public enum AttachmentCategories { Element, SynthesisSphere, Stat, Gem, Slayer }

        public const string ContentPath = "Content/Bright Sky/Attachments/";
        public const string FileExtension = ".bsa";

        public readonly string RelativePath;

        private string _Name;
        private string _Description;
        private AttachmentCategories _Category;
        private int _Attack;
        private int _Endurance;
        private int _Speed;
        private int _Magic;
        private WeaponAttributes _Attributes;
        private int _IconIndex;
        private int _BuyPrice;
        private int _SellPrice;

        public Attachment()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _Description = string.Empty;
            _Attributes = new WeaponAttributes();
            _IconIndex = -1;
            _BuyPrice = 0;
            _SellPrice = 0;
        }

        /// <summary>
        /// AttachmentPath is relative to Content/Bright Sky/Attachments, without the extension.
        /// </summary>
        public Attachment(string AttachmentPath)
        {
            RelativePath = AttachmentPath;

            FileStream FS = new FileStream(ContentPath + AttachmentPath + FileExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Load(BR);

            BR.Close();
            FS.Close();
        }

        /// <summary>
        /// A copy of another attachment whose values can then change, as a SynthSphere's do.
        /// </summary>
        public Attachment(Attachment Original)
        {
            RelativePath = Original.RelativePath;
            _Name = Original.Name;
            _Description = Original.Description;
            _Category = Original.Category;
            _Attack = Original.Attack;
            _Endurance = Original.Endurance;
            _Speed = Original.Speed;
            _Magic = Original.Magic;
            _Attributes = new WeaponAttributes();
            _Attributes.CopyFrom(Original.Attributes);
            _IconIndex = Original.IconIndex;
            _BuyPrice = Original.BuyPrice;
            _SellPrice = Original.SellPrice;
        }

        public Attachment(BinaryReader BR)
        {
            RelativePath = string.Empty;
            Load(BR);
        }

        private void Load(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _Category = (AttachmentCategories)BR.ReadByte();
            _Attack = BR.ReadInt32();
            _Endurance = BR.ReadInt32();
            _Speed = BR.ReadInt32();
            _Magic = BR.ReadInt32();
            _Attributes = new WeaponAttributes(BR);
            _IconIndex = BR.ReadInt32();
            _BuyPrice = BR.ReadInt32();
            _SellPrice = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write((byte)_Category);
            BW.Write(_Attack);
            BW.Write(_Endurance);
            BW.Write(_Speed);
            BW.Write(_Magic);
            _Attributes.Save(BW);
            BW.Write(_IconIndex);
            BW.Write(_BuyPrice);
            BW.Write(_SellPrice);
        }

        /// <summary>
        /// The +1 to +3 an attachment that raises a weapon's values shows in the menus: the highest of them, 0 for the other attachments.
        /// </summary>
        [Browsable(false)]
        public int ValueMark
        {
            get
            {
                if (_Category != AttachmentCategories.Stat)
                {
                    return 0;
                }

                return Math.Max(Math.Max(_Attack, _Endurance), Math.Max(_Speed, _Magic));
            }
        }

        #region Properties

        [Category("General"),
        Description("Cell of the weapon and attachment icon sheet (32 by 32 cells, 8 per row), or -1 for none."),
        DefaultValue(-1)]
        public int IconIndex
        {
            get
            {
                return _IconIndex;
            }
            set
            {
                _IconIndex = value;
            }
        }

        [Category("Shop"),
        Description("What a shop asks for it (PriceList's buy_price), in gilda; 0 for nothing."),
        DefaultValue(0)]
        public int BuyPrice
        {
            get
            {
                return _BuyPrice;
            }
            set
            {
                _BuyPrice = value;
            }
        }

        [Category("Shop"),
        Description("What a shop pays for it (PriceList's sell_price), in gilda; a weapon sells for its attachments' prices."),
        DefaultValue(0)]
        public int SellPrice
        {
            get
            {
                return _SellPrice;
            }
            set
            {
                _SellPrice = value;
            }
        }

        [Category("General"),
        Description("Name shown in the menus."),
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

        [Category("General"),
        Description("Text shown under the name in the menus."),
        DefaultValue("")]
        public string Description
        {
            get
            {
                return _Description;
            }
            set
            {
                _Description = value;
            }
        }

        [Category("General"),
        Description("Kind of attachment. Stat attachments and slayers get their value when they drop."),
        DefaultValue(AttachmentCategories.Element)]
        public AttachmentCategories Category
        {
            get
            {
                return _Category;
            }
            set
            {
                _Category = value;
            }
        }

        [Category("Stats"),
        Description("Attack the attachment adds to the weapon."),
        DefaultValue(0)]
        public int Attack
        {
            get
            {
                return _Attack;
            }
            set
            {
                _Attack = value;
            }
        }

        [Category("Stats"),
        Description("Endurance the attachment adds to the weapon."),
        DefaultValue(0)]
        public int Endurance
        {
            get
            {
                return _Endurance;
            }
            set
            {
                _Endurance = value;
            }
        }

        [Category("Stats"),
        Description("Speed the attachment adds to the weapon."),
        DefaultValue(0)]
        public int Speed
        {
            get
            {
                return _Speed;
            }
            set
            {
                _Speed = value;
            }
        }

        [Category("Stats"),
        Description("Magic the attachment adds to the weapon."),
        DefaultValue(0)]
        public int Magic
        {
            get
            {
                return _Magic;
            }
            set
            {
                _Magic = value;
            }
        }

        [Category("Attributes"),
        Description("Elemental attributes and anti-monster values the attachment adds to the weapon.")]
        public WeaponAttributes Attributes
        {
            get
            {
                return _Attributes;
            }
            set
            {
                _Attributes = value;
            }
        }

        #endregion
    }
}
