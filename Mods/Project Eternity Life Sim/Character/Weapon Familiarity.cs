using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons a character grew up with, as those of its people: it uses the martial ones as simple weapons and the advanced ones as martial weapons.
    public sealed class WeaponFamiliarity
    {
        private readonly List<string> ListWeaponTraitPath;
        private readonly List<string> ListBaseWeaponPath;
        private readonly List<Weapon.WeaponGroups> ListWeaponGroup;
        // The level from which its critical hits with them have their critical specialization effect. 0 for never.
        public readonly int SpecializationLevel;
        // The advanced ones are simple weapons too.
        public readonly bool CountAsSimple;

        public WeaponFamiliarity(List<string> ListWeaponTraitPath, List<string> ListBaseWeaponPath, List<Weapon.WeaponGroups> ListWeaponGroup, int SpecializationLevel,
            bool CountAsSimple)
        {
            this.ListWeaponTraitPath = ListWeaponTraitPath;
            this.ListBaseWeaponPath = ListBaseWeaponPath;
            this.ListWeaponGroup = ListWeaponGroup;
            this.SpecializationLevel = SpecializationLevel;
            this.CountAsSimple = CountAsSimple;
        }

        // The groups of a list separated by |.
        public static List<Weapon.WeaponGroups> ReadGroups(string GroupNames)
        {
            List<Weapon.WeaponGroups> ListReadGroup = new List<Weapon.WeaponGroups>();
            foreach (string GroupName in GroupNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ListReadGroup.Add(Enum.Parse<Weapon.WeaponGroups>(GroupName));
            }

            return ListReadGroup;
        }

        public bool Includes(Weapon KnownWeapon)
        {
            if (KnownWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                return false;
            }

            if (ListWeaponGroup.Contains(KnownWeapon.WeaponGroup) || ListBaseWeaponPath.Contains(KnownWeapon.GetBaseWeaponPath()))
            {
                return true;
            }

            foreach (string WeaponTraitPath in ListWeaponTraitPath)
            {
                if (KnownWeapon.HasTraitAsset(WeaponTraitPath))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
