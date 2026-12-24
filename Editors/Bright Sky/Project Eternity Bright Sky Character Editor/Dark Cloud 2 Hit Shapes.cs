using System;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// What a hit of Dark Cloud 2 touches (DAMAGE_SHAPE), as ActionHit.Shape holds it: a sphere around its first position, a capsule to the second
    /// one, and the halfway point of its last move.
    /// </summary>
    [Flags]
    public enum DarkCloud2HitShapes { None = 0, Sphere = 1, Capsule = 2, HalfwayPoint = 4 }
}
