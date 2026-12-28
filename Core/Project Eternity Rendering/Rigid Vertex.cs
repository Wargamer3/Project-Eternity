using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// A vertex of a model part that follows one node, for RigidMesh.fx. It has no bone weights, so it takes less than half the memory of a skinned one.
    /// </summary>
    public struct RigidVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(32, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 1),
            new VertexElement(36, VertexElementFormat.Color, VertexElementUsage.Color, 0));

        public Vector3 Position;
        public Vector3 Normal;
        public Vector2 Uv;
        // Where the morph targets have the vertex.
        public float VertexIndex;
        public Color VertexColor;

        public RigidVertex(Vector3 Position, Vector3 Normal, Vector2 Uv, float VertexIndex, Color VertexColor)
        {
            this.Position = Position;
            this.Normal = Normal;
            this.Uv = Uv;
            this.VertexIndex = VertexIndex;
            this.VertexColor = VertexColor;
        }

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }
    }
}
