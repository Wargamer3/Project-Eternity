using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A corner of one part of a wake on the wake maps. Position counts in units from the Corner of Wake Map.fx; what First and Second hold
    // depends on the technique of Wake Map.fx that draws the part.
    public struct WakeVertex : IVertexType
    {
        public Vector2 Position;
        public Vector4 First;
        public Vector4 Second;

        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.Position, 0),
            new VertexElement(8, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(24, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1));

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }

        public WakeVertex(Vector2 Position, Vector4 First, Vector4 Second)
        {
            this.Position = Position;
            this.First = First;
            this.Second = Second;
        }
    }
}
