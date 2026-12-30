using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    // The vertices of a skinned mesh as the graphics card takes them, and its morph targets. A worker can build them, and the models made from one reading share them.
    internal sealed class GltfSkinnedGeometry
    {
        // The joints a vertex of the file can follow, and those the shader takes.
        private const int FileInfluenceCount = 8;
        private const int ShaderInfluenceCount = 4;

        // The joints of the skin the mesh follows, by their place in the palette of its vertices.
        public readonly int[] ArrayBoneSource;
        private readonly GltfModel.SkinnedVertex[] ArrayVertices;
        private readonly Vector3[] ArrayRestPosition;
        private readonly Vector3[] ArrayRestNormal;
        private readonly List<MorphTarget> ListMorphTarget;

        public GltfSkinnedGeometry(MeshPrimitive Primitive, GltfMeshData Geometry, GltfMaterialData Material, Vector2 Offset)
        {
            int VertexCount = Geometry.Positions.Count;
            IList<System.Numerics.Vector2> ListTextureCoordinate = Geometry.GetTextureCoordinates(Material.TextureCoordinate);
            Dictionary<int, int> DicPaletteSlotByJoint = new Dictionary<int, int>();
            List<int> ListBoneSource = new List<int>();
            int[] ArrayJoint = new int[FileInfluenceCount];
            float[] ArrayWeight = new float[FileInfluenceCount];
            ArrayVertices = new GltfModel.SkinnedVertex[VertexCount];
            for (int V = 0; V < VertexCount; V++)
            {
                ReadInfluences(Geometry, V, ArrayJoint, ArrayWeight);
                int FirstSlot = GetPaletteSlot(DicPaletteSlotByJoint, ListBoneSource, ArrayJoint[0]);
                int SecondSlot = GetPaletteSlot(DicPaletteSlotByJoint, ListBoneSource, ArrayJoint[1]);
                int ThirdSlot = GetPaletteSlot(DicPaletteSlotByJoint, ListBoneSource, ArrayJoint[2]);
                int FourthSlot = GetPaletteSlot(DicPaletteSlotByJoint, ListBoneSource, ArrayJoint[3]);
                Vector2 TextureCoordinate = GltfModel.UvAt(ListTextureCoordinate, V);
                ArrayVertices[V].Position = GltfModel.ToXna(Geometry.Positions[V]);
                ArrayVertices[V].Normal = GltfModel.NormalAt(Geometry.Normals, V);
                ArrayVertices[V].TextureCoordinate = GltfTextureCoordinates.Transform(TextureCoordinate, Material.UvScale, Material.UvRotation, Offset);
                ArrayVertices[V].BlendIndices = new Byte4(FirstSlot, SecondSlot, ThirdSlot, FourthSlot);
                ArrayVertices[V].BlendWeights = new Vector4(ArrayWeight[0], ArrayWeight[1], ArrayWeight[2], ArrayWeight[3]);
                ArrayVertices[V].Color = GltfModel.VertexTint(Geometry.Colors, V, Material.Color);
            }

            ArrayBoneSource = ListBoneSource.ToArray();
            if (Primitive.MorphTargetsCount == 0)
            {
                return;
            }

            ArrayRestPosition = new Vector3[VertexCount];
            ArrayRestNormal = new Vector3[VertexCount];
            for (int V = 0; V < VertexCount; V++)
            {
                ArrayRestPosition[V] = ArrayVertices[V].Position;
                ArrayRestNormal[V] = ArrayVertices[V].Normal;
            }

            ListMorphTarget = GltfModel.ReadMorphTargets(Primitive, VertexCount);
        }

        // Those of one model. The morphs of a model move its own.
        public GltfModel.SkinnedVertex[] GetModelVertices()
        {
            if (ListMorphTarget == null)
            {
                return ArrayVertices;
            }

            GltfModel.SkinnedVertex[] ArrayModelVertex = new GltfModel.SkinnedVertex[ArrayVertices.Length];
            Array.Copy(ArrayVertices, ArrayModelVertex, ArrayVertices.Length);
            return ArrayModelVertex;
        }

        public MorphPose CreateMorphPose()
        {
            return new MorphPose(ArrayRestPosition, ArrayRestNormal, ListMorphTarget);
        }

        // The joints a vertex follows, the strongest first. The weights of those the shader takes add up to 1.
        private static void ReadInfluences(GltfMeshData Geometry, int Vertex, int[] ArrayJoint, float[] ArrayWeight)
        {
            Array.Clear(ArrayJoint, 0, FileInfluenceCount);
            Array.Clear(ArrayWeight, 0, FileInfluenceCount);
            int InfluenceCount = AddInfluences(Geometry.Joints, Geometry.Weights, Vertex, ArrayJoint, ArrayWeight, 0);
            InfluenceCount = AddInfluences(Geometry.ExtraJoints, Geometry.ExtraWeights, Vertex, ArrayJoint, ArrayWeight, InfluenceCount);
            if (InfluenceCount == 0)
            {
                ArrayWeight[0] = 1f;
                return;
            }

            SortInfluences(ArrayJoint, ArrayWeight, InfluenceCount);
            float Sum = ArrayWeight[0] + ArrayWeight[1] + ArrayWeight[2] + ArrayWeight[3];
            for (int I = 0; I < ShaderInfluenceCount; I++)
            {
                ArrayWeight[I] /= Sum;
            }
        }

        private static int AddInfluences(IList<System.Numerics.Vector4> ListJoint, IList<System.Numerics.Vector4> ListWeight, int Vertex, int[] ArrayJoint, float[] ArrayWeight, int InfluenceCount)
        {
            if (ListWeight == null || Vertex >= ListWeight.Count)
            {
                return InfluenceCount;
            }

            System.Numerics.Vector4 Weight = ListWeight[Vertex];
            System.Numerics.Vector4 Joint = System.Numerics.Vector4.Zero;
            if (ListJoint != null && Vertex < ListJoint.Count)
            {
                Joint = ListJoint[Vertex];
            }

            InfluenceCount = AddInfluence(Joint.X, Weight.X, ArrayJoint, ArrayWeight, InfluenceCount);
            InfluenceCount = AddInfluence(Joint.Y, Weight.Y, ArrayJoint, ArrayWeight, InfluenceCount);
            InfluenceCount = AddInfluence(Joint.Z, Weight.Z, ArrayJoint, ArrayWeight, InfluenceCount);
            return AddInfluence(Joint.W, Weight.W, ArrayJoint, ArrayWeight, InfluenceCount);
        }

        private static int AddInfluence(float Joint, float Weight, int[] ArrayJoint, float[] ArrayWeight, int InfluenceCount)
        {
            if (Weight <= 0f)
            {
                return InfluenceCount;
            }

            ArrayJoint[InfluenceCount] = Convert.ToInt32(MathF.Round(Joint));
            ArrayWeight[InfluenceCount] = Weight;
            return InfluenceCount + 1;
        }

        private static void SortInfluences(int[] ArrayJoint, float[] ArrayWeight, int InfluenceCount)
        {
            for (int I = 0; I < InfluenceCount; I++)
            {
                int Strongest = I;
                for (int N = I + 1; N < InfluenceCount; N++)
                {
                    if (ArrayWeight[N] > ArrayWeight[Strongest])
                    {
                        Strongest = N;
                    }
                }

                float SwappedWeight = ArrayWeight[I];
                ArrayWeight[I] = ArrayWeight[Strongest];
                ArrayWeight[Strongest] = SwappedWeight;
                int SwappedJoint = ArrayJoint[I];
                ArrayJoint[I] = ArrayJoint[Strongest];
                ArrayJoint[Strongest] = SwappedJoint;
            }
        }

        // A skin can list more joints than the shader palette holds. Each mesh keeps the joints it uses.
        private static int GetPaletteSlot(Dictionary<int, int> DicPaletteSlotByJoint, List<int> ListBoneSource, int Joint)
        {
            if (DicPaletteSlotByJoint.TryGetValue(Joint, out int PaletteSlot))
            {
                return PaletteSlot;
            }

            if (ListBoneSource.Count >= SkinnedBoneEffect.MaxBones)
            {
                throw new InvalidDataException("A skinned primitive uses more than " + SkinnedBoneEffect.MaxBones.ToString() + " bones.");
            }

            PaletteSlot = ListBoneSource.Count;
            DicPaletteSlotByJoint.Add(Joint, PaletteSlot);
            ListBoneSource.Add(Joint);
            return PaletteSlot;
        }
    }
}
