using System;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// How an item is used (ITEM_ACTION_FLAG, DarkCloud2ItemInfo.ActionFlags).
    /// </summary>
    [Flags]
    public enum DarkCloud2ItemActions
    {
        None = 0,
        Used = 0x1,
        Thrown = 0x2,
        DrunkAsWater = 0x8,
        Eaten = 0x10
    }
}
