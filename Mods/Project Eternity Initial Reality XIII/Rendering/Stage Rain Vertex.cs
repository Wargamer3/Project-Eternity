using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A corner of a drop of rain: a place, then four numbers for its shader.
    /// </summary>
    public struct StageRainVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0));

        public Vector3 Place;
        public Vector4 Numbers;

        public StageRainVertex(Vector3 Place, Vector4 Numbers)
        {
            this.Place = Place;
            this.Numbers = Numbers;
        }

        VertexDeclaration IVertexType.VertexDeclaration => Declaration;
    }
}
