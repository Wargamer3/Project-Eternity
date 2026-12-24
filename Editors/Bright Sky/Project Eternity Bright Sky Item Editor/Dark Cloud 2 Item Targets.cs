using System;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// What an item can be used on (ITEM_TARGET_FLAG, DarkCloud2ItemInfo.TargetFlags).
    /// </summary>
    [Flags]
    public enum DarkCloud2ItemTargets
    {
        None = 0,
        Max = 0x2,
        Monica = 0x4,
        Ridepod = 0x8,
        MonsterForm = 0x10,
        Weapon = 0x20
    }
}
