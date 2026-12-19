using System;
using System.Collections.Generic;
using System.Text.Json;

namespace ProjectEternity.Core.Graphics
{
    // The node graph a kitbashed tree is made from, kept in the extras of the tree's glb so it can be made again: one trunk, the
    // Limbs nodes hanging from it, and the Leaves nodes hanging from the trunk or from a Limbs node. The editor numbers the nodes in
    // one row: the trunk first, then the Limbs nodes, then the Leaves nodes.
    public sealed class TreeGraph
    {
        public enum NodeKinds { Trunk, Limbs, Leaves }

        public const string ExtrasName = "TreeGraph";

        public string Species;
        public int Seed = 1;
        public TreeTrunkNode Trunk;
        public readonly List<TreeLimbsNode> ListLimbs;
        public readonly List<TreeLeavesNode> ListLeaves;

        // The starting graph: most of the trunk's own limbs, a few limbs from the rest of the species, and leaves on all of them.
        public TreeGraph(string Species, string TrunkSource)
        {
            this.Species = Species;
            Trunk = new TreeTrunkNode(TrunkSource);
            ListLimbs = new List<TreeLimbsNode>();
            ListLeaves = new List<TreeLeavesNode>();
            ListLimbs.Add(new TreeLimbsNode(TreeLimbsNode.Origins.Trunk, "", 0.85f));
            ListLimbs.Add(new TreeLimbsNode(TreeLimbsNode.Origins.Species, "", 0.2f));
            ListLeaves.Add(new TreeLeavesNode(TreeLeavesNode.TrunkParent));
            ListLeaves.Add(new TreeLeavesNode(0));
            ListLeaves.Add(new TreeLeavesNode(1));
        }

        public TreeGraph(JsonElement Graph)
        {
            Species = Graph.GetProperty("Species").GetString();
            Seed = Graph.GetProperty("Seed").GetInt32();
            Trunk = new TreeTrunkNode(Graph.GetProperty("Trunk"));
            ListLimbs = new List<TreeLimbsNode>();
            ListLeaves = new List<TreeLeavesNode>();
            foreach (JsonElement LimbsNode in Graph.GetProperty("Limbs").EnumerateArray())
            {
                ListLimbs.Add(new TreeLimbsNode(LimbsNode));
            }
            foreach (JsonElement LeavesNode in Graph.GetProperty("Leaves").EnumerateArray())
            {
                ListLeaves.Add(new TreeLeavesNode(LeavesNode));
            }
        }

        // The graph kept in a glb's asset extras, or null when the tree was not made by the kitbash.
        public static TreeGraph Read(string FilePath)
        {
            using (JsonDocument Document = JsonDocument.Parse(new TreeGlbChunks(FilePath).ArrayJson))
            {
                JsonElement Asset;
                JsonElement Extras;
                JsonElement Graph;
                if (Document.RootElement.TryGetProperty("asset", out Asset) && Asset.TryGetProperty("extras", out Extras) && Extras.TryGetProperty(ExtrasName, out Graph))
                {
                    return new TreeGraph(Graph);
                }
            }
            return null;
        }

        public void Write(Utf8JsonWriter Writer)
        {
            Writer.WriteStartObject();
            Writer.WriteString("Species", Species);
            Writer.WriteNumber("Seed", Seed);
            Writer.WritePropertyName("Trunk");
            Trunk.Write(Writer);
            Writer.WriteStartArray("Limbs");
            foreach (TreeLimbsNode LimbsNode in ListLimbs)
            {
                LimbsNode.Write(Writer);
            }
            Writer.WriteEndArray();
            Writer.WriteStartArray("Leaves");
            foreach (TreeLeavesNode LeavesNode in ListLeaves)
            {
                LeavesNode.Write(Writer);
            }
            Writer.WriteEndArray();
            Writer.WriteEndObject();
        }

        // A new species starts over from its first tree, with the starting graph.
        public static TreeGraph CreateForSpecies(TreeSpecies NewSpecies, int Seed)
        {
            TreeGraph NewGraph = new TreeGraph(NewSpecies.Name, NewSpecies.ListSources[0].Name);
            NewGraph.Seed = Seed;
            return NewGraph;
        }

        public int GetNodeCount()
        {
            return 1 + ListLimbs.Count + ListLeaves.Count;
        }

        public NodeKinds GetNodeKind(int Node)
        {
            if (Node == 0)
            {
                return NodeKinds.Trunk;
            }
            if (Node <= ListLimbs.Count)
            {
                return NodeKinds.Limbs;
            }
            return NodeKinds.Leaves;
        }

        public static int GetLimbsNode(int LimbsIndex)
        {
            return 1 + LimbsIndex;
        }

        public int GetLeavesNode(int LeavesIndex)
        {
            return 1 + ListLimbs.Count + LeavesIndex;
        }

        // The node a Leaves node hangs from: the trunk or a Limbs node.
        public int GetParentNode(TreeLeavesNode LeavesNode)
        {
            if (LeavesNode.Parent == TreeLeavesNode.TrunkParent)
            {
                return 0;
            }
            return GetLimbsNode(LeavesNode.Parent);
        }

        public string GetTitle(int Node, TreeSpecies GraphSpecies)
        {
            switch (GetNodeKind(Node))
            {
                case NodeKinds.Trunk:
                    return Trunk.GetTitle(GraphSpecies);

                case NodeKinds.Limbs:
                    return ListLimbs[Node - 1].GetTitle(GraphSpecies);

                default:
                    return "Leaves " + GetPercent(ListLeaves[Node - 1 - ListLimbs.Count].Density);
            }
        }

        public int GetSettingCount(int Node)
        {
            switch (GetNodeKind(Node))
            {
                case NodeKinds.Trunk:
                    return TreeTrunkNode.SettingCount;

                case NodeKinds.Limbs:
                    return TreeLimbsNode.SettingCount;

                default:
                    return TreeLeavesNode.SettingCount;
            }
        }

        public string GetSettingLabel(int Node, int Setting, TreeSpecies GraphSpecies)
        {
            switch (GetNodeKind(Node))
            {
                case NodeKinds.Trunk:
                    return Trunk.GetSettingLabel(TreeTrunkNode.GetSetting(Setting), GraphSpecies);

                case NodeKinds.Limbs:
                    return ListLimbs[Node - 1].GetSettingLabel(TreeLimbsNode.GetSetting(Setting), GraphSpecies);

                default:
                    return ListLeaves[Node - 1 - ListLimbs.Count].GetDensityLabel();
            }
        }

        public void ChangeSetting(int Node, int Setting, int Direction, TreeSpecies GraphSpecies)
        {
            switch (GetNodeKind(Node))
            {
                case NodeKinds.Trunk:
                    Trunk.ChangeSetting(TreeTrunkNode.GetSetting(Setting), Direction, GraphSpecies);
                    return;

                case NodeKinds.Limbs:
                    ListLimbs[Node - 1].ChangeSetting(TreeLimbsNode.GetSetting(Setting), Direction, GraphSpecies);
                    return;

                default:
                    ListLeaves[Node - 1 - ListLimbs.Count].ChangeDensity(Direction);
                    return;
            }
        }

        // A new Limbs node takes limbs from the whole species, over the whole trunk, with its own leaves. Returns its node.
        public int AddLimbs()
        {
            ListLimbs.Add(new TreeLimbsNode(TreeLimbsNode.Origins.Species, "", 0.2f));
            ListLeaves.Add(new TreeLeavesNode(ListLimbs.Count - 1));
            return GetLimbsNode(ListLimbs.Count - 1);
        }

        // Leaves for the trunk or a Limbs node that has none. Returns the new node.
        public int AddLeaves(int Parent)
        {
            ListLeaves.Add(new TreeLeavesNode(Parent));
            return GetLeavesNode(ListLeaves.Count - 1);
        }

        // The parent of a node that can take a Leaves node: TrunkParent for the trunk, the Limbs index for a Limbs node.
        public int GetLeafParent(int Node)
        {
            if (GetNodeKind(Node) == NodeKinds.Trunk)
            {
                return TreeLeavesNode.TrunkParent;
            }
            return Node - 1;
        }

        public bool HasLeaves(int Parent)
        {
            foreach (TreeLeavesNode LeavesNode in ListLeaves)
            {
                if (LeavesNode.Parent == Parent)
                {
                    return true;
                }
            }
            return false;
        }

        public void LinkLeaves(int LeavesIndex, int Parent)
        {
            ListLeaves[LeavesIndex].Parent = Parent;
        }

        // Removes a Limbs node with its leaves, or a Leaves node. The trunk stays.
        public void DeleteNode(int Node)
        {
            if (GetNodeKind(Node) == NodeKinds.Leaves)
            {
                ListLeaves.RemoveAt(Node - 1 - ListLimbs.Count);
                return;
            }

            int LimbsIndex = Node - 1;
            ListLimbs.RemoveAt(LimbsIndex);
            for (int L = ListLeaves.Count - 1; L >= 0; L--)
            {
                if (ListLeaves[L].Parent == LimbsIndex)
                {
                    ListLeaves.RemoveAt(L);
                }
                else if (ListLeaves[L].Parent > LimbsIndex)
                {
                    ListLeaves[L].Parent--;
                }
            }
        }

        // The share of the leaf cards of the trunk or of a Limbs node that stay; none without a Leaves node.
        public float GetLeafDensity(int Parent)
        {
            foreach (TreeLeavesNode LeavesNode in ListLeaves)
            {
                if (LeavesNode.Parent == Parent)
                {
                    return LeavesNode.Density;
                }
            }
            return 0f;
        }

        public static float StepSetting(float Value, int Direction, float Size, float Least, float Most)
        {
            return Math.Clamp(MathF.Round((Value + Direction * Size) / Size) * Size, Least, Most);
        }

        public static string GetPercent(float Share)
        {
            return Convert.ToInt32(Share * 100f) + "%";
        }

        // A scanned tree's name without its species, such as XL 02 for European Beech XL 02.
        public static string GetShortName(string SourceName, TreeSpecies GraphSpecies)
        {
            if (SourceName.StartsWith(GraphSpecies.Name))
            {
                return SourceName.Substring(GraphSpecies.Name.Length).Trim();
            }
            return SourceName;
        }
    }
}
