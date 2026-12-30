using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Binds baked light volumes to LifeSimModel.fx. The dungeon and the houses never show at once, so they share the same parameters.
    // Each volume's min holds its render-space corner in xyz and its voxel size in w. Its size holds its voxel counts in xyz
    // and, in w, the first depth texel of its slot in the texture. Its info holds in x the brightest lamp light and
    // in y the brightest bounce of the sun, 0 without one, which its full bytes stand for, and in z the share of the sky's light that the ground sent back in
    // the bake, and in w where the lamps of the house are in the table of LampShadowMaps.
    public static class BakedLightParameters
    {
        // More than the houses that are ever shown in detail at once.
        public const int MaxVolumes = 40;

        public static Vector4 Info(StructureLightBake Bake, float LampPlace)
        {
            float GroundShare = 0f;
            if (Bake.Quality)
            {
                GroundShare = StructureLightBaker.GroundShare;
            }

            return new Vector4(Bake.Volume.LightScale, Bake.Volume.SunScale, GroundShare, LampPlace);
        }

        public static void Apply(Effect Shade, int Count, Vector4[] ArrayMin, Vector4[] ArraySize, Vector4[] ArrayInfo, Vector4[] ArrayWallTint, Vector3 TextureSize,
            Texture3D Light, Texture3D Aim, Texture3D SunLight, bool LampsShown)
        {
            if (Count == 0)
            {
                return;
            }

            Shade.Parameters["BakedLamps"].SetValue(System.Convert.ToSingle(LampsShown));
            Shade.Parameters["BakedMin"].SetValue(ArrayMin);
            Shade.Parameters["BakedSize"].SetValue(ArraySize);
            Shade.Parameters["BakedInfo"].SetValue(ArrayInfo);
            Shade.Parameters["BakedWallTint"].SetValue(ArrayWallTint);
            Shade.Parameters["BakedTexture"].SetValue(TextureSize);
            Shade.Parameters["BakedLight"].SetValue(Light);
            Shade.Parameters["BakedAim"].SetValue(Aim);
            Shade.Parameters["BakedSun"].SetValue(SunLight);
            Shade.Parameters["BakedSunWeights"].SetValue(BakedSun.Weights(SkyDraw.SunDirection));
        }

        // The volumes that what is drawn next may stand in, from First up to End: the one of its house, or all of them for what stands free.
        public static void Select(Effect Shade, int First, int End)
        {
            Shade.Parameters["BakedFirst"].SetValue(Convert.ToSingle(First));
            Shade.Parameters["BakedEnd"].SetValue(Convert.ToSingle(End));
        }
    }
}
