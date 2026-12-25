using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A corner of one drop, flake, splash or layer of clouds. Seed holds what tells it from the others and Corner goes from -1 to 1 across it.
    /// </summary>
    public struct BoardWeatherVertex : IVertexType
    {
        private static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(16, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));

        public Vector4 Seed;
        public Vector2 Corner;

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }

        public BoardWeatherVertex(Vector4 Seed, Vector2 Corner)
        {
            this.Seed = Seed;
            this.Corner = Corner;
        }
    }
}
