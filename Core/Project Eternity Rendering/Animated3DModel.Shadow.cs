using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Rendering
{
    public partial class Animated3DModel
    {
        private readonly Dictionary<AnimatedPart, ModelShadowOutline> DicShadowOutlineByPart = new Dictionary<AnimatedPart, ModelShadowOutline>();
        private Vector3[] ArrayShadowPosition = Array.Empty<Vector3>();
        private Matrix[] ArrayShadowBone = Array.Empty<Matrix>();

        /// <summary>
        /// Adds the shadow of the current pose, placed by World. Parts nobody sees, glows, painted shadows and cards turned toward the camera cast nothing.
        /// </summary>
        internal void AddShadowVolumes(Matrix World, ModelShadowVolumes Volumes)
        {
            ApplyAnimationFrame();
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (!IsPartVisible(Part) || GetPartOpacity(Part, 1) <= 0 || IsPartAdditive(Part) || Part.IsShadowDecal || IsCameraFacingPart(Part))
                {
                    continue;
                }

                ModelShadowOutline Outline;
                if (!DicShadowOutlineByPart.TryGetValue(Part, out Outline))
                {
                    Outline = new ModelShadowOutline(Part.Indices, GetMergedVertices(Part));
                    DicShadowOutlineByPart.Add(Part, Outline);
                }

                PlaceShadowPositions(Part, Outline, World);
                Volumes.AddMesh(ArrayShadowPosition, Outline, Part.DoubleSided);
            }
        }

        /// <summary>
        /// For each vertex, the first one at the same place with the same bones: a mesh repeats its vertices where its normals or its texture break.
        /// </summary>
        private int[] GetMergedVertices(AnimatedPart Part)
        {
            Vector3[] ArrayPosition;
            SparseWeight8[] ArrayWeight;
            if (UsesGpuMesh)
            {
                ArrayPosition = Part.Gpu.BasePositions;
                ArrayWeight = Part.Gpu.SkinWeights;
            }
            else
            {
                ArrayPosition = new Vector3[Part.Decoder.VertexCount];
                ArrayWeight = new SparseWeight8[ArrayPosition.Length];
                for (int V = 0; V < ArrayPosition.Length; V++)
                {
                    ArrayPosition[V] = ToXna(Part.Decoder.GetPosition(V));
                    ArrayWeight[V] = Part.Decoder.GetSkinWeights(V);
                }
            }

            int[] ArrayMergedVertex = new int[ArrayPosition.Length];
            Dictionary<Vector3, int> DicVertexByPosition = new Dictionary<Vector3, int>();
            for (int V = 0; V < ArrayPosition.Length; V++)
            {
                ArrayMergedVertex[V] = V;
                int FirstVertex;
                if (!DicVertexByPosition.TryGetValue(ArrayPosition[V], out FirstVertex))
                {
                    DicVertexByPosition.Add(ArrayPosition[V], V);
                }
                else if (ArrayWeight[FirstVertex].Equals(ArrayWeight[V]))
                {
                    ArrayMergedVertex[V] = FirstVertex;
                }
            }

            return ArrayMergedVertex;
        }

        private void PlaceShadowPositions(AnimatedPart Part, ModelShadowOutline Outline, Matrix World)
        {
            int[] ArraySourceVertex = Outline.ArraySourceVertex;
            if (ArrayShadowPosition.Length < ArraySourceVertex.Length)
            {
                ArrayShadowPosition = new Vector3[ArraySourceVertex.Length];
            }

            IGeometryTransform Transform = GetPartTransform(Part);
            if (!UsesGpuMesh)
            {
                for (int V = 0; V < ArraySourceVertex.Length; V++)
                {
                    ArrayShadowPosition[V] = Vector3.Transform(ToXna(Part.Decoder.GetPosition(ArraySourceVertex[V], Transform)), World);
                }
            }
            else if (KeepsPosedPositions(Part))
            {
                for (int V = 0; V < ArraySourceVertex.Length; V++)
                {
                    Vector3.Transform(ref Part.Gpu.SortPositions[ArraySourceVertex[V]], ref World, out ArrayShadowPosition[V]);
                }
            }
            else
            {
                PoseShadowPositions(Part.Gpu, ArraySourceVertex, Transform is SkinnedTransform, World);
            }
        }

        // The mesh's morph targets are left out: only the GPU has them.
        private void PoseShadowPositions(GpuGeometry Gpu, int[] ArraySourceVertex, bool Skinned, Matrix World)
        {
            if (ArrayShadowBone.Length < Gpu.Bones.Length)
            {
                ArrayShadowBone = new Matrix[Gpu.Bones.Length];
            }

            for (int B = 0; B < Gpu.Bones.Length; B++)
            {
                Matrix.Multiply(ref Gpu.Bones[B], ref World, out ArrayShadowBone[B]);
            }

            for (int V = 0; V < ArraySourceVertex.Length; V++)
            {
                Vector3 Position = Gpu.BasePositions[ArraySourceVertex[V]];
                if (!Skinned)
                {
                    Vector3.Transform(ref Position, ref ArrayShadowBone[0], out ArrayShadowPosition[V]);
                    continue;
                }

                SparseWeight8 Weights = Gpu.SkinWeights[ArraySourceVertex[V]];
                Vector3 Sum = Vector3.Zero;
                AddShadowBone(ref Sum, Position, Weights.Index0, Weights.Weight0);
                AddShadowBone(ref Sum, Position, Weights.Index1, Weights.Weight1);
                AddShadowBone(ref Sum, Position, Weights.Index2, Weights.Weight2);
                AddShadowBone(ref Sum, Position, Weights.Index3, Weights.Weight3);
                AddShadowBone(ref Sum, Position, Weights.Index4, Weights.Weight4);
                AddShadowBone(ref Sum, Position, Weights.Index5, Weights.Weight5);
                AddShadowBone(ref Sum, Position, Weights.Index6, Weights.Weight6);
                AddShadowBone(ref Sum, Position, Weights.Index7, Weights.Weight7);
                ArrayShadowPosition[V] = Sum / Weights.WeightSum;
            }
        }

        private void AddShadowBone(ref Vector3 Sum, Vector3 Position, int Bone, float Weight)
        {
            if (Weight != 0)
            {
                Vector3 Posed;
                Vector3.Transform(ref Position, ref ArrayShadowBone[Bone], out Posed);
                Sum.X += Posed.X * Weight;
                Sum.Y += Posed.Y * Weight;
                Sum.Z += Posed.Z * Weight;
            }
        }
    }
}
