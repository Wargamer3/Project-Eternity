using System.Collections.Generic;
using System.Numerics;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// The normals of vertices without any: those at the same place share the mean of the triangles around them, the largest ones counting the most.
    /// </summary>
    internal sealed class GltfSmoothNormals
    {
        private readonly Dictionary<Vector3, int> DicNormalIndexByPosition;
        private readonly List<Vector3> ListNormalSum;

        public GltfSmoothNormals()
        {
            DicNormalIndexByPosition = new Dictionary<Vector3, int>();
            ListNormalSum = new List<Vector3>();
        }

        public void Clear()
        {
            DicNormalIndexByPosition.Clear();
            ListNormalSum.Clear();
        }

        /// <summary>
        /// Adds the triangles of a primitive. Gives the index of the normal each vertex uses, for GetNormal once every primitive is there.
        /// </summary>
        public int[] AddTriangles(Vector3[] ArrayPosition, List<int> ListVertexIndex)
        {
            int[] ArrayNormalIndex = new int[ArrayPosition.Length];
            for (int V = 0; V < ArrayPosition.Length; V++)
            {
                int NormalIndex;
                if (!DicNormalIndexByPosition.TryGetValue(ArrayPosition[V], out NormalIndex))
                {
                    NormalIndex = ListNormalSum.Count;
                    DicNormalIndexByPosition.Add(ArrayPosition[V], NormalIndex);
                    ListNormalSum.Add(Vector3.Zero);
                }

                ArrayNormalIndex[V] = NormalIndex;
            }

            for (int I = 0; I < ListVertexIndex.Count; I += 3)
            {
                int FirstVertex = ListVertexIndex[I];
                int SecondVertex = ListVertexIndex[I + 1];
                int ThirdVertex = ListVertexIndex[I + 2];
                Vector3 Direction = Vector3.Cross(ArrayPosition[SecondVertex] - ArrayPosition[FirstVertex], ArrayPosition[ThirdVertex] - ArrayPosition[FirstVertex]);
                if (IsFinite(Direction))
                {
                    ListNormalSum[ArrayNormalIndex[FirstVertex]] += Direction;
                    ListNormalSum[ArrayNormalIndex[SecondVertex]] += Direction;
                    ListNormalSum[ArrayNormalIndex[ThirdVertex]] += Direction;
                }
            }

            return ArrayNormalIndex;
        }

        public Vector3 GetNormal(int NormalIndex)
        {
            Vector3 Normal = Vector3.Normalize(ListNormalSum[NormalIndex]);
            if (IsFinite(Normal) && Normal.LengthSquared() > 0.5f)
            {
                return Normal;
            }

            // No triangle gives this normal a direction.
            return Vector3.UnitZ;
        }

        private static bool IsFinite(Vector3 Value)
        {
            return FloatingPoint.IsFinite(Value.X) && FloatingPoint.IsFinite(Value.Y) && FloatingPoint.IsFinite(Value.Z);
        }
    }
}
