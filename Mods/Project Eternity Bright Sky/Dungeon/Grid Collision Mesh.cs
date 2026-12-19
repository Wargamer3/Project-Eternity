using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Reads a Dark Cloud 2 collision mesh (a TYPE 1 "-a" or TYPE 2 "-c" member of a map's .pcp) as LoadCollisionFile does.
    /// Unlike Dark Cloud's MDT_COLLISION, it is an ordinary MDS: objects of 112 bytes after a 16-byte header, each naming its parent and matrix and
    /// pointing to an MDT. The MDT's mesh section lists primitives of type 0x213: triangle lists whose corners give only a vertex index.
    /// Each primitive names a material of 96 bytes whose diffuse colour carries the attributes of its triangles: green the foot sound
    /// ((int)(g * 0.7 + 0.01)), blue the area kind (the same way; kept as the triangles' GroundKind), and alpha the ignore mask ((int)(1 - a)).
    /// </summary>
    public static class GridCollisionMesh
    {
        private const int ObjectCountOffset = 8;
        private const int FirstObjectOffset = 16;
        private const int ObjectSize = 112;
        private const int ObjectNameOffset = 8;
        private const int ObjectNameLength = 32;
        private const int ObjectDataOffset = 40;
        private const int ObjectParentOffset = 44;
        private const int ObjectMatrixOffset = 48;
        private const int VertexCountOffset = 12;
        private const int VertexTableOffset = 16;
        private const int MeshSectionOffset = 40;
        private const int MaterialTableOffset = 56;
        private const int VertexSize = 16;
        private const int PrimitiveCountOffset = 8;
        private const int FirstPrimitiveOffset = 16;
        private const int PrimitiveHeaderSize = 12;
        private const int MaterialSize = 96;
        private const int MaterialGreenOffset = 4;
        private const int MaterialBlueOffset = 8;
        private const int MaterialAlphaOffset = 12;
        private const int NoMaterial = -1;
        private const float AttributeScale = 0.7f;
        private const float AttributeRounding = 0.01f;
        private const string FunctionObjectPrefix = "func_";

        public static DungeonCollisionMesh Read(string CollisionMeshPath)
        {
            return Read(File.ReadAllBytes(CollisionMeshPath));
        }

        public static DungeonCollisionMesh Read(byte[] ArrayData)
        {
            List<Vector3> ListTrianglePosition = new List<Vector3>();
            List<int> ListTriangleIgnoreMask = new List<int>();
            List<int> ListTriangleFootSound = new List<int>();
            List<int> ListTriangleAreaKind = new List<int>();
            int ObjectCount = BitConverter.ToInt32(ArrayData, ObjectCountOffset);
            Matrix[] ArrayObjectWorld = new Matrix[ObjectCount];

            for (int O = 0; O < ObjectCount; ++O)
            {
                int ObjectOffset = FirstObjectOffset + O * ObjectSize;
                int Parent = BitConverter.ToInt32(ArrayData, ObjectOffset + ObjectParentOffset);
                Matrix Local = ReadMatrix(ArrayData, ObjectOffset + ObjectMatrixOffset);

                ArrayObjectWorld[O] = Local;
                if (Parent >= 0 && Parent < O)
                {
                    ArrayObjectWorld[O] = Local * ArrayObjectWorld[Parent];
                }

                int DataOffset = BitConverter.ToInt32(ArrayData, ObjectOffset + ObjectDataOffset);
                if (DataOffset == 0 || ReadName(ArrayData, ObjectOffset + ObjectNameOffset).StartsWith(FunctionObjectPrefix))
                {
                    continue;
                }

                AddObjectTriangles(ArrayData, DataOffset, ArrayObjectWorld[O], ListTrianglePosition, ListTriangleIgnoreMask, ListTriangleFootSound,
                    ListTriangleAreaKind);
            }

            return new DungeonCollisionMesh(ListTrianglePosition, ListTriangleIgnoreMask, ListTriangleFootSound, ListTriangleAreaKind);
        }

        private static void AddObjectTriangles(byte[] ArrayData, int MeshOffset, Matrix World, List<Vector3> ListTrianglePosition, List<int> ListTriangleIgnoreMask,
            List<int> ListTriangleFootSound, List<int> ListTriangleAreaKind)
        {
            int VertexCount = BitConverter.ToInt32(ArrayData, MeshOffset + VertexCountOffset);
            int VertexOffset = MeshOffset + BitConverter.ToInt32(ArrayData, MeshOffset + VertexTableOffset);
            int SectionOffset = MeshOffset + BitConverter.ToInt32(ArrayData, MeshOffset + MeshSectionOffset);
            int MaterialOffset = BitConverter.ToInt32(ArrayData, MeshOffset + MaterialTableOffset);
            int PrimitiveCount = BitConverter.ToInt32(ArrayData, SectionOffset + PrimitiveCountOffset);
            int PrimitiveOffset = SectionOffset + FirstPrimitiveOffset;
            int Material = NoMaterial;

            for (int P = 0; P < PrimitiveCount; ++P)
            {
                if (PrimitiveOffset + PrimitiveHeaderSize > ArrayData.Length)
                {
                    return;
                }

                int CornerCount = BitConverter.ToInt32(ArrayData, PrimitiveOffset + 4);
                int PrimitiveMaterial = BitConverter.ToInt32(ArrayData, PrimitiveOffset + 8);
                int CornerOffset = PrimitiveOffset + PrimitiveHeaderSize;
                if (CornerCount < 0 || CornerOffset + CornerCount * 4 > ArrayData.Length)
                {
                    return;
                }

                // A primitive without a material keeps the one before it.
                if (PrimitiveMaterial != NoMaterial)
                {
                    Material = PrimitiveMaterial;
                }

                int IgnoreMask = 0;
                int FootSound = 0;
                int AreaKind = 0;
                if (MaterialOffset != 0 && Material >= 0)
                {
                    int Diffuse = MeshOffset + MaterialOffset + Material * MaterialSize;
                    FootSound = (int)(BitConverter.ToSingle(ArrayData, Diffuse + MaterialGreenOffset) * AttributeScale + AttributeRounding);
                    AreaKind = (int)(BitConverter.ToSingle(ArrayData, Diffuse + MaterialBlueOffset) * AttributeScale + AttributeRounding);
                    IgnoreMask = (int)(1f - BitConverter.ToSingle(ArrayData, Diffuse + MaterialAlphaOffset));
                }

                for (int T = 0; T + 2 < CornerCount; T += 3)
                {
                    int IndexA = BitConverter.ToInt32(ArrayData, CornerOffset + T * 4);
                    int IndexB = BitConverter.ToInt32(ArrayData, CornerOffset + T * 4 + 4);
                    int IndexC = BitConverter.ToInt32(ArrayData, CornerOffset + T * 4 + 8);
                    if (!IsVertex(IndexA, VertexCount) || !IsVertex(IndexB, VertexCount) || !IsVertex(IndexC, VertexCount))
                    {
                        continue;
                    }

                    ListTrianglePosition.Add(Vector3.Transform(ReadPosition(ArrayData, VertexOffset + IndexA * VertexSize), World));
                    ListTrianglePosition.Add(Vector3.Transform(ReadPosition(ArrayData, VertexOffset + IndexB * VertexSize), World));
                    ListTrianglePosition.Add(Vector3.Transform(ReadPosition(ArrayData, VertexOffset + IndexC * VertexSize), World));
                    ListTriangleIgnoreMask.Add(IgnoreMask);
                    ListTriangleFootSound.Add(FootSound);
                    ListTriangleAreaKind.Add(AreaKind);
                }

                PrimitiveOffset = CornerOffset + CornerCount * 4;
            }
        }

        private static bool IsVertex(int VertexIndex, int VertexCount)
        {
            return VertexIndex >= 0 && VertexIndex < VertexCount;
        }

        private static Vector3 ReadPosition(byte[] ArrayData, int Offset)
        {
            return new Vector3(BitConverter.ToSingle(ArrayData, Offset), BitConverter.ToSingle(ArrayData, Offset + 4), BitConverter.ToSingle(ArrayData, Offset + 8));
        }

        /// <summary>
        /// The game's matrices are row vectors like XNA's: three axis rows, then the translation.
        /// </summary>
        private static Matrix ReadMatrix(byte[] ArrayData, int Offset)
        {
            float[] ArrayValue = new float[16];
            for (int V = 0; V < 16; ++V)
            {
                ArrayValue[V] = BitConverter.ToSingle(ArrayData, Offset + V * 4);
            }

            return new Matrix(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3], ArrayValue[4], ArrayValue[5], ArrayValue[6], ArrayValue[7],
                ArrayValue[8], ArrayValue[9], ArrayValue[10], ArrayValue[11], ArrayValue[12], ArrayValue[13], ArrayValue[14], ArrayValue[15]);
        }

        private static string ReadName(byte[] ArrayData, int Offset)
        {
            int NameEnd = 0;
            while (NameEnd < ObjectNameLength && ArrayData[Offset + NameEnd] != 0)
            {
                ++NameEnd;
            }

            return Encoding.ASCII.GetString(ArrayData, Offset, NameEnd);
        }
    }
}
