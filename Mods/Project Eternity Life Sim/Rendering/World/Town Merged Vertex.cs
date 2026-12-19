using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A vertex of a structure merged into one mesh: its texture coordinates carry the texture's slice of the towns' texture array in z.
    public struct TownMergedVertex : IVertexType
    {
        public Vector3 Position;
        public Color Color;
        public Vector3 Normal;
        public Vector3 Uvw;

        public static readonly VertexDeclaration Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Color, VertexElementUsage.Color, 0), new VertexElement(16, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(28, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 0));

        public TownMergedVertex(Vector3 Position, Color Color, Vector3 Normal, Vector3 Uvw)
        {
            this.Position = Position;
            this.Color = Color;
            this.Normal = Normal;
            this.Uvw = Uvw;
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
