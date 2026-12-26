using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much farther a feature of a character has it reach with a base weapon it holds in that many hands, or with every melee weapon without reach it holds in both.
    public sealed class WeaponReach
    {
        private const string ReachTraitName = "Reach";

        // Empty for every melee weapon without reach.
        private readonly string BaseWeaponPath;
        private readonly int Hands;
        public readonly int Feet;

        public WeaponReach(string BaseWeaponPath, int Hands, int Feet)
        {
            this.BaseWeaponPath = BaseWeaponPath;
            this.Hands = Hands;
            this.Feet = Feet;
        }

        public WeaponReach(int Feet)
            : this(string.Empty, 2, Feet)
        {
        }

        public bool AppliesTo(Weapon HeldWeapon, int HoldingHands)
        {
            if (HoldingHands != Hands)
            {
                return false;
            }

            if (BaseWeaponPath.Length > 0)
            {
                return string.Equals(HeldWeapon.GetBaseWeaponPath(), BaseWeaponPath, StringComparison.OrdinalIgnoreCase);
            }

            return HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && HeldWeapon.WeaponCategory != Weapon.WeaponCategories.Unarmed && !HeldWeapon.HasTraitNamed(ReachTraitName);
        }
    }
}
