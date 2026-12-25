using System.ComponentModel;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// An item that has a line in the table of the items' uses.
    /// </summary>
    public class DarkCloud2UsedItemEntry : DarkCloud2ItemEntry
    {
        public DarkCloud2UsedItemEntry(DarkCloud2ItemInfo Info, EditedMessageFile Messages)
            : base(Info, Messages)
        {
        }

        #region Properties

        [Category("Use"),
        Description("How the item is used. What a thrown item does to the monsters is in the script of its effect.")]
        public DarkCloud2ItemActions Actions
        {
            get
            {
                return (DarkCloud2ItemActions)Info.ActionFlags;
            }
            set
            {
                Info.ActionFlags = (int)value;
            }
        }

        [Category("Use"),
        Description("Who or what the item can be used on.")]
        public DarkCloud2ItemTargets Targets
        {
            get
            {
                return (DarkCloud2ItemTargets)Info.TargetFlags;
            }
            set
            {
                Info.TargetFlags = (int)value;
            }
        }

        [Category("Use"),
        Description("What using the item does. A few items do more by their own rule, such as the Fruit of Eden and the Level Up Powder.")]
        public DarkCloud2ItemEffects Effects
        {
            get
            {
                return (DarkCloud2ItemEffects)Info.UseFlags;
            }
            set
            {
                Info.UseFlags = (int)value;
            }
        }

        [Category("Use"),
        Description("The health the item restores, or the energy a core gives the ridepod.")]
        public int Amount
        {
            get
            {
                return Info.ArrayValue[0];
            }
            set
            {
                Info.ArrayValue[0] = value;
            }
        }

        #endregion
    }
}
