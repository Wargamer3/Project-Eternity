using System.Collections.Generic;
using System.Text.Json.Nodes;
using SharpGLTF.Runtime;
using SharpGLTF.Schema2;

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

        public NamedMorphMesh(Mesh SourceMesh, NodeInstance Node)
        {
            this.Node = Node;
            ListTargetName = new List<string>();
            foreach (JsonNode TargetName in SourceMesh.Extras[TargetNamesKey].AsArray())
            {
                ListTargetName.Add(TargetName.GetValue<string>());
            }
        }

        public static bool HasTargetNames(Mesh SourceMesh)
        {
            return SourceMesh.Extras != null && SourceMesh.Extras[TargetNamesKey] != null;
        }
    }
}
