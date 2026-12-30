using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A setting picked in a list the world editor shows: a scene, an answer or a signal of the scenes, an item or a weapon to give, or a town or a group that
    // has an opinion of the household.
    public sealed class LogicListedName
    {
        public enum Sources { Scene, Answer, Signal, Gear, ReputationGroup }

        public const string NothingText = "(nothing)";

        public readonly Sources Source;
        public readonly string Name;

        public LogicListedName(Sources Source, string Name)
        {
            this.Source = Source;
            this.Name = Name;
        }

        public List<string> GetOfferedNames()
        {
            switch (Source)
            {
                case Sources.Scene:
                    return SceneCatalog.GetNames();

                case Sources.Answer:
                    return SceneCatalog.GetAnswerNames();

                case Sources.Signal:
                    return SceneCatalog.GetSignalNames();

                case Sources.ReputationGroup:
                    return TownLife.Book.Reputations.GetNames();

                default:
                    return GetGearRows();
            }
        }

        // Whether the scene or the gear has no file any more, or the world no such town or group. Answers and signals are not looked for: that would read every scene.
        public bool IsMissing()
        {
            switch (Source)
            {
                case Sources.Scene:
                    return !SceneCatalog.HasFile(Name);

                case Sources.Gear:
                    GearCatalog.GearKinds GearKind;
                    string GearPath;
                    return !GearCatalog.ReadRow(Name, out GearKind, out GearPath) || !GearCatalog.HasFile(GearKind, GearPath);

                case Sources.ReputationGroup:
                    return !TownLife.Book.Reputations.HasScore(Name);

                default:
                    return false;
            }
        }

        // Armor and shields are left out: a character wears one of each, so a gift would take the place of its own.
        private static List<string> GetGearRows()
        {
            List<string> ListGearRow = new List<string>();
            AddGearRows(ListGearRow, GearCatalog.GearKinds.Item);
            AddGearRows(ListGearRow, GearCatalog.GearKinds.Weapon);
            return ListGearRow;
        }

        private static void AddGearRows(List<string> ListGearRow, GearCatalog.GearKinds GearKind)
        {
            List<string> ListGearPath = new List<string>();
            GearCatalog.CopyPaths(GearKind, ListGearPath);
            foreach (string GearPath in ListGearPath)
            {
                ListGearRow.Add(GearCatalog.GetRowPrefix(GearKind) + GearPath);
            }
        }

        public override string ToString()
        {
            if (Name.Length == 0)
            {
                return NothingText;
            }

            return Name;
        }
    }
}
