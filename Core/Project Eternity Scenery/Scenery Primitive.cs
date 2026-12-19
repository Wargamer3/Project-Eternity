using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The triangles of a scenery mesh drawn with one material. A terrain layer has its weight at each vertex, and every layer after its terrain's
    /// first drawn layer adds itself over it.
    /// </summary>
    public sealed class SceneryPrimitive
    {
        public readonly VertexBuffer Vertices;
        public readonly IndexBuffer Indices;
        public readonly int TriangleCount;
        public readonly SceneryMaterial Material;
        public readonly VertexBuffer LayerWeights;
        public readonly bool IsAddedLayer;

        public SceneryPrimitive(VertexBuffer Vertices, IndexBuffer Indices, int TriangleCount, SceneryMaterial Material, VertexBuffer LayerWeights, bool IsAddedLayer)
        {
            this.Vertices = Vertices;
            this.Indices = Indices;
            this.TriangleCount = TriangleCount;
            this.Material = Material;
            this.LayerWeights = LayerWeights;
            this.IsAddedLayer = IsAddedLayer;
        }
    }
}
