using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The nodes of a town part's model, by name, and the box they fill (CFrame::GetBoundBox): read once for each file, for the part's other
    /// levels of detail, which take what a script, an animation or the clock does to the first.
    /// </summary>
    public class DungeonModelNodes
    {
        private static readonly Dictionary<string, DungeonModelNodes> DicNodesByPath = new Dictionary<string, DungeonModelNodes>();

        public readonly List<string> ListName;
        public readonly List<int> ListIndex;
        public readonly List<System.Numerics.Matrix4x4> ListLocal;
        public readonly List<List<int>> ListMaterialIndex;
        public Vector3 Lowest;
        public Vector3 Highest;

        private DungeonModelNodes(ModelRoot Root)
        {
            ListName = new List<string>();
            ListIndex = new List<int>();
            ListLocal = new List<System.Numerics.Matrix4x4>();
            ListMaterialIndex = new List<List<int>>();
            Lowest = new Vector3(float.MaxValue);
            Highest = new Vector3(float.MinValue);
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                ListName.Add(DungeonCollisionMesh.GetBaseName(ActiveNode.Name));
                ListIndex.Add(ActiveNode.LogicalIndex);
                ListLocal.Add(ActiveNode.LocalMatrix);
                ListMaterialIndex.Add(GetMaterialIndices(ActiveNode));
                AddToBox(ActiveNode);
            }
        }

        /// <summary>
        /// The nodes of the model at ModelPath, taken from Root the first time, or from the file when Root is null.
        /// </summary>
        public static DungeonModelNodes Get(string ModelPath, ModelRoot Root)
        {
            DungeonModelNodes Nodes;
            if (DicNodesByPath.TryGetValue(ModelPath, out Nodes))
            {
                return Nodes;
            }

            if (Root == null)
            {
                if (!File.Exists(ModelPath))
                {
                    return null;
                }

                Root = ModelRoot.Load(ModelPath);
            }

            Nodes = new DungeonModelNodes(Root);
            DicNodesByPath.Add(ModelPath, Nodes);
            return Nodes;
        }

        public static List<int> GetMaterialIndices(Node MeshNode)
        {
            List<int> ListMaterialIndex = new List<int>();
            if (MeshNode.Mesh == null)
            {
                return ListMaterialIndex;
            }

            foreach (MeshPrimitive ActivePrimitive in MeshNode.Mesh.Primitives)
            {
                if (ActivePrimitive.Material != null && !ListMaterialIndex.Contains(ActivePrimitive.Material.LogicalIndex))
                {
                    ListMaterialIndex.Add(ActivePrimitive.Material.LogicalIndex);
                }
            }

            return ListMaterialIndex;
        }

        private void AddToBox(Node MeshNode)
        {
            if (MeshNode.Mesh == null)
            {
                return;
            }

            System.Numerics.Matrix4x4 NodeWorld = MeshNode.WorldMatrix;
            foreach (MeshPrimitive ActivePrimitive in MeshNode.Mesh.Primitives)
            {
                Accessor PositionAccessor = ActivePrimitive.GetVertexAccessor("POSITION");
                if (PositionAccessor == null)
                {
                    continue;
                }

                foreach (System.Numerics.Vector3 ActivePosition in PositionAccessor.AsVector3Array())
                {
                    System.Numerics.Vector3 Placed = System.Numerics.Vector3.Transform(ActivePosition, NodeWorld);
                    Vector3 Point = new Vector3(Placed.X, Placed.Y, Placed.Z);
                    Lowest = Vector3.Min(Lowest, Point);
                    Highest = Vector3.Max(Highest, Point);
                }
            }
        }
    }
}
