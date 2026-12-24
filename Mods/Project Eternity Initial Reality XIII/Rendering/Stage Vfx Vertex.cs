using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A vertex of an effect, already where it stands in the scene.
    /// </summary>
    public struct StageVfxVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(24, VertexElementFormat.Vector4, VertexElementUsage.Color, 0),
            // Where the picture is read, then where the one that pushes it is.
            new VertexElement(40, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0));

        public Vector3 Position;
        public Vector3 Normal;
        public Vector4 Color;
        public Vector4 Uv;

        VertexDeclaration IVertexType.VertexDeclaration => Declaration;
    }
}
