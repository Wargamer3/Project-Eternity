using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// A mesh of a model whose morph targets have names, for an owner that shapes it by name, such as the expressions of a face.
    /// </summary>
    public sealed class NamedMorphMesh
    {
        private const string TargetNamesKey = "targetNames";

        // The node that carries the mesh and the weights of its targets.
        public readonly NodeInstance Node;
        // In the order the weights number them.
        public readonly List<string> ListTargetName;
        // The weights its owner gave last. The node only holds the eight largest.
        private readonly float[] ArrayGivenWeight;
        private SparseWeight8 GivenNodeWeights;

        public NamedMorphMesh(Mesh SourceMesh, NodeInstance Node)
        {
            this.Node = Node;
            ListTargetName = new List<string>();
            foreach (JsonNode TargetName in SourceMesh.Extras[TargetNamesKey].AsArray())
            {
                ListTargetName.Add(TargetName.GetValue<string>());
            }

            ArrayGivenWeight = new float[ListTargetName.Count];
        }

        /// <summary>
        /// Shapes the mesh until its node takes the weights of another pose: one weight for each target.
        /// </summary>
        public void SetWeights(float[] ArrayWeight)
        {
            Array.Copy(ArrayWeight, ArrayGivenWeight, ArrayGivenWeight.Length);
            GivenNodeWeights = SparseWeight8.Create(ArrayWeight);
            Node.MorphWeights = GivenNodeWeights;
        }

        /// <summary>
        /// Copies every weight the owner gave. False once the node took those of another pose.
        /// </summary>
        public bool CopyGivenWeights(float[] ArrayMorphWeight)
        {
            if (!Node.MorphWeights.Equals(GivenNodeWeights))
            {
                return false;
            }

            Array.Copy(ArrayGivenWeight, ArrayMorphWeight, ArrayGivenWeight.Length);
            return true;
        }

        public static bool HasTargetNames(Mesh SourceMesh)
        {
            return SourceMesh.Extras != null && SourceMesh.Extras[TargetNamesKey] != null;
        }
    }
}
