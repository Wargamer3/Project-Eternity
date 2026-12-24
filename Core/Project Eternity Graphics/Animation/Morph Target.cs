using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// How far a morph target moves the vertices of a mesh at full weight, over the span of vertices that holds all those it moves.
    /// </summary>
    public sealed class MorphTarget
    {
        public readonly int FirstVertex;
        public readonly Vector3[] ArrayPositionOffset;
        public readonly Vector3[] ArrayNormalOffset;

        // Each list has one offset for each vertex of the mesh, or none at all when the file has none.
        public MorphTarget(int MeshVertexCount, IList<System.Numerics.Vector3> ListMeshPositionOffset, IList<System.Numerics.Vector3> ListMeshNormalOffset)
        {
            int LastVertex = -1;
            for (int V = 0; V < MeshVertexCount; V++)
            {
                if (GetOffset(ListMeshPositionOffset, V) != Vector3.Zero || GetOffset(ListMeshNormalOffset, V) != Vector3.Zero)
                {
                    if (LastVertex < 0)
                    {
                        FirstVertex = V;
                    }

                    LastVertex = V;
                }
            }

            ArrayPositionOffset = new Vector3[LastVertex + 1 - FirstVertex];
            ArrayNormalOffset = new Vector3[LastVertex + 1 - FirstVertex];
            for (int V = FirstVertex; V <= LastVertex; V++)
            {
                ArrayPositionOffset[V - FirstVertex] = GetOffset(ListMeshPositionOffset, V);
                ArrayNormalOffset[V - FirstVertex] = GetOffset(ListMeshNormalOffset, V);
            }
        }

        private MorphTarget(int FirstVertex, Vector3[] ArrayPositionOffset, Vector3[] ArrayNormalOffset)
        {
            this.FirstVertex = FirstVertex;
            this.ArrayPositionOffset = ArrayPositionOffset;
            this.ArrayNormalOffset = ArrayNormalOffset;
        }

        /// <summary>
        /// The same move for a mesh that repeats its vertices after the first ones, turned the other way, to draw the back of its faces.
        /// </summary>
        public MorphTarget CopyWithBackFaces(int FrontVertexCount)
        {
            Vector3[] ArrayBothPositionOffset = new Vector3[FrontVertexCount + ArrayPositionOffset.Length];
            Vector3[] ArrayBothNormalOffset = new Vector3[FrontVertexCount + ArrayNormalOffset.Length];
            for (int V = 0; V < ArrayPositionOffset.Length; V++)
            {
                ArrayBothPositionOffset[V] = ArrayPositionOffset[V];
                ArrayBothPositionOffset[FrontVertexCount + V] = ArrayPositionOffset[V];
                ArrayBothNormalOffset[V] = ArrayNormalOffset[V];
                ArrayBothNormalOffset[FrontVertexCount + V] = -ArrayNormalOffset[V];
            }

            return new MorphTarget(FirstVertex, ArrayBothPositionOffset, ArrayBothNormalOffset);
        }

        // One past the last vertex the target moves.
        public int GetEndVertex()
        {
            return FirstVertex + ArrayPositionOffset.Length;
        }

        private static Vector3 GetOffset(IList<System.Numerics.Vector3> ListMeshOffset, int Vertex)
        {
            if (Vertex >= ListMeshOffset.Count)
            {
                return Vector3.Zero;
            }

            System.Numerics.Vector3 Offset = ListMeshOffset[Vertex];
            return new Vector3(Offset.X, Offset.Y, Offset.Z);
        }
    }
}
