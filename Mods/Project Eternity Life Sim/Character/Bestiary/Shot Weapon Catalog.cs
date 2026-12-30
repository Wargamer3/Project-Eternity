using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bows, crossbows, guns and slings that the Strikes of the creatures are named after. A stat block prints neither the group of a weapon nor its hands, and the weapon file has both.
    public static class ShotWeaponCatalog
    {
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
            string WeaponPath = WeaponNames.FindPath(StrikeName);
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
    }
}
