using System;
using System.Text.Json;

namespace ProjectEternity.Core.Graphics
{
    // The graph's first node: the scanned tree whose trunk starts the new one and how that trunk is bent.
    public sealed class TreeTrunkNode
    {
        public enum Settings { Source, Height, Girth, Bend, Lean }

        public const int SettingCount = 5;

        private static readonly Settings[] ArraySetting = new Settings[] { Settings.Source, Settings.Height, Settings.Girth, Settings.Bend, Settings.Lean };

        public string Source;
        // Multiplies the source's height before the tree is brought back to the forest's height, so it changes the proportions.
        public float Height = 1f;
        public float Girth = 1f;
        // How far the top leans away from the foot, in heights of the tree.
        public float Bend = 0.05f;
        // How much the whole tree tilts, in radians.
        public float Lean = 0f;

        public TreeTrunkNode(string Source)
        {
            this.Source = Source;
        }

        public TreeTrunkNode(JsonElement Node)
        {
            Source = Node.GetProperty("Source").GetString();
            Height = Node.GetProperty("Height").GetSingle();
            Girth = Node.GetProperty("Girth").GetSingle();
            Bend = Node.GetProperty("Bend").GetSingle();
            Lean = Node.GetProperty("Lean").GetSingle();
        }

        public void Write(Utf8JsonWriter Writer)
        {
            Writer.WriteStartObject();
            Writer.WriteString("Source", Source);
            Writer.WriteNumber("Height", Height);
            Writer.WriteNumber("Girth", Girth);
            Writer.WriteNumber("Bend", Bend);
            Writer.WriteNumber("Lean", Lean);
            Writer.WriteEndObject();
        }

        // One step of the setting up or down, within the range that still makes a tree. The source steps through the species' trees.
        public void ChangeSetting(Settings Setting, int Direction, TreeSpecies Species)
        {
            switch (Setting)
            {
                case Settings.Source:
                    int SourceIndex = Species.ListSources.IndexOf(Species.GetSource(Source));
                    Source = Species.ListSources[(SourceIndex + Direction + Species.ListSources.Count) % Species.ListSources.Count].Name;
                    return;

                case Settings.Height:
                    Height = TreeGraph.StepSetting(Height, Direction, 0.05f, 0.6f, 1.6f);
                    return;

                case Settings.Girth:
                    Girth = TreeGraph.StepSetting(Girth, Direction, 0.05f, 0.5f, 2f);
                    return;

                case Settings.Bend:
                    Bend = TreeGraph.StepSetting(Bend, Direction, 0.01f, 0f, 0.3f);
                    return;

                case Settings.Lean:
                    Lean = TreeGraph.StepSetting(Lean, Direction, 0.02f, 0f, 0.4f);
                    return;
            }
        }

        public string GetSettingLabel(Settings Setting, TreeSpecies Species)
        {
            switch (Setting)
            {
                case Settings.Source:
                    return "Trunk " + TreeGraph.GetShortName(Source, Species);

                case Settings.Height:
                    return "Height " + Height.ToString("0.00");

                case Settings.Girth:
                    return "Girth " + Girth.ToString("0.00");

                case Settings.Bend:
                    return "Bend " + Bend.ToString("0.00");

                default:
                    return "Lean " + Lean.ToString("0.00");
            }
        }

        public string GetTitle(TreeSpecies Species)
        {
            return "Trunk: " + TreeGraph.GetShortName(Source, Species);
        }

        public static Settings GetSetting(int Setting)
        {
            return ArraySetting[Setting];
        }
    }
}
