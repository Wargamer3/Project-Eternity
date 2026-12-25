using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Every spell the rules of a world offer: those under Life Sim/Spells, then those of the World Rules folders the rules name.
    // There are thousands of files. A character reads the spells it has one by one, and a reading behind the game gets all of them for what goes through the whole list.
    public sealed class SpellCatalog
    {
        private const string SpellFolder = "Spells/";
        private const string SpellExtension = ".pesp";
        // The folder of each ruleset under Life Sim/Spells for the actions of its creatures. No character learns or prepares one: each is read with the creature that has it.
        private const string CreatureActionFolder = "Creature Abilities";

        private readonly WorldRules Rules;
        private readonly ConcurrentDictionary<string, Spell> DicSpellByPath;
        // Null until the first need for the whole list.
        private Task<List<Spell>> Reading;
        private volatile bool IsReplaced;
        private volatile int ReadCount;
        private volatile int SpellCount;

        public SpellCatalog(WorldRules Rules)
        {
            this.Rules = Rules;
            DicSpellByPath = new ConcurrentDictionary<string, Spell>(StringComparer.OrdinalIgnoreCase);
        }

        // Started early, the reading is over when a screen lists the spells.
        public void Prepare()
        {
            if (Reading == null)
            {
                Reading = Task.Run(ReadSpells);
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
            if (SpellCount > 0)
            {
                Percent = ReadCount * 100 / SpellCount;
            }

            return "Reading the spells: " + Percent + "%";
        }

        // Another catalog takes its place, for other rules: nobody needs the end of the reading.
        public void Replace()
        {
            IsReplaced = true;
        }

        // Waits for the end of the reading.
        public List<Spell> GetSpells()
        {
            Prepare();
            return Reading.GetAwaiter().GetResult();
        }

        // Reads that spell alone when the reading has not come to it. Null for one the rules do not offer. The characters share it: each reads its own copy of what it takes.
        public Spell GetSpell(string RelativePath)
        {
            if (string.IsNullOrEmpty(RelativePath))
            {
                return null;
            }

            if (DicSpellByPath.TryGetValue(RelativePath, out Spell KnownSpell))
            {
                return KnownSpell;
            }

            if (!RuleContent.IsOffered(RelativePath, Rules) || !File.Exists(WorldRules.ContentFolderPath + SpellFolder + RelativePath + SpellExtension))
            {
                return null;
            }

            return ReadSpell(RelativePath);
        }

        private Spell ReadSpell(string RelativePath)
        {
            DicSpellByPath.TryAdd(RelativePath, new Spell(RelativePath, false));
            return DicSpellByPath[RelativePath];
        }

        private List<Spell> ReadSpells()
        {
            List<string> ListSpellPath = GetSpellPaths();
            SpellCount = ListSpellPath.Count;
            List<Spell> ListSpell = new List<Spell>(SpellCount);
            for (int S = 0; S < ListSpellPath.Count && !IsReplaced; S++)
            {
                ListSpell.Add(ReadSpell(ListSpellPath[S]));
                ReadCount = S + 1;
            }

            return ListSpell;
        }

        // The spells at the paths, in the order of the whole list, without the reading of the others.
        public List<Spell> GetSpellsAt(List<string> ListRelativePath)
        {
            SortedList<string, Spell> DicSpellByFilePath = new SortedList<string, Spell>(StringComparer.Ordinal);
            foreach (string RelativePath in ListRelativePath)
            {
                Spell ListedSpell = GetSpell(RelativePath);
                if (ListedSpell != null)
                {
                    DicSpellByFilePath[RelativePath.Replace('/', '\\') + SpellExtension] = ListedSpell;
                }
            }

            return new List<Spell>(DicSpellByFilePath.Values);
        }

        // The spells of every ruleset, then those of the folders of the rules.
        private List<string> GetSpellPaths()
        {
            const string RootFolder = WorldRules.ContentFolderPath + "Spells";
            List<string> ListSpellPath = new List<string>();
            if (!Directory.Exists(RootFolder))
            {
                return ListSpellPath;
            }

            List<string> ListFilePath = new List<string>(Directory.EnumerateFiles(RootFolder, "*" + SpellExtension));
            foreach (string RulesetFolder in Directory.EnumerateDirectories(RootFolder))
            {
                if (Path.GetFileName(RulesetFolder) == RuleContent.FolderName)
                {
                    continue;
                }

                ListFilePath.AddRange(Directory.EnumerateFiles(RulesetFolder, "*" + SpellExtension));
                foreach (string RulesetSubfolder in Directory.EnumerateDirectories(RulesetFolder))
                {
                    if (Path.GetFileName(RulesetSubfolder) != CreatureActionFolder)
                    {
                        ListFilePath.AddRange(Directory.EnumerateFiles(RulesetSubfolder, "*" + SpellExtension, SearchOption.AllDirectories));
                    }
                }
            }

            ListFilePath.Sort(StringComparer.Ordinal);
            foreach (string FilePath in ListFilePath)
            {
                ListSpellPath.Add(Path.ChangeExtension(Path.GetRelativePath(RootFolder, FilePath), null).Replace('\\', '/'));
            }

            foreach (string ContentFolder in Rules.ListContentFolder)
            {
                ListSpellPath.AddRange(RuleContent.GetFiles(SpellFolder, ContentFolder, SpellExtension));
            }

            return ListSpellPath;
        }
    }
}
