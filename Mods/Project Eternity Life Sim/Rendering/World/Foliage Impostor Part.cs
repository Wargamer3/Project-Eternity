using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One mesh part of a tree, as FoliageImpostor captures it into the tree's views.
    public sealed class FoliageImpostorPart
    {
        public readonly VertexBuffer Vertices;
        public readonly IndexBuffer Indices;
        public readonly int Triangles;
        public readonly Matrix Node;
        public readonly Texture2D Texture;
        // The part's normal map, or null when it has none.
        public readonly Texture2D NormalMap;
        // The leaf part's crown center in its own space, which bends the leaf normals as the leaf shader does.
        public readonly Vector3 FoliageCenter;
        public readonly bool IsLeaf;

        public FoliageImpostorPart(VertexBuffer Vertices, IndexBuffer Indices, int Triangles, Matrix Node, Texture2D Texture, Texture2D NormalMap, Vector3 FoliageCenter, bool IsLeaf)
        {
            this.Vertices = Vertices;
            this.Indices = Indices;
            this.Triangles = Triangles;
            this.Node = Node;
            this.Texture = Texture;
            this.NormalMap = NormalMap;
            this.FoliageCenter = FoliageCenter;
            this.IsLeaf = IsLeaf;
        }
    }
}
