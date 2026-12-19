using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A triangle corner for Lightmap Texels.fx: where it is in the structure, its smooth normal and texture coordinate,
    // its lightmap texel, its triangle's face normal, and its color.
    [StructLayout(LayoutKind.Sequential)]
    public struct LightmapTexelVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration;

        public Vector3 Position;
        public Vector3 Normal;
        public Vector2 Uv;
        public Vector2 Texel;
        public Vector3 Face;
        public Color Color;

        static LightmapTexelVertex()
        {
            Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
                new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0), new VertexElement(32, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1),
                new VertexElement(40, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 2), new VertexElement(52, VertexElementFormat.Color, VertexElementUsage.Color, 0));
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
