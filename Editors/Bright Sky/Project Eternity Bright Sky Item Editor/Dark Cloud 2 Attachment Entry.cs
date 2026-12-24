using System.ComponentModel;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// A crystal, a gem or a coin, with what it gives to the weapon it is fused with.
    /// </summary>
    public class DarkCloud2AttachmentEntry : DarkCloud2ItemEntry
    {
        private readonly DarkCloud2Attachment Attachment;

        public DarkCloud2AttachmentEntry(DarkCloud2ItemInfo Info, MenuMessageFile Messages, MessageGlyphTable Glyphs, DarkCloud2Attachment Attachment)
            : base(Info, Messages, Glyphs)
        {
            this.Attachment = Attachment;
        }

        #region Properties

        [Category("Attachment"),
        Description("What fusing the attachment adds to the weapon: its attack, its durability, then its eight elements.")]
        public int[] ArrayStatus
        {
            get
            {
                return Attachment.ArrayStatus;
            }
        }

        [Category("Attachment"),
        Description("The special abilities the attachment gives the weapon.")]
        public DarkCloud2WeaponSpecials Specials
        {
            get
            {
                return (DarkCloud2WeaponSpecials)Attachment.Special;
            }
            set
            {
                Attachment.Special = (int)value;
            }
        }

        #endregion
    }
}
