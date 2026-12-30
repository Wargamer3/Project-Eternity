using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a body strikes with in an action fight, and the blows it chains with it.
    public static class ActionMoveset
    {
        public static List<ChainedBlow> GetChain(Weapon AttackWeapon, bool HasShield)
        {
            // The traits give the weapon its damage type.
            AttackWeapon.EnsureTraits();
            return AttackWeapon.GetTechnique().GetChainedBlows(GetGrip(AttackWeapon, HasShield), AttackWeapon.DamageType);
        }

        private static TechniqueChain.Grips GetGrip(Weapon AttackWeapon, bool HasShield)
        {
            switch (AttackWeapon.GetTechnique().GetHandsName(AttackWeapon.HandType))
            {
                case "Two Handed":
                    return TechniqueChain.Grips.BothHands;

                case "One Handed":
                    return TechniqueChain.Grips.OneHand;
            }

            // The left arm carries a shield, or the right hand wears what it strikes with.
            if (HasShield || IsWornOnHand(AttackWeapon))
            {
                return TechniqueChain.Grips.OneHand;
            }

            return TechniqueChain.Grips.FreeHands;
        }

        // A gauntlet, or a blade on the forearm. The attacks of a creature have no category.
        private static bool IsWornOnHand(Weapon AttackWeapon)
        {
            return AttackWeapon.WeaponCategory != Weapon.WeaponCategories.Unarmed && !AttackWeapon.HasPrintedAttackBonus;
        }

        // What a combatant strikes with: its usual melee attack, another weapon it holds, or its fists when it only holds one that shoots. Null for a creature that has none of them.
        public static Weapon GetWeapon(PlayerCharacter Combatant)
        {
            Weapon UsualWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Combatant);
            if (UsualWeapon != null && UsualWeapon.WeaponType != Weapon.WeaponTypes.Range)
            {
                return UsualWeapon;
            }

            foreach (Weapon HeldWeapon in FightRoll.WeaponsOf(Combatant))
            {
                if (HeldWeapon.WeaponType != Weapon.WeaponTypes.Range)
                {
                    return HeldWeapon;
                }
            }

            return Combatant.Combat.UnarmedAttack;
        }

        // How fast the attacks of the weapon go: an agile one is quicker, and one for two hands slower.
        public static float GetSpeed(Weapon AttackWeapon)
        {
            AttackWeapon.EnsureTraits();
            if (AttackWeapon.HasTraitNamed("Agile"))
            {
                return 1.35f;
            }

            if (AttackWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                return 1f;
            }

            return 1.15f;
        }
    }
}
