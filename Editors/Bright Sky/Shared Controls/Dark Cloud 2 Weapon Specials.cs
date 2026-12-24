using System;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// The bits of the special abilities a weapon and its hits have (WEAPON_SPECIAL_FLAG), as Weapon.Special and ActionHit.Status hold them.
    /// </summary>
    [Flags]
    public enum DarkCloud2WeaponSpecials
    {
        None = 0,
        Wealth = 0x1,
        LessMoney = 0x2,
        Poison = 0x4,
        Stop = 0x8,
        Steal = 0x10,
        MoreWear = 0x20,
        LessWear = 0x40,
        DrainHP = 0x80,
        RegenerateHP = 0x100,
        StrongerForHP = 0x200,
        Critical = 0x400,
        AbsUp = 0x800,
        DamageByMaximumHP = 0x1000,
        HalvesHP = 0x2000,
        Stone = 0x8000,
        Goo = 0x10000,
        Curse = 0x20000,
        HolyWater = 0x40000,
        BadgeDrop = 0x80000,
        Thirst = 0x100000
    }
}
