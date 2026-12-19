using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Binds baked light volumes to LifeSimModel.fx. The dungeon and the houses never show at once, so they share the same parameters.
    // Each volume's min holds its render-space corner in xyz and its voxel size in w. Its size holds its voxel counts in xyz
    // and, in w, the first depth texel of its slot in the texture. Its info holds in x the least share of sky light it keeps indoors,
    // and in y 1 when it holds the sun's bounce at BakedSun's hours.
    public static class BakedLightParameters
    {
        public const int MaxVolumes = 8;
        // A fast bake has no bounced light, so a closed room keeps this share of the sky light in its place.
        public const float FastSkyBounce = 0.3f;

        public static Vector4 Info(bool Quality, bool HasSun)
        {
            float SkyFloor = FastSkyBounce;
            if (Quality)
            {
                SkyFloor = 0f;
            }

            return new Vector4(SkyFloor, Convert.ToSingle(HasSun), 0f, 0f);
        }

        public static void Apply(Effect Shade, int Count, Vector4[] ArrayMin, Vector4[] ArraySize, Vector4[] ArrayInfo, Vector3 TextureSize, Texture3D Light, Texture3D Aim, Texture3D SunLight, bool LampsShown)
        {
            float VolumeCount = Count;
            Shade.Parameters["BakedCount"].SetValue(VolumeCount);
            if (Count == 0)
            {
                return;
            }

            Shade.Parameters["BakedLamps"].SetValue(System.Convert.ToSingle(LampsShown));
            Shade.Parameters["BakedMin"].SetValue(ArrayMin);
            Shade.Parameters["BakedSize"].SetValue(ArraySize);
            Shade.Parameters["BakedInfo"].SetValue(ArrayInfo);
            Shade.Parameters["BakedTexture"].SetValue(TextureSize);
            Shade.Parameters["BakedLight"].SetValue(Light);
            Shade.Parameters["BakedAim"].SetValue(Aim);
            Shade.Parameters["BakedSun"].SetValue(SunLight);
            Shade.Parameters["BakedSunWeights"].SetValue(BakedSun.Weights(SkyDraw.SunDirection));
        }
    }
}
