using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Max bake's lightmaps on the GPU: the light, sun, and tint atlases, and the triangle charts in rows of ChartWidth texels.
    // Apply hands them to the model shader for one part; LifeSimModel.fx rebuilds the lightmap position from the part's world position.
    public sealed class LightmapTextures : IDisposable
    {
        public const int ChartWidth = 4096;

        public readonly BakedLightmap Lightmap;
        public readonly Texture2D Light;
        public readonly Texture2D Sun;
        public readonly Texture2D Tint;
        public readonly Texture2D Charts;
        public readonly int ChartHeight;

        public LightmapTextures(GraphicsDevice Device, BakedLightmap Lightmap)
        {
            this.Lightmap = Lightmap;
            Light = new Texture2D(Device, Lightmap.Resolution, Lightmap.Resolution, false, SurfaceFormat.HalfVector4);
            Light.SetData(Lightmap.ArrayLight);
            Sun = new Texture2D(Device, Lightmap.Resolution, Lightmap.Resolution, false, SurfaceFormat.HalfVector4);
            Sun.SetData(Lightmap.ArraySun);
            Tint = new Texture2D(Device, Lightmap.Resolution, Lightmap.Resolution, false, SurfaceFormat.HalfVector4);
            Tint.SetData(Lightmap.ArrayTint);
            ChartHeight = Math.Max(1, (Lightmap.ArrayChart.Length + ChartWidth - 1) / ChartWidth);
            Vector4[] ArrayRow = new Vector4[ChartWidth * ChartHeight];
            Array.Copy(Lightmap.ArrayChart, ArrayRow, Lightmap.ArrayChart.Length);
            Charts = new Texture2D(Device, ChartWidth, ChartHeight, false, SurfaceFormat.Vector4);
            Charts.SetData(ArrayRow);
        }

        // TriangleStart is the first chart of the part. Origin is where the frame the pieces were baked in sits in the render frame.
        public void Apply(Effect Shade, int TriangleStart, Vector3 Origin)
        {
            Shade.Parameters["LightmapEnabled"].SetValue(1f);
            Shade.Parameters["LightmapTriangle"].SetValue(Convert.ToSingle(TriangleStart));
            Shade.Parameters["LightmapOrigin"].SetValue(Origin);
            Shade.Parameters["LightmapSize"].SetValue(Convert.ToSingle(Lightmap.Resolution));
            Shade.Parameters["LightmapChartSize"].SetValue(new Vector2(ChartWidth, ChartHeight));
            Shade.Parameters["LightmapCharts"].SetValue(Charts);
            Shade.Parameters["LightmapLight"].SetValue(Light);
            Shade.Parameters["LightmapSun"].SetValue(Sun);
            Shade.Parameters["LightmapTint"].SetValue(Tint);
        }

        // A shader without lightmap parameters, such as a character's, is left as it is.
        public static void ApplyNone(Effect Shade)
        {
            EffectParameter Enabled = Shade.Parameters["LightmapEnabled"];
            if (Enabled != null)
            {
                Enabled.SetValue(0f);
            }
        }

        public void Dispose()
        {
            Light.Dispose();
            Sun.Dispose();
            Tint.Dispose();
            Charts.Dispose();
        }
    }
}
