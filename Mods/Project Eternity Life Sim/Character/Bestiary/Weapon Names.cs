using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the weapon file that something without a file is named after, as the Strike of a creature.
    public static class WeaponNames
    {
        private static readonly Dictionary<string, string> DicWeaponPathByCompactName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // The runes come before the name of the weapon, as in Flaming Composite Longbow, so the first words leave one by one. Empty when no weapon file has the name.
        public static string FindPath(string StrikeName)
        {
            if (DicWeaponPathByCompactName.Count == 0)
            {
                ReadPaths();
            }

            string WeaponName = StrikeName;
            string WeaponPath;
            while (!DicWeaponPathByCompactName.TryGetValue(GetCompactName(WeaponName), out WeaponPath))
            {
                int NextWord = WeaponName.IndexOf(' ') + 1;
                if (NextWord == 0)
                {
                    return string.Empty;
                }

                WeaponName = WeaponName.Substring(NextWord);
            }

            return WeaponPath;
        }

        private static void ReadPaths()
        {
            List<string> ListWeaponPath = new List<string>();
            GearCatalog.CopyPaths(GearCatalog.GearKinds.Weapon, ListWeaponPath);
            foreach (string WeaponPath in ListWeaponPath)
            {
                string WeaponName = WeaponPath.Substring(WeaponPath.LastIndexOf('/') + 1);
                int ReferenceStart = WeaponName.IndexOf(" [", StringComparison.Ordinal);
                if (ReferenceStart > 0)
                {
                    WeaponName = WeaponName.Substring(0, ReferenceStart);
                }

                // The same weapon printed in two books has two files, and either will do.
                DicWeaponPathByCompactName.TryAdd(GetCompactName(WeaponName), WeaponPath);
            }

            // Living Bow and Phantom Bow don't say which bow they are, and they reach as far as a long one.
            string LongbowPath;
            if (DicWeaponPathByCompactName.TryGetValue("Longbow", out LongbowPath))
            {
                DicWeaponPathByCompactName.TryAdd("Bow", LongbowPath);
            }
        }

        // A stat block can print Short Bow for Shortbow, or Dragon Mouth Pistol for Dragon-Mouth Pistol.
        private static string GetCompactName(string WeaponName)
        {
            return WeaponName.Replace(" ", string.Empty).Replace("-", string.Empty);
        }
    }
}
