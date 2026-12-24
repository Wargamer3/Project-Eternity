using System;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// What using an item does (ITEM_USE_FLAG, DarkCloud2ItemInfo.UseFlags).
    /// </summary>
    [Flags]
    public enum DarkCloud2ItemEffects
    {
        None = 0,
        RestoresHP = 0x100,
        Repairs = 0x400,
        FillsAbs = 0x1000,
        Stops = 0x4000,
        CuresStop = 0x8000,
        Poisons = 0x10000,
        CuresPoison = 0x20000,
        Curses = 0x40000,
        CuresCurse = 0x80000,
        Slows = 0x100000,
        CuresSlow = 0x200000,
        GivesPower = 0x400000,
        CuresAll = 0x800000,
        Petrifies = 0x2000000,
        CuresStone = 0x4000000,
        MakesThirsty = 0x8000000,
        CuresThirst = 0x10000000
    }
}
