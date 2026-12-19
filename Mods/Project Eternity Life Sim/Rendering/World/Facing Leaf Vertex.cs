using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One corner of a leaf card the Low tree setting draws facing the eye, as SpeedTree draws its leaf cards. The vertex shader turns
    // the card around Center and lays Corner along the eye's right and down, so the texture stays upright.
    public struct FacingLeafVertex : IVertexType
    {
        public Vector3 Center;
        public Vector3 Normal;
        public Vector2 TextureCoordinate;
        // The corner's place on its card from Center, along the card's directions of growing u and growing v.
        public Vector2 Corner;
        public float Occlusion;
        // The authored corner's TreeWind values.
        public Vector4 Wind;

        public static readonly VertexDeclaration Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0), new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(32, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 5), new VertexElement(40, VertexElementFormat.Single, VertexElementUsage.Color, 1),
            new VertexElement(44, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 6));

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }
    }
}
