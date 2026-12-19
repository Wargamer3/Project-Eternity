using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A proficiency rank a character has with the weapons a feat describes, such as simple and martial weapons with the monk trait.
    /// </summary>
    public sealed class WeaponTraining
    {
        private readonly List<Weapon.WeaponCategories> ListWeaponCategory;
        private readonly bool HasRequiredWeaponGroup;
        private readonly Weapon.WeaponGroups RequiredWeaponGroup;
        private readonly List<string> ListWeaponTraitPath;
        public readonly Proficiency.ProficiencyRanks Rank;

        public WeaponTraining(List<Weapon.WeaponCategories> ListWeaponCategory, List<string> ListWeaponTraitPath, Proficiency.ProficiencyRanks Rank)
        {
            this.ListWeaponCategory = ListWeaponCategory;
            this.ListWeaponTraitPath = ListWeaponTraitPath;
            this.Rank = Rank;
        }

        public WeaponTraining(List<Weapon.WeaponCategories> ListWeaponCategory, Weapon.WeaponGroups RequiredWeaponGroup, List<string> ListWeaponTraitPath,
            Proficiency.ProficiencyRanks Rank)
            : this(ListWeaponCategory, ListWeaponTraitPath, Rank)
        {
            HasRequiredWeaponGroup = true;
            this.RequiredWeaponGroup = RequiredWeaponGroup;
        }

        /// <summary>
        /// True when the weapon is in one of the categories, in the required group when there is one, and has at least one of the traits.
        /// </summary>
        public bool AppliesTo(Weapon TrainedWeapon)
        {
            if (!ListWeaponCategory.Contains(TrainedWeapon.WeaponCategory) || (HasRequiredWeaponGroup && TrainedWeapon.WeaponGroup != RequiredWeaponGroup))
            {
                return false;
            }

            foreach (string WeaponTraitPath in ListWeaponTraitPath)
            {
                if (TrainedWeapon.HasTraitAsset(WeaponTraitPath))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
