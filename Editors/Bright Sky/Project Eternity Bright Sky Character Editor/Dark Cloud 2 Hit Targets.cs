using System;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// Whom a hit of Dark Cloud 2 can touch (DAMAGE_TARGET), as ActionHit.Target holds it.
    /// </summary>
    [Flags]
    public enum DarkCloud2HitTargets { None = 0, OtherSide = 1, Players = 2, Monsters = 4 }
}
