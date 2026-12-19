using System.Text.Json;

namespace ProjectEternity.Core.Graphics
{
    // The leaf cards of the trunk or of one Limbs node. A trunk or a Limbs node without a Leaves node stays bare.
    public sealed class TreeLeavesNode
    {
        public const int SettingCount = 1;
        // The parent that means the trunk; any other parent is the index of a Limbs node.
        public const int TrunkParent = -1;

        public int Parent;
        // The share of leaf cards that stay.
        public float Density = 1f;

        public TreeLeavesNode(int Parent)
        {
            this.Parent = Parent;
        }

        public TreeLeavesNode(JsonElement Node)
        {
            Parent = Node.GetProperty("Parent").GetInt32();
            Density = Node.GetProperty("Density").GetSingle();
        }

        public void Write(Utf8JsonWriter Writer)
        {
            Writer.WriteStartObject();
            Writer.WriteNumber("Parent", Parent);
            Writer.WriteNumber("Density", Density);
            Writer.WriteEndObject();
        }

        public void ChangeDensity(int Direction)
        {
            Density = TreeGraph.StepSetting(Density, Direction, 0.05f, 0.05f, 1f);
        }

        public string GetDensityLabel()
        {
            return "Density " + TreeGraph.GetPercent(Density);
        }
    }
}
