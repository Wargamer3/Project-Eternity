using System;
using System.Text.Json;

namespace ProjectEternity.Core.Graphics
{
    // A set of limbs on the trunk, each limb a whole scanned limb with its forks. Limbs of the trunk's own tree keep their place and
    // turn a little around the trunk; limbs taken from another tree go anywhere around it. Only limbs that met their trunk between
    // Lowest and Highest, as shares of its height, are taken.
    public sealed class TreeLimbsNode
    {
        public enum Origins { Trunk, Species, Tree }
        public enum Settings { Origin, Share, Lowest, Highest, Scale, Turn }

        public const int SettingCount = 6;

        private static readonly Origins[] ArrayOrigin = new Origins[] { Origins.Trunk, Origins.Species, Origins.Tree };
        private static readonly Settings[] ArraySetting = new Settings[] { Settings.Origin, Settings.Share, Settings.Lowest, Settings.Highest, Settings.Scale, Settings.Turn };

        public Origins Origin;
        // The scanned tree the limbs come from when the origin is Tree.
        public string TreeName;
        // Limbs of the trunk's tree: the share that stays. Limbs from elsewhere: their count, as a share of the trunk's limbs.
        public float Share;
        public float Lowest = 0f;
        public float Highest = 1f;
        public float Scale = 1f;
        // How far a limb of the trunk's tree turns around the trunk, in radians.
        public float Turn = 0.35f;

        public TreeLimbsNode(Origins Origin, string TreeName, float Share)
        {
            this.Origin = Origin;
            this.TreeName = TreeName;
            this.Share = Share;
        }

        public TreeLimbsNode(JsonElement Node)
        {
            Origin = Enum.Parse<Origins>(Node.GetProperty("Origin").GetString());
            TreeName = Node.GetProperty("TreeName").GetString();
            Share = Node.GetProperty("Share").GetSingle();
            Lowest = Node.GetProperty("Lowest").GetSingle();
            Highest = Node.GetProperty("Highest").GetSingle();
            Scale = Node.GetProperty("Scale").GetSingle();
            Turn = Node.GetProperty("Turn").GetSingle();
        }

        public void Write(Utf8JsonWriter Writer)
        {
            Writer.WriteStartObject();
            Writer.WriteString("Origin", Origin.ToString());
            Writer.WriteString("TreeName", TreeName);
            Writer.WriteNumber("Share", Share);
            Writer.WriteNumber("Lowest", Lowest);
            Writer.WriteNumber("Highest", Highest);
            Writer.WriteNumber("Scale", Scale);
            Writer.WriteNumber("Turn", Turn);
            Writer.WriteEndObject();
        }

        // The origin steps through the trunk's tree, any tree of the species, then each tree of the species by name.
        public void ChangeSetting(Settings Setting, int Direction, TreeSpecies Species)
        {
            switch (Setting)
            {
                case Settings.Origin:
                    ChangeOrigin(Direction, Species);
                    return;

                case Settings.Share:
                    Share = TreeGraph.StepSetting(Share, Direction, 0.05f, 0.05f, 1f);
                    return;

                case Settings.Lowest:
                    Lowest = TreeGraph.StepSetting(Lowest, Direction, 0.05f, 0f, Highest - 0.05f);
                    return;

                case Settings.Highest:
                    Highest = TreeGraph.StepSetting(Highest, Direction, 0.05f, Lowest + 0.05f, 1f);
                    return;

                case Settings.Scale:
                    Scale = TreeGraph.StepSetting(Scale, Direction, 0.05f, 0.5f, 1.6f);
                    return;

                case Settings.Turn:
                    Turn = TreeGraph.StepSetting(Turn, Direction, 0.05f, 0f, 1.5f);
                    return;
            }
        }

        void ChangeOrigin(int Direction, TreeSpecies Species)
        {
            int Choices = Species.ListSources.Count + 2;
            int Choice = Convert.ToInt32(Origin);
            if (Origin == Origins.Tree)
            {
                Choice = 2 + Species.ListSources.IndexOf(Species.GetSource(TreeName));
            }

            Choice = (Choice + Direction + Choices) % Choices;
            if (Choice < 2)
            {
                Origin = ArrayOrigin[Choice];
                TreeName = "";
                return;
            }

            Origin = Origins.Tree;
            TreeName = Species.ListSources[Choice - 2].Name;
        }

        public string GetSettingLabel(Settings Setting, TreeSpecies Species)
        {
            switch (Setting)
            {
                case Settings.Origin:
                    return "From " + GetOriginName(Species);

                case Settings.Share:
                    if (Origin == Origins.Trunk)
                    {
                        return "Keep " + TreeGraph.GetPercent(Share);
                    }
                    return "Count " + TreeGraph.GetPercent(Share) + " of trunk's";

                case Settings.Lowest:
                    return "From height " + TreeGraph.GetPercent(Lowest);

                case Settings.Highest:
                    return "To height " + TreeGraph.GetPercent(Highest);

                case Settings.Scale:
                    return "Size " + Scale.ToString("0.00");

                default:
                    return "Turn " + Turn.ToString("0.00");
            }
        }

        string GetOriginName(TreeSpecies Species)
        {
            switch (Origin)
            {
                case Origins.Trunk:
                    return "trunk's tree";

                case Origins.Species:
                    return "any " + Species.Name;

                default:
                    return TreeGraph.GetShortName(TreeName, Species);
            }
        }

        public string GetTitle(TreeSpecies Species)
        {
            return "Limbs: " + GetOriginName(Species);
        }

        // Whether a limb that met its trunk at this share of the trunk's height belongs to the set.
        public bool IsInBand(float Rise)
        {
            return Rise >= Lowest && Rise <= Highest;
        }

        public static Settings GetSetting(int Setting)
        {
            return ArraySetting[Setting];
        }
    }
}
