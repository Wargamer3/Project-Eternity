using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Every feat the rules of a world offer: those under Life Sim/Feats, then those of the World Rules folders the rules name.
    // There are thousands of files. A character reads the feats it has one by one, and a reading behind the game gets all of them for what goes through the whole list.
    public sealed class FeatCatalog
    {
        private const string FeatFolder = "Feats/";
        private const string FeatExtension = ".peft";

        private readonly WorldRules Rules;
        private readonly ConcurrentDictionary<string, Feat> DicFeatByPath;
        // Null until the first need for the whole list.
        private Task<List<Feat>> Reading;
        private volatile bool IsReplaced;
        private volatile int ReadCount;
        private volatile int FeatCount;

        public FeatCatalog(WorldRules Rules)
        {
            this.Rules = Rules;
            DicFeatByPath = new ConcurrentDictionary<string, Feat>(StringComparer.OrdinalIgnoreCase);
        }

        // Started early, the reading is over when a screen lists the feats.
        public void Prepare()
        {
            if (Reading == null)
            {
                Reading = Task.Run(ReadFeats);
            }
        }

        public bool IsRead()
        {
            return Reading != null && Reading.IsCompleted;
        }

        // How far the reading is, for a screen that waits for it.
        public string GetReadingText()
        {
            int Percent = 0;
            if (FeatCount > 0)
            {
                Percent = ReadCount * 100 / FeatCount;
            }

            return "Reading the feats: " + Percent + "%";
        }

        // Another catalog takes its place, for other rules: nobody needs the end of the reading.
        public void Replace()
        {
            IsReplaced = true;
        }

        // Waits for the end of the reading.
        public List<Feat> GetFeats()
        {
            Prepare();
            return Reading.GetAwaiter().GetResult();
        }

        // Reads that feat alone when the reading has not come to it. Null for one the rules do not offer. The characters share it: each reads its own copy of what it takes.
        public Feat GetFeat(string RelativePath)
        {
            if (string.IsNullOrEmpty(RelativePath))
            {
                return null;
            }

            if (DicFeatByPath.TryGetValue(RelativePath, out Feat KnownFeat))
            {
                return KnownFeat;
            }

            if (!RuleContent.IsOffered(RelativePath, Rules) || !File.Exists(WorldRules.ContentFolderPath + FeatFolder + RelativePath + FeatExtension))
            {
                return null;
            }

            return ReadFeat(RelativePath);
        }

        private Feat ReadFeat(string RelativePath)
        {
            DicFeatByPath.TryAdd(RelativePath, new Feat(RelativePath, false));
            return DicFeatByPath[RelativePath];
        }

        private List<Feat> ReadFeats()
        {
            List<string> ListFeatPath = GetFeatPaths();
            FeatCount = ListFeatPath.Count;
            List<Feat> ListFeat = new List<Feat>(FeatCount);
            for (int F = 0; F < ListFeatPath.Count && !IsReplaced; F++)
            {
                ListFeat.Add(ReadFeat(ListFeatPath[F]));
                ReadCount = F + 1;
            }

            return ListFeat;
        }

        // The feats of every ruleset, then those of the folders of the rules.
        private List<string> GetFeatPaths()
        {
            const string RootFolder = WorldRules.ContentFolderPath + "Feats";
            List<string> ListFeatPath = new List<string>();
            if (!Directory.Exists(RootFolder))
            {
                return ListFeatPath;
            }

            List<string> ListFilePath = new List<string>(Directory.EnumerateFiles(RootFolder, "*" + FeatExtension, SearchOption.AllDirectories));
            ListFilePath.Sort(StringComparer.Ordinal);
            foreach (string FilePath in ListFilePath)
            {
                string RelativePath = Path.ChangeExtension(Path.GetRelativePath(RootFolder, FilePath), null).Replace('\\', '/');
                if (!RuleContent.IsRuleContent(RelativePath))
                {
                    ListFeatPath.Add(RelativePath);
                }
            }

            foreach (string ContentFolder in Rules.ListContentFolder)
            {
                ListFeatPath.AddRange(RuleContent.GetFiles(FeatFolder, ContentFolder, FeatExtension));
            }

            return ListFeatPath;
        }
    }
}
