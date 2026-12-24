using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// The shape the morph targets give to a mesh. Each target adds its own move to the mesh at rest, so several expressions never stretch it.
    /// Only the span of vertices the targets in use move is computed, so a face can change every frame on a body of any size.
    /// </summary>
    public sealed class MorphPose
    {
        private readonly Vector3[] ArrayRestPosition;
        private readonly Vector3[] ArrayRestNormal;
        private readonly List<MorphTarget> ListTarget;
        private readonly float[] ArrayShownWeight;
        public readonly Vector3[] ArrayPosition;
        public readonly Vector3[] ArrayNormal;
        // The span of vertices the last pose changed, those that went back to rest included. The end is one past the last vertex.
        public int FirstChangedVertex;
        public int EndChangedVertex;

        public MorphPose(Vector3[] ArrayRestPosition, Vector3[] ArrayRestNormal, List<MorphTarget> ListTarget)
        {
            this.ArrayRestPosition = ArrayRestPosition;
            this.ArrayRestNormal = ArrayRestNormal;
            this.ListTarget = ListTarget;
            ArrayShownWeight = new float[ListTarget.Count];
            ArrayPosition = new Vector3[ArrayRestPosition.Length];
            ArrayNormal = new Vector3[ArrayRestNormal.Length];
            Array.Copy(ArrayRestPosition, ArrayPosition, ArrayRestPosition.Length);
            Array.Copy(ArrayRestNormal, ArrayNormal, ArrayRestNormal.Length);
        }

        /// <summary>
        /// The same shapes, at rest, for a mesh that repeats its vertices after the first ones, turned the other way, to draw the back of its faces.
        /// </summary>
        public MorphPose CopyWithBackFaces()
        {
            int FrontVertexCount = ArrayRestPosition.Length;
            Vector3[] ArrayBothRestPosition = new Vector3[FrontVertexCount * 2];
            Vector3[] ArrayBothRestNormal = new Vector3[FrontVertexCount * 2];
            for (int V = 0; V < FrontVertexCount; V++)
            {
                ArrayBothRestPosition[V] = ArrayRestPosition[V];
                ArrayBothRestPosition[FrontVertexCount + V] = ArrayRestPosition[V];
                ArrayBothRestNormal[V] = ArrayRestNormal[V];
                ArrayBothRestNormal[FrontVertexCount + V] = -ArrayRestNormal[V];
            }

            List<MorphTarget> ListBothTarget = new List<MorphTarget>();
            foreach (MorphTarget FrontTarget in ListTarget)
            {
                ListBothTarget.Add(FrontTarget.CopyWithBackFaces(FrontVertexCount));
            }

            return new MorphPose(ArrayBothRestPosition, ArrayBothRestNormal, ListBothTarget);
        }

        /// <summary>
        /// Gives the mesh the shape of those weights, one for each target. False when no vertex changes.
        /// </summary>
        public bool SetWeights(float[] ArrayWeight)
        {
            FindChangedVertices(ArrayWeight);
            int ChangedVertexCount = EndChangedVertex - FirstChangedVertex;
            if (ChangedVertexCount <= 0)
            {
                return false;
            }

            Array.Copy(ArrayRestPosition, FirstChangedVertex, ArrayPosition, FirstChangedVertex, ChangedVertexCount);
            Array.Copy(ArrayRestNormal, FirstChangedVertex, ArrayNormal, FirstChangedVertex, ChangedVertexCount);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                ArrayShownWeight[T] = ArrayWeight[T];
                if (ArrayWeight[T] != 0f)
                {
                    AddOffsets(ArrayPosition, ListTarget[T].FirstVertex, ListTarget[T].ArrayPositionOffset, ArrayWeight[T]);
                    AddOffsets(ArrayNormal, ListTarget[T].FirstVertex, ListTarget[T].ArrayNormalOffset, ArrayWeight[T]);
                }
            }

            NormalizeChangedNormals();
            return true;
        }

        // A new weight changes the vertices of its target, and those of the targets it is mixed with are computed again with them.
        private void FindChangedVertices(float[] ArrayWeight)
        {
            FirstChangedVertex = ArrayPosition.Length;
            EndChangedVertex = 0;
            bool HasNewWeight = false;
            for (int T = 0; T < ListTarget.Count; T++)
            {
                HasNewWeight |= ArrayWeight[T] != ArrayShownWeight[T];
                if (ArrayWeight[T] != 0f || ArrayShownWeight[T] != 0f)
                {
                    FirstChangedVertex = Math.Min(FirstChangedVertex, ListTarget[T].FirstVertex);
                    EndChangedVertex = Math.Max(EndChangedVertex, ListTarget[T].GetEndVertex());
                }
            }

            if (!HasNewWeight)
            {
                EndChangedVertex = 0;
            }
        }

        private static void AddOffsets(Vector3[] ArrayPose, int FirstVertex, Vector3[] ArrayOffset, float Weight)
        {
            Span<float> PoseValues = MemoryMarshal.Cast<Vector3, float>(ArrayPose.AsSpan(FirstVertex, ArrayOffset.Length));
            ReadOnlySpan<float> OffsetValues = MemoryMarshal.Cast<Vector3, float>(ArrayOffset.AsSpan());
            Span<System.Numerics.Vector<float>> PoseBlocks = MemoryMarshal.Cast<float, System.Numerics.Vector<float>>(PoseValues);
            ReadOnlySpan<System.Numerics.Vector<float>> OffsetBlocks = MemoryMarshal.Cast<float, System.Numerics.Vector<float>>(OffsetValues);
            for (int B = 0; B < PoseBlocks.Length; B++)
            {
                PoseBlocks[B] += OffsetBlocks[B] * Weight;
            }

            for (int V = PoseBlocks.Length * System.Numerics.Vector<float>.Count; V < PoseValues.Length; V++)
            {
                PoseValues[V] += OffsetValues[V] * Weight;
            }
        }

        private void NormalizeChangedNormals()
        {
            for (int V = FirstChangedVertex; V < EndChangedVertex; V++)
            {
                Vector3 Normal = ArrayNormal[V];
                float Length = MathF.Sqrt(Normal.X * Normal.X + Normal.Y * Normal.Y + Normal.Z * Normal.Z);
                if (Length > 0.0001f)
                {
                    float InverseLength = 1f / Length;
                    Normal.X *= InverseLength;
                    Normal.Y *= InverseLength;
                    Normal.Z *= InverseLength;
                    ArrayNormal[V] = Normal;
                }
            }
        }
    }
}
