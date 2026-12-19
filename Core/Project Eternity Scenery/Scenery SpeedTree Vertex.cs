using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A vertex of a SpeedTree in the tree's own Z-up space: its tangent frame unpacked as the original's shaders unpack it (TangentZ is the normal,
    /// TangentX the tangent, TangentY the bitangent), its UV, and in Wind the two wind matrices it follows with their weights. A leaf card also holds
    /// its size and pivot in LeafPlacement and its two angle offsets, leaf angle index and corner in LeafAngles. A leaf mesh holds its offset from
    /// its leaf and its leaf angle index in LeafPlacement, the X of its leaf's frame in LeafAngles and the Z in LeafFrameZ.
    /// </summary>
    public struct ScenerySpeedTreeVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration;

        public Vector3 Position;
        public Vector3 Normal;
        public Vector2 TextureCoordinate;
        public Vector3 Tangent;
        public Vector3 Bitangent;
        public Vector4 Wind;
        public Vector4 LeafPlacement;
        public Vector4 LeafAngles;
        public Vector3 LeafFrameZ;

        static ScenerySpeedTreeVertex()
        {
            Declaration = new VertexDeclaration(
                new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
                new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
                new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
                new VertexElement(32, VertexElementFormat.Vector3, VertexElementUsage.Tangent, 0),
                new VertexElement(44, VertexElementFormat.Vector3, VertexElementUsage.Binormal, 0),
                new VertexElement(56, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
                new VertexElement(72, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 3),
                new VertexElement(88, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 6),
                new VertexElement(104, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 7));
        }

        public static ScenerySpeedTreeVertex Create(SpeedTreeVertex SourceVertex)
        {
            return CreateWithFrame(SourceVertex);
        }

        public static ScenerySpeedTreeVertex Create(SpeedTreeLeafCardVertex SourceVertex)
        {
            ScenerySpeedTreeVertex NewVertex = CreateWithFrame(SourceVertex);
            NewVertex.LeafPlacement = new Vector4(SourceVertex.CardSize.X, SourceVertex.CardSize.Y, SourceVertex.CardPivot.X, SourceVertex.CardPivot.Y);
            NewVertex.LeafAngles = new Vector4(SourceVertex.CardAngles.X, SourceVertex.CardAngles.Y, SourceVertex.LeafAngleIndex, SourceVertex.Corner);
            return NewVertex;
        }

        public static ScenerySpeedTreeVertex Create(SpeedTreeMeshLeafVertex SourceVertex)
        {
            ScenerySpeedTreeVertex NewVertex = CreateWithFrame(SourceVertex);
            NewVertex.LeafPlacement = new Vector4(ToXna(SourceVertex.MeshOffset), SourceVertex.LeafAngleIndex);
            NewVertex.LeafAngles = new Vector4(ToXna(SourceVertex.FrameX), 0f);
            NewVertex.LeafFrameZ = ToXna(SourceVertex.FrameZ);
            return NewVertex;
        }

        private static ScenerySpeedTreeVertex CreateWithFrame(SpeedTreeVertex SourceVertex)
        {
            ScenerySpeedTreeVertex NewVertex = new ScenerySpeedTreeVertex();
            NewVertex.Position = ToXna(SourceVertex.Position);
            NewVertex.Normal = ToXna(SpeedTreeVertex.GetUnpackedNormal(SourceVertex.TangentZ));
            NewVertex.TextureCoordinate = new Vector2(SourceVertex.Texcoord.X, SourceVertex.Texcoord.Y);
            NewVertex.Tangent = ToXna(SpeedTreeVertex.GetUnpackedNormal(SourceVertex.TangentX));
            NewVertex.Bitangent = ToXna(SpeedTreeVertex.GetUnpackedNormal(SourceVertex.TangentY));
            NewVertex.Wind = new Vector4(SourceVertex.PrimaryWindMatrix, SourceVertex.PrimaryWindWeight, SourceVertex.SecondaryWindMatrix, SourceVertex.SecondaryWindWeight);
            return NewVertex;
        }

        private static Vector3 ToXna(System.Numerics.Vector3 Source)
        {
            return new Vector3(Source.X, Source.Y, Source.Z);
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
