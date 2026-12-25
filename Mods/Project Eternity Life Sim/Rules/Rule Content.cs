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

        // The world changed its rules: the feats and spells either rules replace are read again, and those of its own folders take the place of the others'.
        public static void Refresh(WorldRules PreviousRules, WorldRules CurrentRules)
        {
            List<Feat> ListFeat = LifeSimCharacterParams.ListFeat;
            for (int F = ListFeat.Count - 1; F >= 0; F--)
            {
                string FeatPath = ListFeat[F].RelativePath;
                if (IsRuleContent(FeatPath))
                {
                    ListFeat.RemoveAt(F);
                }
                else if (PreviousRules.Replaces(FeatFolder + FeatPath) || CurrentRules.Replaces(FeatFolder + FeatPath))
                {
                    ListFeat[F] = new Feat(FeatPath);
                }
            }

            List<Spell> ListSpell = LifeSimCharacterParams.ListSpell;
            for (int S = ListSpell.Count - 1; S >= 0; S--)
            {
                string SpellPath = ListSpell[S].RelativePath;
                if (IsRuleContent(SpellPath))
                {
                    ListSpell.RemoveAt(S);
                }
                else if (PreviousRules.Replaces(SpellFolder + SpellPath) || CurrentRules.Replaces(SpellFolder + SpellPath))
                {
                    ListSpell[S] = new Spell(SpellPath);
                }
            }

            foreach (string ContentFolder in CurrentRules.ListContentFolder)
            {
                foreach (string FeatPath in GetFiles(FeatFolder, ContentFolder, ".peft"))
                {
                    ListFeat.Add(new Feat(FeatPath));
                }

                foreach (string SpellPath in GetFiles(SpellFolder, ContentFolder, ".pesp"))
                {
                    ListSpell.Add(new Spell(SpellPath));
                }
            }
        }

        private static List<string> GetFiles(string KindFolder, string ContentFolder, string FileExtension)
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
