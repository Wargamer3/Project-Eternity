using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A vertex of the stage: four positions in the pictures, the light stored in the scenery and the amount of dirt on it.
    /// </summary>
    public struct StageModelVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(24, VertexElementFormat.Vector4, VertexElementUsage.Tangent, 0),
            new VertexElement(40, VertexElementFormat.Vector4, VertexElementUsage.Color, 0),
            new VertexElement(56, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 0),
            new VertexElement(72, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 1),
            new VertexElement(84, VertexElementFormat.Byte4, VertexElementUsage.BlendIndices, 0),
            new VertexElement(88, VertexElementFormat.Vector4, VertexElementUsage.BlendWeight, 0),
            new VertexElement(104, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 2));

        public Vector3 Position;
        public Vector3 Normal;
        // The side of the third direction is in W.
        public Vector4 Tangent;
        public Vector4 Light;
        // The first position in the pictures, then the second one.
        public Vector4 FirstUv;
        // The third position, then the amount of dirt.
        public Vector3 LastUv;
        public Byte4 Joints;
        public Vector4 Weights;
        // The fourth position in the pictures, for the puddles, then how much it rains there: 0 under a roof.
        public Vector3 RainUv;

        VertexDeclaration IVertexType.VertexDeclaration => Declaration;
    }
}
