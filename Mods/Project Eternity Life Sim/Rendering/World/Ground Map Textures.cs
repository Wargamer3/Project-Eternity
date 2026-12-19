using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A ground map on the GPU, for Height Triplanar.fx.
    public sealed class GroundMapTextures : IDisposable
    {
        public readonly GroundMap Map;
        readonly Texture2D Light;
        readonly Texture2D Sun;
        readonly Texture2D Tint;

        public GroundMapTextures(GraphicsDevice Device, GroundMap Map)
        {
            this.Map = Map;
            Light = new Texture2D(Device, Map.Resolution, Map.Resolution, false, SurfaceFormat.HalfVector4);
            Light.SetData(Map.ArrayLight);
            Sun = new Texture2D(Device, Map.Resolution, Map.Resolution, false, SurfaceFormat.HalfVector4);
            Sun.SetData(Map.ArraySun);
            Tint = new Texture2D(Device, Map.Resolution, Map.Resolution, false, SurfaceFormat.HalfVector4);
            Tint.SetData(Map.ArrayTint);
        }

        // GroundMapScale turns a point of the chunk's frame into map coordinates: xz times x, plus y.
        public void Apply(Effect Shade)
        {
            float Scale = 1f / (Map.TexelUnits * Map.Resolution);
            Shade.Parameters["GroundMapEnabled"].SetValue(1f);
            Shade.Parameters["GroundMapScale"].SetValue(new Vector2(Scale, 0.5f / Map.Resolution));
            Shade.Parameters["GroundMapLight"].SetValue(Light);
            Shade.Parameters["GroundMapSun"].SetValue(Sun);
            Shade.Parameters["GroundMapTint"].SetValue(Tint);
            Shade.Parameters["GroundMapSunWeights"].SetValue(BakedSun.Weights(SkyDraw.SunDirection));
            Shade.Parameters["GroundMapLamps"].SetValue(Convert.ToSingle(PictureOptions.Lamps));
        }

        public static void ApplyNone(Effect Shade)
        {
            Shade.Parameters["GroundMapEnabled"].SetValue(0f);
        }

        public void Dispose()
        {
            Light.Dispose();
            Sun.Dispose();
            Tint.Dispose();
        }
    }
}
