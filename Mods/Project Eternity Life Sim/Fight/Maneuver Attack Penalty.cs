using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much the maneuvers of a creature suffer from the attacks it already made this turn, instead of the usual multiple attack penalty.
    public sealed class ManeuverAttackPenalty
    {
        public readonly int SecondAttackPenalty;
        public readonly int LaterAttackPenalty;
        // The trait the weapon it uses must have. Empty for any weapon, or a bare hand.
        public readonly string WeaponTraitPath;

        public ManeuverAttackPenalty(int SecondAttackPenalty, int LaterAttackPenalty, string WeaponTraitPath)
        {
            this.SecondAttackPenalty = SecondAttackPenalty;
            this.LaterAttackPenalty = LaterAttackPenalty;
            this.WeaponTraitPath = WeaponTraitPath;
        }

        // The penalty after that many attacks, never higher than the one given. ManeuverWeapon: null for a bare hand, an agile attack.
        public int Lower(int UsualPenalty, int EarlierAttacks, Weapon ManeuverWeapon)
        {
            bool HasNeededTrait = WeaponTraitPath.Length == 0 || ManeuverWeapon == null || ManeuverWeapon.HasTraitAsset(WeaponTraitPath);
            if (EarlierAttacks <= 0 || !HasNeededTrait)
            {
                return UsualPenalty;
            }

            if (EarlierAttacks == 1)
            {
                return Math.Min(UsualPenalty, SecondAttackPenalty);
            }

            return Math.Min(UsualPenalty, LaterAttackPenalty);
        }
    }
}
