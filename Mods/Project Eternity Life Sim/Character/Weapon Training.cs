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
        // Empty for a training with every weapon of the categories.
        private readonly List<string> ListWeaponTraitPath;
        // Base weapons the training is also for, besides those with one of the traits.
        private readonly List<string> ListBaseWeaponPath;
        // The one weapon the training is for, as one that remembers those who used it. Null for a training with every weapon described.
        private readonly Weapon OnlyWeapon;
        // The training is for the weapons this deity favors. Null for any other training.
        private readonly CharacterDeity FavoringDeity;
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

        public WeaponTraining(List<Weapon.WeaponCategories> ListWeaponCategory, List<string> ListWeaponTraitPath, List<string> ListBaseWeaponPath, Proficiency.ProficiencyRanks Rank)
            : this(ListWeaponCategory, ListWeaponTraitPath, Rank)
        {
            this.ListBaseWeaponPath = ListBaseWeaponPath;
        }

        public WeaponTraining(Weapon OnlyWeapon, Proficiency.ProficiencyRanks Rank)
        {
            this.OnlyWeapon = OnlyWeapon;
            this.Rank = Rank;
        }

        public WeaponTraining(CharacterDeity FavoringDeity, Proficiency.ProficiencyRanks Rank)
        {
            this.FavoringDeity = FavoringDeity;
            this.Rank = Rank;
        }

        /// <summary>
        /// True when the weapon is in one of the categories, in the required group when there is one, and has at least one of the traits when there are some.
        /// </summary>
        public bool AppliesTo(Weapon TrainedWeapon)
        {
            if (OnlyWeapon != null)
            {
                return TrainedWeapon == OnlyWeapon;
            }

            if (FavoringDeity != null)
            {
                return FavoringDeity.DevoteeBenefits.IsFavoriteWeapon(TrainedWeapon);
            }

            if (!ListWeaponCategory.Contains(TrainedWeapon.WeaponCategory) || (HasRequiredWeaponGroup && TrainedWeapon.WeaponGroup != RequiredWeaponGroup))
            {
                return false;
            }

            if (ListBaseWeaponPath != null && ListBaseWeaponPath.Contains(TrainedWeapon.GetBaseWeaponPath()))
            {
                return true;
            }

            if (ListWeaponTraitPath.Count == 0)
            {
                return ListBaseWeaponPath == null;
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
