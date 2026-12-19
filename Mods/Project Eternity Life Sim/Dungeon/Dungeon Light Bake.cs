using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Candle light of one dungeon floor, in a grid of voxels. DungeonLightBaker fills it on the GPU, fast or traced, with every flame shadowed by the walls,
    // floors, and ceilings. Bodies, chests, and urns are not in it; the nearest flame's shadow map still darkens behind bodies.
    // The texture's width runs along world X, its height along world Z, and its depth along world Y.
    public class DungeonLightBake
    {
        public const float Step = 8f;

        public readonly Vector3 Origin;
        public readonly int SizeX;
        public readonly int SizeY;
        public readonly int SizeZ;
        // Rgb is the summed candle light that reaches the voxel. Alpha is the sky share, always 1 underground.
        public readonly HalfVector4[] ArrayLight;
        // Xyz sums the direction toward each flame weighted by its strength, w sums the strengths.
        public readonly HalfVector4[] ArrayAim;
        // Traced with bounced light, so the shader needs no stand-in for it.
        public readonly bool Quality;
        // The trace level, as LightTraceSettings numbers it. 0 for the fast bake.
        public readonly int Level;
        // The Max bake's lightmaps of the floor's cells, which they show in place of the volume. Null in the other bakes.
        public readonly BakedLightmap Lightmap;

        public DungeonLightBake(Vector3 Origin, int SizeX, int SizeY, int SizeZ, int Level, BakedLightmap Lightmap)
        {
            this.Lightmap = Lightmap;
            this.Level = Level;
            Quality = Level > 0;
            this.Origin = Origin;
            this.SizeX = SizeX;
            this.SizeY = SizeY;
            this.SizeZ = SizeZ;
            ArrayLight = new HalfVector4[SizeX * SizeY * SizeZ];
            ArrayAim = new HalfVector4[SizeX * SizeY * SizeZ];
        }
    }
}
