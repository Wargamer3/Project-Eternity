using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The feats and spells that belong to the rules of some worlds only. They are in the folders under World Rules, and a world offers those of the folders its rules name.
    public static class RuleContent
    {
        public const string FolderName = "World Rules";
        private const string FeatFolder = "Feats/";
        private const string SpellFolder = "Spells/";

        // The path of a feat or a spell, under the folder of its kind.
        public static bool IsRuleContent(string RelativePath)
        {
            return RelativePath.Replace('\\', '/').StartsWith(FolderName + "/", StringComparison.OrdinalIgnoreCase);
        }

        // The folders a world can name, with feats or spells in them.
        public static List<string> GetFolders()
        {
            List<string> ListFolder = new List<string>();
            foreach (string KindFolder in new string[] { FeatFolder, SpellFolder })
            {
                string RootFolder = WorldRules.ContentFolderPath + KindFolder + FolderName;
                if (!Directory.Exists(RootFolder))
                {
                    continue;
                }

                foreach (string FolderPath in Directory.EnumerateDirectories(RootFolder))
                {
                    if (!ListFolder.Contains(Path.GetFileName(FolderPath)))
                    {
                        ListFolder.Add(Path.GetFileName(FolderPath));
                    }
                }
            }

            ListFolder.Sort(StringComparer.OrdinalIgnoreCase);
            return ListFolder;
        }

        // The feats and spells of a folder of rules are offered in the worlds whose rules name it, and the others everywhere.
        public static bool IsOffered(string RelativePath, WorldRules Rules)
        {
            if (!IsRuleContent(RelativePath))
            {
                return true;
            }

            foreach (string ContentFolder in Rules.ListContentFolder)
            {
                if (RelativePath.Replace('\\', '/').StartsWith(FolderName + "/" + ContentFolder + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // Rules without folders nor replacements of their own offer the printed feats and spells.
        public static bool ChangesContent(WorldRules Rules)
        {
            return Rules.ListContentFolder.Count > 0 || Rules.ListContentReplacement.Count > 0;
        }

        // The files of a folder of rules, by their path under the folder of their kind.
        public static List<string> GetFiles(string KindFolder, string ContentFolder, string FileExtension)
        {
            List<string> ListRelativePath = new List<string>();
            string RootFolder = WorldRules.ContentFolderPath + KindFolder;
            string SearchedFolder = RootFolder + FolderName + "/" + ContentFolder;
            if (!Directory.Exists(SearchedFolder))
            {
                return ListRelativePath;
            }

            foreach (string FilePath in Directory.EnumerateFiles(SearchedFolder, "*" + FileExtension, SearchOption.AllDirectories))
            {
                ListRelativePath.Add(Path.ChangeExtension(Path.GetRelativePath(RootFolder, FilePath), null).Replace('\\', '/'));
            }

            ListRelativePath.Sort(StringComparer.Ordinal);
            return ListRelativePath;
        }
    }
}
