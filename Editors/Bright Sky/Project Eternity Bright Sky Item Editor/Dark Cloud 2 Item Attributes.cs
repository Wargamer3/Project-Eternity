using System;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// What can be done with an item (ITEM_ATTRIBUTE, DarkCloud2ItemInfo.Attribute).
    /// </summary>
    [Flags]
    public enum DarkCloud2ItemAttributes
    {
        None = 0,
        CanBeThrownAway = 0x1,
        CanBeSpectrumized = 0x2,
        FishingBait = 0x4,
        GeoramaMaterial = 0x10,
        LimitedPickUp = 0x40
    }
}
