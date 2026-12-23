using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// The geometry of a mesh, with smooth normals where the file has none. The primitives of a mesh are smoothed together, so no seam shows between them.
    /// </summary>
    public sealed class GltfMeshGeometry
    {
        // In the order of the mesh's primitives.
        public readonly List<GltfPrimitiveGeometry> ListPrimitive;

        public GltfMeshGeometry(GltfSceneData ModelData, Mesh SourceMesh)
        {
            ListPrimitive = new List<GltfPrimitiveGeometry>();
            foreach (MeshPrimitive ActivePrimitive in SourceMesh.Primitives)
            {
                ListPrimitive.Add(new GltfPrimitiveGeometry(ActivePrimitive, ModelData.GetMesh(ActivePrimitive)));
            }

            GltfSmoothNormals SmoothNormals = new GltfSmoothNormals();
            AddMissingNormals(SmoothNormals);
            for (int T = 0; T < ListPrimitive[0].MorphTargetCount; T++)
            {
                AddMissingNormals(SmoothNormals, T);
            }
        }

        private void AddMissingNormals(GltfSmoothNormals SmoothNormals)
        {
            bool AllHaveNormals = true;
            foreach (GltfPrimitiveGeometry ActivePrimitive in ListPrimitive)
            {
                AllHaveNormals = AllHaveNormals && ActivePrimitive.HasNormals;
            }

            if (AllHaveNormals)
            {
                return;
            }

            SmoothNormals.Clear();
            List<int[]> ListNormalIndex = new List<int[]>();
            foreach (GltfPrimitiveGeometry ActivePrimitive in ListPrimitive)
            {
                ListNormalIndex.Add(SmoothNormals.AddTriangles(ActivePrimitive.ArrayPosition, ActivePrimitive.ListVertexIndex));
            }

            for (int P = 0; P < ListPrimitive.Count; P++)
            {
                GltfPrimitiveGeometry ActivePrimitive = ListPrimitive[P];
                if (!ActivePrimitive.HasNormals)
                {
                    int[] ArrayNormalIndex = ListNormalIndex[P];
                    for (int V = 0; V < ArrayNormalIndex.Length; V++)
                    {
                        ActivePrimitive.ArrayNormal[V] = SmoothNormals.GetNormal(ArrayNormalIndex[V]);
                    }
                }
            }
        }

        // The normals of a morph target come from the mesh it makes when it applies fully.
        private void AddMissingNormals(GltfSmoothNormals SmoothNormals, int TargetIndex)
        {
            bool AllHaveNormals = true;
            foreach (GltfPrimitiveGeometry ActivePrimitive in ListPrimitive)
            {
                AllHaveNormals = AllHaveNormals && ActivePrimitive.ArrayTargetHasNormals[TargetIndex];
            }

            if (AllHaveNormals)
            {
                return;
            }

            SmoothNormals.Clear();
            List<int[]> ListNormalIndex = new List<int[]>();
            foreach (GltfPrimitiveGeometry ActivePrimitive in ListPrimitive)
            {
                Vector3[] ArrayMovedPosition = new Vector3[ActivePrimitive.ArrayPosition.Length];
                for (int V = 0; V < ArrayMovedPosition.Length; V++)
                {
                    ArrayMovedPosition[V] = ActivePrimitive.ArrayPosition[V] + ActivePrimitive.ArrayPositionDelta[V * ActivePrimitive.MorphTargetCount + TargetIndex];
                }

                ListNormalIndex.Add(SmoothNormals.AddTriangles(ArrayMovedPosition, ActivePrimitive.ListVertexIndex));
            }

            for (int P = 0; P < ListPrimitive.Count; P++)
            {
                GltfPrimitiveGeometry ActivePrimitive = ListPrimitive[P];
                if (!ActivePrimitive.ArrayTargetHasNormals[TargetIndex])
                {
                    int[] ArrayNormalIndex = ListNormalIndex[P];
                    for (int V = 0; V < ArrayNormalIndex.Length; V++)
                    {
                        ActivePrimitive.ArrayNormalDelta[V * ActivePrimitive.MorphTargetCount + TargetIndex] = SmoothNormals.GetNormal(ArrayNormalIndex[V]) - ActivePrimitive.ArrayNormal[V];
                    }
                }
            }
        }
    }
}
