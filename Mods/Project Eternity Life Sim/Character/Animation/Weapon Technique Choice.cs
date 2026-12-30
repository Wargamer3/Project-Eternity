using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which technique a weapon is used with: the one it names, that of the weapon it is made from, or that of its group. One without a file, as the Strike of a creature, is used as
    // the weapon it is named after.
    public static class WeaponTechniqueChoice
    {
        private static readonly Dictionary<string, WeaponTechnique> DicTechniqueByWeaponPath = new Dictionary<string, WeaponTechnique>(StringComparer.OrdinalIgnoreCase);

        public static WeaponTechnique GetTechnique(Weapon UsedWeapon)
        {
            if (UsedWeapon.TechniqueName.Length > 0)
            {
                return WeaponTechnique.Get(UsedWeapon.TechniqueName);
            }

            string ModelWeaponPath = GetModelWeaponPath(UsedWeapon);
            if (ModelWeaponPath.Length > 0)
            {
                return GetTechnique(ModelWeaponPath);
            }

            if (UsedWeapon.WeaponType == Weapon.WeaponTypes.Melee && IsMadeWithBody(UsedWeapon))
            {
                return WeaponTechnique.Get(WeaponTechnique.BareHandsName);
            }

            return WeaponTechnique.Get(UsedWeapon.WeaponGroup.ToString());
        }

        // How the weapon is held for a shot: the Strike of a creature doesn't say that its crossbow takes both hands.
        public static Weapon.HandTypes GetShotHandType(Weapon ShotWeapon)
        {
            if (ShotWeapon.RelativePath.Length == 0 && ShotWeaponCatalog.HasWeapon(ShotWeapon.Name))
            {
                return ShotWeaponCatalog.GetWeapon(ShotWeapon.Name).HandType;
            }

            return ShotWeapon.HandType;
        }

        // The Strike of a creature doesn't say so: one that is made of nothing is.
        private static bool IsMadeWithBody(Weapon UsedWeapon)
        {
            return UsedWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed || (UsedWeapon.HasPrintedAttackBonus && string.IsNullOrEmpty(UsedWeapon.Material));
        }

        // Empty for a weapon that is like no other.
        private static string GetModelWeaponPath(Weapon UsedWeapon)
        {
            if (UsedWeapon.BaseWeaponPath.Length > 0)
            {
                return UsedWeapon.BaseWeaponPath;
            }

            if (UsedWeapon.RelativePath.Length == 0)
            {
                return WeaponNames.FindPath(UsedWeapon.Name);
            }

            return string.Empty;
        }

        private static WeaponTechnique GetTechnique(string WeaponPath)
        {
            WeaponTechnique FileTechnique;
            if (!DicTechniqueByWeaponPath.TryGetValue(WeaponPath, out FileTechnique))
            {
                FileTechnique = GetTechnique(new Weapon(WeaponPath, null));
                DicTechniqueByWeaponPath.Add(WeaponPath, FileTechnique);
            }

            return FileTechnique;
        }
    }
}
