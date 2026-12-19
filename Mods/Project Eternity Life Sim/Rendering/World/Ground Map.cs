using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A chunk's baked ground light, seen from above: Resolution texels a side, a texel center every TexelUnits from the chunk's corner.
    // ArrayLight holds the lamps' light in rgb and the share of sky the ground sees in alpha; ArraySun the sun's bounce at BakedSun's
    // hours; ArrayTint the red and blue of the sky's light and of the sun's bounce, as BakedLightmap holds them. Fingerprint is the one
    // of the scene it was traced from.
    public class GroundMap
    {
        public readonly int Resolution;
        public readonly float TexelUnits;
        public readonly ulong Fingerprint;
        public readonly HalfVector4[] ArrayLight;
        public readonly HalfVector4[] ArraySun;
        public readonly HalfVector4[] ArrayTint;

        public GroundMap(int Resolution, float TexelUnits, ulong Fingerprint)
        {
            this.Resolution = Resolution;
            this.TexelUnits = TexelUnits;
            this.Fingerprint = Fingerprint;
            ArrayLight = new HalfVector4[Resolution * Resolution];
            ArraySun = new HalfVector4[Resolution * Resolution];
            ArrayTint = new HalfVector4[Resolution * Resolution];
        }
    }
}
