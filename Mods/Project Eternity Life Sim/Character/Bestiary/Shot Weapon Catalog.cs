using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bows, crossbows, guns and slings that the Strikes of the creatures are named after. A stat block prints neither the group of a weapon nor its hands, and the weapon file has both.
    public static class ShotWeaponCatalog
    {
        private static readonly Dictionary<string, string> DicWeaponPathByCompactName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // The weapon is null for a Strike that shoots none of them.
        private static readonly Dictionary<string, Weapon> DicWeaponByStrikeName = new Dictionary<string, Weapon>(StringComparer.OrdinalIgnoreCase);

        public static bool HasWeapon(string StrikeName)
        {
            return GetWeapon(StrikeName) != null;
        }

        public static Weapon GetWeapon(string StrikeName)
        {
            Weapon NamedWeapon;
            if (!DicWeaponByStrikeName.TryGetValue(StrikeName, out NamedWeapon))
            {
                NamedWeapon = LoadShotWeapon(StrikeName);
                DicWeaponByStrikeName.Add(StrikeName, NamedWeapon);
            }

            return NamedWeapon;
        }

        private static Weapon LoadShotWeapon(string StrikeName)
        {
            string WeaponPath = FindPath(StrikeName);
            if (WeaponPath.Length == 0)
            {
                return null;
            }

            Weapon NamedWeapon = new Weapon(WeaponPath, null);
            NamedWeapon.EnsureTraits();
            switch (NamedWeapon.WeaponGroup)
            {
                case Weapon.WeaponGroups.Bow:
                case Weapon.WeaponGroups.Crossbow:
                case Weapon.WeaponGroups.Firearm:
                case Weapon.WeaponGroups.Sling:
                    // A bola is of the group of the slings, but it is thrown, and an attack of the body, as a spark, isn't held.
                    if (NamedWeapon.ThrownRangeFeet > 0f || NamedWeapon.GetShownVisual() == null)
                    {
                        return null;
                    }

                    return NamedWeapon;

                default:
                    return null;
            }
        }

        // The runes come before the name of the weapon, as in Flaming Composite Longbow, so the first words leave one by one. Empty when no weapon file has the name.
        private static string FindPath(string StrikeName)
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
