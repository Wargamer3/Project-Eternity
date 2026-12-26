using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacks a body chains with what it strikes with, in order. The contacts are those the clips are authored with (MeleeStrikeMotion, and create_fist_combo.py for
    // the blows of bare hands).
    public static class ActionMoveset
    {
        private static readonly ActionAttack LeftJab = new ActionAttack("Left Jab", 0f, .30f, .24f, 55f);
        private static readonly ActionAttack RightCross = new ActionAttack("Right Cross", 0f, .30f, .24f, 55f);
        private static readonly ActionAttack LeftHook = new ActionAttack("Left Hook", 0f, .30f, .24f, 90f);
        private static readonly ActionAttack RightUppercut = new ActionAttack("Right Uppercut", 0f, .30f, .24f, 55f);
        private static readonly ActionAttack HighKick = new ActionAttack("High Kick", 0f, .34f, .34f, 90f);
        private static readonly ActionAttack OneHandedOverhead = new ActionAttack("One Handed Overhead", .14f, .58f, .26f, 80f);
        private static readonly ActionAttack OneHandedThrust = new ActionAttack("One Handed Thrust", .10f, .48f, .24f, 50f);
        private static readonly ActionAttack OneHandedSwing = new ActionAttack("Standing Melee Attack Horizontal", .55f, 1.08f, .38f, 150f);
        private static readonly ActionAttack TwoHandedSwing = new ActionAttack("Two Handed Swing", .12f, .64f, .34f, 170f);
        private static readonly ActionAttack TwoHandedOverhead = new ActionAttack("Two Handed Overhead", .14f, .68f, .42f, 90f);
        private static readonly ActionAttack TwoHandedThrust = new ActionAttack("Two Handed Thrust", .10f, .54f, .32f, 55f);
        private static readonly ActionAttack Bite = new ActionAttack("Bite", 0f, .40f, .40f, 70f);
        private static readonly ActionAttack ClawSwipe = new ActionAttack("Claw Swipe", 0f, .38f, .36f, 130f);
        private static readonly ActionAttack HeavySlam = new ActionAttack("Heavy Slam", 0f, .58f, .55f, 100f);

        private static readonly List<ActionAttack> ListBothFistsChain = new List<ActionAttack> { LeftJab, RightCross, LeftHook, HighKick };
        // The left arm carries a shield, or the right hand wears what it strikes with.
        private static readonly List<ActionAttack> ListRightFistChain = new List<ActionAttack> { RightCross, RightUppercut, HighKick };
        private static readonly List<ActionAttack> ListOneHandedChain = new List<ActionAttack> { OneHandedOverhead, OneHandedThrust, OneHandedSwing };
        private static readonly List<ActionAttack> ListOneHandedThrustingChain = new List<ActionAttack> { OneHandedThrust, OneHandedThrust, OneHandedOverhead };
        private static readonly List<ActionAttack> ListTwoHandedChain = new List<ActionAttack> { TwoHandedSwing, TwoHandedOverhead, TwoHandedSwing };
        private static readonly List<ActionAttack> ListTwoHandedThrustingChain = new List<ActionAttack> { TwoHandedThrust, TwoHandedThrust, TwoHandedSwing };
        private static readonly List<ActionAttack> ListBiteChain = new List<ActionAttack> { Bite };
        private static readonly List<ActionAttack> ListClawChain = new List<ActionAttack> { ClawSwipe, ClawSwipe };
        private static readonly List<ActionAttack> ListSlamChain = new List<ActionAttack> { HeavySlam };

        public static List<ActionAttack> GetChain(Weapon AttackWeapon, bool HasShield)
        {
            // The motion of its Strike says how the weapon or the body is used.
            switch (MeleeStrikeMotion.GetMotion(AttackWeapon).ClipName)
            {
                case "Bite":
                    return ListBiteChain;

                case "Claw Swipe":
                    return ListClawChain;

                case "Heavy Slam":
                    return ListSlamChain;

                case "One Handed Overhead":
                case "Standing Melee Attack Horizontal":
                    return ListOneHandedChain;

                case "One Handed Thrust":
                    return ListOneHandedThrustingChain;

                case "Two Handed Overhead":
                case "Two Handed Swing":
                    return ListTwoHandedChain;

                case "Two Handed Thrust":
                    return ListTwoHandedThrustingChain;

                default:
                    if (HasShield || IsWornOnHand(AttackWeapon))
                    {
                        return ListRightFistChain;
                    }

                    return ListBothFistsChain;
            }
        }

        // True for a body that strikes with its fists and its feet.
        public static bool StrikesWithFists(Weapon AttackWeapon, bool HasShield)
        {
            List<ActionAttack> ListChain = GetChain(AttackWeapon, HasShield);
            return ListChain == ListBothFistsChain || ListChain == ListRightFistChain;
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
