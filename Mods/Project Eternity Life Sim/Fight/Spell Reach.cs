using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much farther a spell makes a creature reach: with all its melee attacks, as one that grew, or only with its hands and the unarmed attacks it makes with them.
    public sealed class SpellReach
    {
        private readonly int BonusFeet;
        // The same for a creature that is Tiny without the spell.
        private readonly int TinyBonusFeet;
        // The unarmed attacks that reach farther, as Fist and Claw. Empty for every melee attack.
        private readonly List<string> ListAttackName;

        public SpellReach(int BonusFeet, int TinyBonusFeet, List<string> ListAttackName)
        {
            this.BonusFeet = BonusFeet;
            this.TinyBonusFeet = TinyBonusFeet;
            this.ListAttackName = ListAttackName;
        }

        public int GetBonusFeet(CharacterAncestry.CharacterSizes OwnSize)
        {
            if (OwnSize == CharacterAncestry.CharacterSizes.Tiny)
            {
                return TinyBonusFeet;
            }

            return BonusFeet;
        }

        // Attack: null for what the creature does with its bare hands, as a Grapple or a spell that touches.
        public bool AppliesTo(Weapon Attack)
        {
            if (Attack == null)
            {
                return true;
            }

            if (Attack.WeaponType != Weapon.WeaponTypes.Melee)
            {
                return false;
            }

            if (ListAttackName.Count == 0)
            {
                return true;
            }

            foreach (string AttackName in ListAttackName)
            {
                if (Attack.WeaponCategory == Weapon.WeaponCategories.Unarmed && Attack.Name.Contains(AttackName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
