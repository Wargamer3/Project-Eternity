using System;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// How a hit of Dark Cloud 2 changes what its target does (DamageHitFlag), as ActionHit.HitFlags holds it.
    /// </summary>
    [Flags]
    public enum DarkCloud2HitFlags { None = 0, Stuns = 1, KnocksDown = 2, NoStagger = 4, HitsThroughGuard = 8, Charged = 16 }
}
