using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The light an instance receives from the lights built into its light map, as three directional coefficients, each the light from a direction
    /// of the tangent space times its scale. A light map in vertices has a buffer of samples for each primitive of the instance's mesh;
    /// one in a texture has a linear texture per coefficient, read at the UVs of its coordinate set times its coordinate scale plus its bias.
    /// </summary>
    public sealed class SceneryLightMap
    {
        public enum Storages { Vertices, Texture }

        public readonly Storages Storage;
        public readonly Vector3[] ArrayCoefficientScale;
        public readonly List<VertexBuffer> ListPrimitiveSamples;
        public readonly Texture2D[] ArrayCoefficientTexture;
        public readonly int CoordinateSet;
        public readonly Vector2 CoordinateScale;
        public readonly Vector2 CoordinateBias;

        public SceneryLightMap(Vector3[] ArrayCoefficientScale, List<VertexBuffer> ListPrimitiveSamples)
        {
            Storage = Storages.Vertices;
            this.ArrayCoefficientScale = ArrayCoefficientScale;
            this.ListPrimitiveSamples = ListPrimitiveSamples;
        }

        public SceneryLightMap(Vector3[] ArrayCoefficientScale, Texture2D[] ArrayCoefficientTexture, int CoordinateSet, Vector2 CoordinateScale, Vector2 CoordinateBias)
        {
            Storage = Storages.Texture;
            this.ArrayCoefficientScale = ArrayCoefficientScale;
            this.ArrayCoefficientTexture = ArrayCoefficientTexture;
            this.CoordinateSet = CoordinateSet;
            this.CoordinateScale = CoordinateScale;
            this.CoordinateBias = CoordinateBias;
        }
    }
}
