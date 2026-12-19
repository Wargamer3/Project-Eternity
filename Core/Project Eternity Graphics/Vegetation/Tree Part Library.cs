using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.Core.Graphics
{
    // The scanned trees of a folder split into parts, grouped by species.
    public sealed class TreePartLibrary
    {
        public readonly List<TreeSpecies> ListSpecies;

        public TreePartLibrary(string Folder)
        {
            ListSpecies = new List<TreeSpecies>();
            if (!Directory.Exists(Folder))
            {
                return;
            }

            string[] ArrayFiles = Directory.GetFiles(Folder, "*.glb");
            Array.Sort(ArrayFiles, StringComparer.OrdinalIgnoreCase);
            Dictionary<string, TreeSpecies> DicSpeciesByKey = new Dictionary<string, TreeSpecies>();
            foreach (string FilePath in ArrayFiles)
            {
                TreePartSource Source = new TreePartSource(FilePath);
                if (Source.ListLimbs.Count == 0)
                {
                    continue;
                }

                TreeSpecies Species;
                if (!DicSpeciesByKey.TryGetValue(Source.SpeciesKey, out Species))
                {
                    Species = new TreeSpecies(Source.SpeciesKey);
                    DicSpeciesByKey.Add(Source.SpeciesKey, Species);
                    ListSpecies.Add(Species);
                }
                Species.ListSources.Add(Source);
            }

            foreach (TreeSpecies Species in ListSpecies)
            {
                Species.SetNameFromSources();
            }
        }

        // The species with that name, or the first one when it is gone.
        public TreeSpecies GetSpecies(string SpeciesName)
        {
            foreach (TreeSpecies Species in ListSpecies)
            {
                if (Species.Name == SpeciesName)
                {
                    return Species;
                }
            }
            return ListSpecies[0];
        }
    }
}
