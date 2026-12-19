using System.Collections.Generic;

namespace ProjectEternity.Core.Graphics
{
    // Scanned trees that share their bark, so a limb of one can grow on the trunk of another.
    public sealed class TreeSpecies
    {
        public readonly string SpeciesKey;
        public string Name;
        public readonly List<TreePartSource> ListSources;

        public TreeSpecies(string SpeciesKey)
        {
            this.SpeciesKey = SpeciesKey;
            Name = SpeciesKey;
            ListSources = new List<TreePartSource>();
        }

        // The source with that name, or the first one when it is gone.
        public TreePartSource GetSource(string SourceName)
        {
            foreach (TreePartSource Source in ListSources)
            {
                if (Source.Name == SourceName)
                {
                    return Source;
                }
            }
            return ListSources[0];
        }

        // The words every source's name starts with, such as "European Beech" for "European Beech L 01" and "European Beech XL 02".
        public void SetNameFromSources()
        {
            string[] ArrayCommonWords = ListSources[0].Name.Split(' ');
            int CommonCount = ArrayCommonWords.Length;
            foreach (TreePartSource Source in ListSources)
            {
                string[] ArrayWords = Source.Name.Split(' ');
                int Shared = 0;
                while (Shared < CommonCount && Shared < ArrayWords.Length && ArrayWords[Shared] == ArrayCommonWords[Shared])
                {
                    Shared++;
                }
                CommonCount = Shared;
            }

            // A lone source drops its size and number.
            if (ListSources.Count == 1)
            {
                CommonCount = System.Math.Max(1, ArrayCommonWords.Length - 2);
            }
            else if (CommonCount == 0)
            {
                CommonCount = ArrayCommonWords.Length;
            }
            Name = string.Join(" ", ArrayCommonWords, 0, CommonCount);
        }
    }
}
