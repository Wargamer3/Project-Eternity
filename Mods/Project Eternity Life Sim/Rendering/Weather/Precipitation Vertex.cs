using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A corner of one snow flake, rain streak or puff of spray. Seed holds the particle's fixed random numbers, which place a flake or a
    // streak in its box; Corner runs from -1 to 1 across the quad.
    public struct PrecipitationVertex : IVertexType
    {
        public Vector4 Seed;
        public Vector2 Corner;

        public static readonly VertexDeclaration Declaration;

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }

        static PrecipitationVertex()
        {
            Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0),
                new VertexElement(16, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));
        }
    }
}
