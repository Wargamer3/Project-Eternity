using System;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// The conditions that never take hold of a monster of Dark Cloud 2, as Monster.ConditionResists holds them.
    /// </summary>
    [Flags]
    public enum DarkCloud2ResistedConditions { None = 0, Poison = 0x4, Stop = 0x8, Stone = 0x8000, Goo = 0x10000 }
}
