using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Max bake's lightmaps of a set of models, a structure's or a dungeon floor's, in one square atlas. Light holds the lamps' light
    // in rgb and the share of sky light in alpha, Sun the light the sun bounces in at BakedSun's hours, as the traced light volumes do,
    // but per texel of every surface. Both are luminances: Tint holds the red and blue of the sky's light in xy and of the sun's bounce
    // over the four hours in zw, and the green follows from the luminance. Each triangle of each piece has a chart in ArrayChart:
    // (axis, scale, offset U, offset V) as LightmapCharts gives them, in atlas texels and in the frame the pieces were baked in. An axis
    // of -1 marks a triangle without a lightmap, such as glass. A piece's triangles start at its entry in ListTriangleStart, in the order
    // the bake was given the pieces, and follow its model's lightmap order.
    public class BakedLightmap
    {
        public readonly int Resolution;
        public readonly HalfVector4[] ArrayLight;
        public readonly HalfVector4[] ArraySun;
        public readonly HalfVector4[] ArrayTint;
        public readonly Vector4[] ArrayChart;
        public readonly List<int> ListTriangleStart;

        public BakedLightmap(int Resolution, Vector4[] ArrayChart, List<int> ListTriangleStart)
        {
            this.Resolution = Resolution;
            this.ArrayChart = ArrayChart;
            this.ListTriangleStart = ListTriangleStart;
            ArrayLight = new HalfVector4[Resolution * Resolution];
            ArraySun = new HalfVector4[Resolution * Resolution];
            ArrayTint = new HalfVector4[Resolution * Resolution];
        }
    }
}
