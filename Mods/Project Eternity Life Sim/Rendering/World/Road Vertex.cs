using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A point of a road strip. Lateral runs from 0 on the road's centre line to 1 on its shoulders, so the shader can wear the edge
    // down. Wet, Shade, Open and Snow copy the ground underneath so the road is lit and covered like it.
    public struct RoadVertex : IVertexType
    {
        public Vector3 Position;
        public Vector3 Normal;
        public float Lateral;
        public float Wet;
        public float Shade;
        public float Open;
        public float Snow;
        // 1 where the strip is laid with cobbles, 0 on bare dirt.
        public float Cobbled;

        public static readonly VertexDeclaration Declaration;

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }

        static RoadVertex()
        {
            Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
                new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
                new VertexElement(24, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 0), new VertexElement(28, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 1),
                new VertexElement(32, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 2), new VertexElement(36, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 3),
                new VertexElement(40, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 4),
                new VertexElement(44, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 5));
        }
    }
}
