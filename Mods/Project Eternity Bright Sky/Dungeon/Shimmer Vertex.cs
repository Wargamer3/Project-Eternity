using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A corner of a strip of the heat shimmer, in screen pixels, with where it reads the picture and where it reads the mask (DualTextureEffect).
    /// </summary>
    public struct ShimmerVertex : IVertexType
    {
        public static readonly VertexDeclaration ShimmerDeclaration;

        public Vector3 Position;
        public Vector2 PictureCoordinate;
        public Vector2 MaskCoordinate;

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return ShimmerDeclaration;
            }
        }

        static ShimmerVertex()
        {
            ShimmerDeclaration = new VertexDeclaration(
                new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
                new VertexElement(12, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
                new VertexElement(20, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 1));
        }

        public ShimmerVertex(Vector3 Position, Vector2 PictureCoordinate, Vector2 MaskCoordinate)
        {
            this.Position = Position;
            this.PictureCoordinate = PictureCoordinate;
            this.MaskCoordinate = MaskCoordinate;
        }
    }
}
