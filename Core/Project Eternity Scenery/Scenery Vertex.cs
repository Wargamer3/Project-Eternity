using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A vertex of a scenery mesh: its position, normal, tangent with the side the bitangent turns to in W, as glTF stores it, and both UV sets.
    /// </summary>
    public struct SceneryVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration;

        public Vector3 Position;
        public Vector3 Normal;
        public Vector4 Tangent;
        public Vector2 TextureCoordinate;
        public Vector2 SecondTextureCoordinate;

        static SceneryVertex()
        {
            Declaration = new VertexDeclaration(
                new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
                new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
                new VertexElement(24, VertexElementFormat.Vector4, VertexElementUsage.Tangent, 0),
                new VertexElement(40, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
                new VertexElement(48, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));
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
