using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A corner of a particle's sprite: a scenery vertex, with the tangent's W giving the side the bitangent turns to, and the particle's colour,
    /// which a material's VertexColor reads.
    /// </summary>
    public struct SceneryParticleVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(24, VertexElementFormat.Vector4, VertexElementUsage.Tangent, 0),
            new VertexElement(40, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(48, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1),
            new VertexElement(56, VertexElementFormat.Vector4, VertexElementUsage.Color, 0));

        public Vector3 Position;
        public Vector3 Normal;
        public Vector4 Tangent;
        public Vector2 TextureCoordinate;
        public Vector2 SecondTextureCoordinate;
        public Vector4 Color;

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }
    }
}
