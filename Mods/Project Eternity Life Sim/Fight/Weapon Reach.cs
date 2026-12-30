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
        // It counts for every melee weapon it holds, whatever its hands and its reach, and for its unarmed attacks of this name. Null for a reach that doesn't.
        private readonly string AttackName;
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

        public WeaponReach(string AttackName, int Feet)
            : this(string.Empty, 0, Feet)
        {
            this.AttackName = AttackName;
        }

        public bool AppliesTo(Weapon HeldWeapon, int HoldingHands)
        {
            if (AttackName != null)
            {
                bool IsNamedAttack = HeldWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed && string.Equals(HeldWeapon.Name, AttackName, StringComparison.OrdinalIgnoreCase);
                return HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && (HoldingHands > 0 || IsNamedAttack);
            }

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
