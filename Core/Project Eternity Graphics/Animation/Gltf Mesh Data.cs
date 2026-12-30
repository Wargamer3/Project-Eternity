using System.Collections.Generic;
using SharpGLTF.Memory;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfMeshData
    {
        private readonly MeshPrimitive Primitive;
        internal GltfModel.RigidGeometry PreparedRigid;
        internal GltfSkinnedGeometry PreparedSkinned;
        public readonly IAccessorArray<System.Numerics.Vector3> Positions;
        public readonly IAccessorArray<System.Numerics.Vector3> Normals;
        public readonly IAccessorArray<System.Numerics.Vector4> Colors;
        public readonly IAccessorArray<System.Numerics.Vector4> Joints;
        public readonly IAccessorArray<System.Numerics.Vector4> Weights;
        public readonly IAccessorArray<System.Numerics.Vector4> ExtraJoints;
        public readonly IAccessorArray<System.Numerics.Vector4> ExtraWeights;
        public readonly List<int> ListVertexIndex;
        // Whether the color of a vertex lets what is behind it show.
        public readonly bool HasTransparentColor;

        public GltfMeshData(MeshPrimitive Primitive)
        {
            this.Primitive = Primitive;
            ListVertexIndex = new List<int>();
            Positions = ReadVector3("POSITION");
            Normals = ReadVector3("NORMAL");
            Accessor ColorAccessor = Primitive.GetVertexAccessor("COLOR_0");
            if (ColorAccessor != null)
            {
                Colors = ColorAccessor.AsColorArray();
                for (int C = 0; C < Colors.Count && !HasTransparentColor; C++)
                {
                    HasTransparentColor = Colors[C].W < 1f;
                }
            }
            Joints = ReadVector4("JOINTS_0");
            Weights = ReadVector4("WEIGHTS_0");
            ExtraJoints = ReadVector4("JOINTS_1");
            ExtraWeights = ReadVector4("WEIGHTS_1");
            foreach ((int A, int B, int C) Triangle in Primitive.GetTriangleIndices())
            {
                ListVertexIndex.Add(Triangle.A);
                ListVertexIndex.Add(Triangle.B);
                ListVertexIndex.Add(Triangle.C);
            }
        }

        public IAccessorArray<System.Numerics.Vector2> GetTextureCoordinates(int Coordinate)
        {
            Accessor TextureAccessor = Primitive.GetVertexAccessor("TEXCOORD_" + Coordinate);
            if (TextureAccessor == null)
            {
                return null;
            }
            return TextureAccessor.AsVector2Array();
        }

        private IAccessorArray<System.Numerics.Vector3> ReadVector3(string AttributeName)
        {
            Accessor Attribute = Primitive.GetVertexAccessor(AttributeName);
            if (Attribute == null)
            {
                return null;
            }
            return Attribute.AsVector3Array();
        }

        private IAccessorArray<System.Numerics.Vector4> ReadVector4(string AttributeName)
        {
            Accessor Attribute = Primitive.GetVertexAccessor(AttributeName);
            if (Attribute == null)
            {
                return null;
            }
            return Attribute.AsVector4Array();
        }
    }
}
