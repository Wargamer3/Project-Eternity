using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// The vertices of a primitive in its rest pose, their bone weights, and what each morph target adds to them.
    /// </summary>
    public sealed class GltfPrimitiveGeometry
    {
        public readonly Vector3[] ArrayPosition;
        public readonly Vector3[] ArrayNormal;
        public readonly SparseWeight8[] ArraySkinWeight;
        public readonly int MorphTargetCount;
        // The morph targets of the first vertex, then those of the next one.
        public readonly Vector3[] ArrayPositionDelta;
        public readonly Vector3[] ArrayNormalDelta;
        internal readonly List<int> ListVertexIndex;
        internal readonly bool HasNormals;
        internal readonly bool[] ArrayTargetHasNormals;

        internal GltfPrimitiveGeometry(MeshPrimitive SourcePrimitive, GltfMeshData MeshData)
        {
            ListVertexIndex = MeshData.ListVertexIndex;
            ArrayPosition = new Vector3[MeshData.Positions.Count];
            MeshData.Positions.CopyTo(ArrayPosition, 0);
            ArrayNormal = new Vector3[ArrayPosition.Length];
            HasNormals = MeshData.Normals != null;
            if (HasNormals)
            {
                MeshData.Normals.CopyTo(ArrayNormal, 0);
            }

            ArraySkinWeight = new SparseWeight8[ArrayPosition.Length];
            if (MeshData.Joints != null && MeshData.Weights != null)
            {
                ReadSkinWeights(MeshData);
            }

            MorphTargetCount = SourcePrimitive.MorphTargetsCount;
            ArrayPositionDelta = new Vector3[ArrayPosition.Length * MorphTargetCount];
            ArrayNormalDelta = new Vector3[ArrayPositionDelta.Length];
            ArrayTargetHasNormals = new bool[MorphTargetCount];
            for (int T = 0; T < MorphTargetCount; T++)
            {
                IReadOnlyDictionary<string, Accessor> DicTargetAccessor = SourcePrimitive.GetMorphTargetAccessors(T);
                ReadDeltas(DicTargetAccessor, "POSITION", T, ArrayPositionDelta);
                ReadDeltas(DicTargetAccessor, "NORMAL", T, ArrayNormalDelta);
                ArrayTargetHasNormals[T] = DicTargetAccessor.ContainsKey("NORMAL");
            }
        }

        // The weights of a vertex always add up to one.
        private void ReadSkinWeights(GltfMeshData MeshData)
        {
            bool HasExtraBones = MeshData.ExtraJoints != null && MeshData.ExtraWeights != null;
            Vector4 ExtraJoints = Vector4.Zero;
            Vector4 ExtraWeights = Vector4.Zero;
            for (int V = 0; V < ArraySkinWeight.Length; V++)
            {
                Vector4 Joints = MeshData.Joints[V];
                Vector4 Weights = MeshData.Weights[V];
                float WeightSum = Vector4.Dot(Weights, Vector4.One);
                if (HasExtraBones)
                {
                    ExtraJoints = MeshData.ExtraJoints[V];
                    ExtraWeights = MeshData.ExtraWeights[V];
                    WeightSum += Vector4.Dot(ExtraWeights, Vector4.One);
                    ExtraWeights /= WeightSum;
                }

                Weights /= WeightSum;
                ArraySkinWeight[V] = SparseWeight8.CreateUnchecked(Joints, ExtraJoints, Weights, ExtraWeights);
            }
        }

        private void ReadDeltas(IReadOnlyDictionary<string, Accessor> DicTargetAccessor, string AttributeName, int TargetIndex, Vector3[] ArrayDelta)
        {
            Accessor TargetAccessor;
            if (DicTargetAccessor.TryGetValue(AttributeName, out TargetAccessor))
            {
                Vector3[] ArrayTargetDelta = new Vector3[ArrayPosition.Length];
                TargetAccessor.AsVector3Array().CopyTo(ArrayTargetDelta, 0);
                for (int V = 0; V < ArrayTargetDelta.Length; V++)
                {
                    ArrayDelta[V * MorphTargetCount + TargetIndex] = ArrayTargetDelta[V];
                }
            }
        }

        /// <summary>
        /// The place of a vertex once the pose moved its bones and its morph targets.
        /// </summary>
        public Vector3 GetPosition(int VertexIndex, IGeometryTransform Pose)
        {
            return Pose.TransformPosition(ArrayPosition[VertexIndex], GetVertexDeltas(ArrayPositionDelta, VertexIndex), ArraySkinWeight[VertexIndex]);
        }

        public Vector3 GetNormal(int VertexIndex, IGeometryTransform Pose)
        {
            return Pose.TransformNormal(ArrayNormal[VertexIndex], GetVertexDeltas(ArrayNormalDelta, VertexIndex), ArraySkinWeight[VertexIndex]);
        }

        private IReadOnlyList<Vector3> GetVertexDeltas(Vector3[] ArrayDelta, int VertexIndex)
        {
            if (MorphTargetCount == 0)
            {
                return ArrayDelta;
            }

            return new ArraySegment<Vector3>(ArrayDelta, VertexIndex * MorphTargetCount, MorphTargetCount);
        }
    }
}
