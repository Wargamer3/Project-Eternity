using System.ComponentModel;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// An item of Dark Cloud 2 as the editor shows it: its line of the item table, its name and its text of the menus.
    /// </summary>
    public class DarkCloud2ItemEntry
    {
        public enum IconSheets { Weapons, Items }

        protected readonly DarkCloud2ItemInfo Info;
        private readonly MenuMessageFile Messages;
        private readonly MessageGlyphTable Glyphs;

        public DarkCloud2ItemEntry(DarkCloud2ItemInfo Info, MenuMessageFile Messages, MessageGlyphTable Glyphs)
        {
            this.Info = Info;
            this.Messages = Messages;
            this.Glyphs = Glyphs;
        }

        #region Properties

        [Category("Item"),
        Description("The number the shops, the treasure boxes and the other tables name the item by.")]
        public int Number
        {
            get
            {
                return Info.ItemNumber;
            }
        }

        [Category("Item"),
        Description("The item's name. The bag shows a weapon or a ridepod part under the name its own file has.")]
        public string Name
        {
            get
            {
                return Info.Name;
            }
            set
            {
                Info.Name = value;
            }
        }

        [Category("Item"),
        Description("What the menus say of the item. {name} is where its name goes; the other words between braces are codes of the game.")]
        public string Description
        {
            get
            {
                return Messages.GetText(Info.MessageNumber + ActionItemMenu.DescriptionMessageBase, Glyphs);
            }
            set
            {
                Messages.SetText(Info.MessageNumber + ActionItemMenu.DescriptionMessageBase, value, Glyphs);
            }
        }

        [Category("Item"),
        Description("The picture the icon is on: the weapons' or the items'.")]
        public IconSheets IconSheet
        {
            get
            {
                return (IconSheets)Info.IconTexture;
            }
            set
            {
                Info.IconTexture = (int)value;
            }
        }

        [Category("Item"),
        Description("The icon's cell on its picture, counted from 0, 8 to a row. -1 for none.")]
        public int IconNumber
        {
            get
            {
                return Info.IconNumber;
            }
            set
            {
                Info.IconNumber = value;
            }
        }

        [Category("Item"),
        Description("The name of the item's model file. That of a weapon or a ridepod part is also the name of its weapon file.")]
        public string ModelName
        {
            get
            {
                return Info.FileName;
            }
            set
            {
                Info.FileName = value;
            }
        }

        [Category("Bag"),
        Description("How many of it one cell of the bag holds.")]
        public int StackCount
        {
            get
            {
                return Info.StackCount;
            }
            set
            {
                Info.StackCount = value;
            }
        }

        [Category("Bag"),
        Description("How many of it the party can hold.")]
        public int Maximum
        {
            get
            {
                return Info.Maximum;
            }
            set
            {
                Info.Maximum = value;
            }
        }

        [Category("Bag"),
        Description("Whether the item can be put in one of the three quick slots.")]
        public bool HasQuickSlot
        {
            get
            {
                return Info.ActiveSet != 0;
            }
            set
            {
                if (value == HasQuickSlot)
                {
                    return;
                }

                Info.ActiveSet = 0;
                if (value)
                {
                    Info.ActiveSet = Info.StackCount;
                }
            }
        }

        [Category("Bag"),
        Description("What can be done with the item. LimitedPickUp: the party does not even pick one up once it holds as many as it can.")]
        public DarkCloud2ItemAttributes Attributes
        {
            get
            {
                return (DarkCloud2ItemAttributes)Info.Attribute;
            }
            set
            {
                Info.Attribute = (int)value;
            }
        }

        #endregion
    }
}
