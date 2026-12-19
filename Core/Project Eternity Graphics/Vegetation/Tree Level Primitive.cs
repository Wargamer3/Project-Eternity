using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using SharpGLTF.Memory;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    // One primitive of one detail level of a scanned tree, moved into the tree's space, split into the pieces a kitbash moves.
    public sealed class TreeLevelPrimitive
    {
        // Bark vertices closer than this are the same point, so pieces split along UV seams stay whole.
        const float WeldStep = 0.0001f;

        public readonly string MaterialName;
        public readonly bool IsLeaf;
        public readonly Vector3[] ArrayPositions;
        public readonly Vector3[] ArrayNormals;
        public readonly Vector2[] ArrayTexcoords;
        public readonly int[] ArrayIndices;
        public readonly int TriangleCount;

        public TreeLevelPrimitive(MeshPrimitive Primitive, Matrix World)
        {
            MaterialName = "";
            IsLeaf = false;
            if (Primitive.Material != null)
            {
                MaterialName = Primitive.Material.Name;
                IsLeaf = Primitive.Material.Alpha == AlphaMode.BLEND;
            }

            GltfMeshData Data = new GltfMeshData(Primitive);
            IAccessorArray<System.Numerics.Vector2> Texcoords = Data.GetTextureCoordinates(0);
            ArrayPositions = new Vector3[Data.Positions.Count];
            ArrayNormals = new Vector3[Data.Positions.Count];
            ArrayTexcoords = new Vector2[Data.Positions.Count];
            for (int V = 0; V < ArrayPositions.Length; V++)
            {
                System.Numerics.Vector3 Position = Data.Positions[V];
                ArrayPositions[V] = Vector3.Transform(new Vector3(Position.X, Position.Y, Position.Z), World);
                if (Data.Normals != null)
                {
                    System.Numerics.Vector3 Normal = Data.Normals[V];
                    ArrayNormals[V] = Vector3.Normalize(Vector3.TransformNormal(new Vector3(Normal.X, Normal.Y, Normal.Z), World));
                }
                if (Texcoords != null)
                {
                    ArrayTexcoords[V] = new Vector2(Texcoords[V].X, Texcoords[V].Y);
                }
            }
            ArrayIndices = Data.ListVertexIndex.ToArray();
            TriangleCount = ArrayIndices.Length / 3;
        }

        public Vector3 GetTriangleCenter(int Triangle)
        {
            return (ArrayPositions[ArrayIndices[Triangle * 3]] + ArrayPositions[ArrayIndices[Triangle * 3 + 1]] + ArrayPositions[ArrayIndices[Triangle * 3 + 2]]) / 3f;
        }

        // Connected triangle groups: bark welds vertices at the same place, leaf cards that share a position stay apart.
        public List<TreeMeshPiece> GetConnectedPieces()
        {
            int[] ArrayParent = new int[ArrayPositions.Length];
            for (int V = 0; V < ArrayParent.Length; V++)
            {
                ArrayParent[V] = V;
            }

            if (!IsLeaf)
            {
                Dictionary<Vector3, int> DicFirstVertexByPlace = new Dictionary<Vector3, int>();
                for (int V = 0; V < ArrayPositions.Length; V++)
                {
                    Vector3 Place = new Vector3(MathF.Round(ArrayPositions[V].X / WeldStep), MathF.Round(ArrayPositions[V].Y / WeldStep), MathF.Round(ArrayPositions[V].Z / WeldStep));
                    int FirstVertex;
                    if (DicFirstVertexByPlace.TryGetValue(Place, out FirstVertex))
                    {
                        Join(ArrayParent, FirstVertex, V);
                    }
                    else
                    {
                        DicFirstVertexByPlace.Add(Place, V);
                    }
                }
            }

            for (int T = 0; T < TriangleCount; T++)
            {
                Join(ArrayParent, ArrayIndices[T * 3], ArrayIndices[T * 3 + 1]);
                Join(ArrayParent, ArrayIndices[T * 3], ArrayIndices[T * 3 + 2]);
            }

            Dictionary<int, List<int>> DicTrianglesByGroup = new Dictionary<int, List<int>>();
            List<List<int>> ListGroups = new List<List<int>>();
            for (int T = 0; T < TriangleCount; T++)
            {
                int Group = GetRoot(ArrayParent, ArrayIndices[T * 3]);
                List<int> ListTriangles;
                if (!DicTrianglesByGroup.TryGetValue(Group, out ListTriangles))
                {
                    ListTriangles = new List<int>();
                    DicTrianglesByGroup.Add(Group, ListTriangles);
                    ListGroups.Add(ListTriangles);
                }
                ListTriangles.Add(T);
            }

            List<TreeMeshPiece> ListPieces = new List<TreeMeshPiece>();
            foreach (List<int> ListTriangles in ListGroups)
            {
                ListPieces.Add(GetPiece(ListTriangles));
            }
            return ListPieces;
        }

        // The given triangles with only the vertices they use.
        public TreeMeshPiece GetPiece(List<int> ListTriangles)
        {
            Dictionary<int, int> DicPieceVertexBySource = new Dictionary<int, int>();
            List<int> ListSourceVertices = new List<int>();
            int[] ArrayPieceIndices = new int[ListTriangles.Count * 3];
            for (int T = 0; T < ListTriangles.Count; T++)
            {
                for (int C = 0; C < 3; C++)
                {
                    int SourceVertex = ArrayIndices[ListTriangles[T] * 3 + C];
                    int PieceVertex;
                    if (!DicPieceVertexBySource.TryGetValue(SourceVertex, out PieceVertex))
                    {
                        PieceVertex = ListSourceVertices.Count;
                        DicPieceVertexBySource.Add(SourceVertex, PieceVertex);
                        ListSourceVertices.Add(SourceVertex);
                    }
                    ArrayPieceIndices[T * 3 + C] = PieceVertex;
                }
            }

            Vector3[] ArrayPiecePositions = new Vector3[ListSourceVertices.Count];
            Vector3[] ArrayPieceNormals = new Vector3[ListSourceVertices.Count];
            Vector2[] ArrayPieceTexcoords = new Vector2[ListSourceVertices.Count];
            for (int V = 0; V < ListSourceVertices.Count; V++)
            {
                ArrayPiecePositions[V] = ArrayPositions[ListSourceVertices[V]];
                ArrayPieceNormals[V] = ArrayNormals[ListSourceVertices[V]];
                ArrayPieceTexcoords[V] = ArrayTexcoords[ListSourceVertices[V]];
            }
            return new TreeMeshPiece(MaterialName, IsLeaf, ArrayPiecePositions, ArrayPieceNormals, ArrayPieceTexcoords, ArrayPieceIndices);
        }

        static int GetRoot(int[] ArrayParent, int Vertex)
        {
            while (ArrayParent[Vertex] != Vertex)
            {
                ArrayParent[Vertex] = ArrayParent[ArrayParent[Vertex]];
                Vertex = ArrayParent[Vertex];
            }
            return Vertex;
        }

        static void Join(int[] ArrayParent, int First, int Second)
        {
            int FirstRoot = GetRoot(ArrayParent, First);
            int SecondRoot = GetRoot(ArrayParent, Second);
            if (FirstRoot != SecondRoot)
            {
                ArrayParent[SecondRoot] = FirstRoot;
            }
        }
    }
}
