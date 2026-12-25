using System;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// What a hit of Dark Cloud 2 leaves on its target and how it counts its damage, as ActionHit.Status holds it.
    /// </summary>
    [Flags]
    public enum DarkCloud2HitConditions
    {
        None = 0,
        Poison = 0x4,
        Stop = 0x8,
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
