using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Rules a world can be given: the printed ones, with an empty path, or those of a rules file. Only the name and the description of a file are read.
    public sealed class WorldRulesChoice
    {
        public readonly string RulesPath;
        public readonly string Name;
        public readonly string Description;

        private WorldRulesChoice()
        {
            RulesPath = string.Empty;
            Name = "Printed rules";
            Description = "Pathfinder 2e as printed.";
        }

        private WorldRulesChoice(string RulesPath)
        {
            this.RulesPath = RulesPath;
            using FileStream FS = new FileStream(WorldRules.FolderPath + RulesPath + WorldRules.FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            Name = BR.ReadString();
            Description = BR.ReadString();
        }

        // The printed rules, then every rules file by its path.
        public static List<WorldRulesChoice> GetChoices()
        {
            List<WorldRulesChoice> ListChoice = new List<WorldRulesChoice>();
            ListChoice.Add(new WorldRulesChoice());
            if (!Directory.Exists(WorldRules.FolderPath))
            {
                return ListChoice;
            }

            List<string> ListRulesPath = new List<string>();
            foreach (string FilePath in Directory.GetFiles(WorldRules.FolderPath, "*" + WorldRules.FileExtension, SearchOption.AllDirectories))
            {
                string FileName = FilePath.Substring(WorldRules.FolderPath.Length).Replace('\\', '/');
                ListRulesPath.Add(FileName.Substring(0, FileName.Length - WorldRules.FileExtension.Length));
            }

            ListRulesPath.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string RulesPath in ListRulesPath)
            {
                ListChoice.Add(new WorldRulesChoice(RulesPath));
            }

            return ListChoice;
        }
    }
}
