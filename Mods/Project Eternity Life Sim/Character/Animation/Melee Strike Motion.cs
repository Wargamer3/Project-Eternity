using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body motion of a melee Strike: its clip, and when the blow reaches the target in it.
    // The contact seconds are the ones the clips are authored with, in Tools/Blender/create_weapon_strikes.py.
    public sealed class MeleeStrikeMotion
    {
        private static readonly MeleeStrikeMotion UnarmedStrike = new MeleeStrikeMotion("Unarmed Strike", .36f);
        // The attacks of a body: jaws or horns, claws, and a tail, a hoof or a heavy limb, and the kick of a character. These are in create_creature_attacks.py.
        private static readonly MeleeStrikeMotion Bite = new MeleeStrikeMotion("Bite", .40f);
        private static readonly MeleeStrikeMotion ClawSwipe = new MeleeStrikeMotion("Claw Swipe", .38f);
        private static readonly MeleeStrikeMotion HeavySlam = new MeleeStrikeMotion("Heavy Slam", .58f);
        private static readonly MeleeStrikeMotion Kick = new MeleeStrikeMotion("Unarmed Kick", .42f);
        private static readonly MeleeStrikeMotion OneHandedSwing = new MeleeStrikeMotion("Standing Melee Attack Horizontal", 1.08f);
        private static readonly MeleeStrikeMotion OneHandedThrust = new MeleeStrikeMotion("One Handed Thrust", .48f);
        private static readonly MeleeStrikeMotion OneHandedOverhead = new MeleeStrikeMotion("One Handed Overhead", .58f);
        private static readonly MeleeStrikeMotion TwoHandedSwing = new MeleeStrikeMotion("Two Handed Swing", .64f);
        private static readonly MeleeStrikeMotion TwoHandedThrust = new MeleeStrikeMotion("Two Handed Thrust", .54f);
        private static readonly MeleeStrikeMotion TwoHandedOverhead = new MeleeStrikeMotion("Two Handed Overhead", .68f);
        // Against a body on the ground: a stomp and two low chops, in create_combat_maneuvers.py. The other Strikes pass over it.
        private static readonly MeleeStrikeMotion DownwardUnarmed = new MeleeStrikeMotion("Strike Down Unarmed", .50f);
        private static readonly MeleeStrikeMotion DownwardOneHanded = new MeleeStrikeMotion("Strike Down One Handed", .60f);
        private static readonly MeleeStrikeMotion DownwardTwoHanded = new MeleeStrikeMotion("Strike Down Two Handed", .70f);
        // From the ground, propped on the left hand: these are in create_prone_clips.py.
        private static readonly MeleeStrikeMotion ProneUnarmed = new MeleeStrikeMotion("Prone Strike Unarmed", .36f);
        private static readonly MeleeStrikeMotion ProneOneHanded = new MeleeStrikeMotion("Prone Strike One Handed", .42f);
        private static readonly MeleeStrikeMotion ProneTwoHanded = new MeleeStrikeMotion("Prone Strike Two Handed", .42f);

        // These are in create_reaching_strikes.py: on a foe farther than an arm and its weapon reach, a step as long as the leg goes;
        private static readonly MeleeStrikeMotion LungingUnarmed = new MeleeStrikeMotion("Lunge Unarmed", .44f);
        private static readonly MeleeStrikeMotion LungingOneHanded = new MeleeStrikeMotion("Lunge One Handed", .46f);
        private static readonly MeleeStrikeMotion LungingTwoHanded = new MeleeStrikeMotion("Lunge Two Handed", .52f);
        // on one that looks away and doesn't know the attacker is there, a hand over its mouth or a shaft against its throat;
        private static readonly MeleeStrikeMotion AmbushUnarmed = new MeleeStrikeMotion("Ambush Unarmed", .60f);
        private static readonly MeleeStrikeMotion AmbushOneHanded = new MeleeStrikeMotion("Ambush One Handed", .60f);
        private static readonly MeleeStrikeMotion AmbushTwoHanded = new MeleeStrikeMotion("Ambush Two Handed", .66f);
        // and at the end of a leap, the weapon raised on the way. The body is already in the middle of these clips (LeapMotion.RaisedSeconds).
        private static readonly MeleeStrikeMotion LeapingOneHanded = new MeleeStrikeMotion("Leaping Strike One Handed", .14f, LeapMotion.RaisedSeconds);
        private static readonly MeleeStrikeMotion LeapingTwoHanded = new MeleeStrikeMotion("Leaping Strike Two Handed", .14f, LeapMotion.RaisedSeconds);

        public readonly string ClipName;
        // From where the clip starts to the blow.
        public readonly float ContactSeconds;
        // Where the clip starts.
        public readonly float StartSeconds;

        private MeleeStrikeMotion(string ClipName, float ContactSeconds)
            : this(ClipName, ContactSeconds, 0f)
        {
        }

        private MeleeStrikeMotion(string ClipName, float ContactSeconds, float StartSeconds)
        {
            this.ClipName = ClipName;
            this.ContactSeconds = ContactSeconds;
            this.StartSeconds = StartSeconds;
        }

        // The creature struck was held from behind: its body shows it.
        public bool CatchesFromBehind()
        {
            return this == AmbushUnarmed || this == AmbushOneHanded || this == AmbushTwoHanded;
        }

        // The body strikes the way its attack is made, and with the weapon in one or two hands the way its group and its damage type are used.
        public static MeleeStrikeMotion GetMotion(Weapon StrikeWeapon)
        {
            if (IsBodyAttack(StrikeWeapon))
            {
                return GetBodyMotion(StrikeWeapon);
            }

            // The arm that wears its weapon punches with it.
            if (IsWorn(StrikeWeapon))
            {
                return UnarmedStrike;
            }

            bool TwoHanded = StrikeWeapon.HandType == Weapon.HandTypes.TwoHands;
            if (IsSwungOverhead(StrikeWeapon.WeaponGroup))
            {
                if (TwoHanded)
                {
                    return TwoHandedOverhead;
                }
                return OneHandedOverhead;
            }

            // The traits give the weapon its damage type.
            StrikeWeapon.EnsureTraits();
            if (StrikeWeapon.WeaponGroup == Weapon.WeaponGroups.Spear || StrikeWeapon.DamageType == "Piercing")
            {
                if (TwoHanded)
                {
                    return TwoHandedThrust;
                }
                return OneHandedThrust;
            }

            if (TwoHanded)
            {
                return TwoHandedSwing;
            }
            return OneHandedSwing;
        }

        // A creature bites with what pierces and slams with what is heavy, where a character kicks. A gauntlet and a light blow are a punch.
        private static MeleeStrikeMotion GetBodyMotion(Weapon StrikeWeapon)
        {
            // The traits give the attack its damage type.
            StrikeWeapon.EnsureTraits();
            bool IsCreatureAttack = StrikeWeapon.HasPrintedAttackBonus;
            if (StrikeWeapon.DamageType == "Slashing" || (IsCreatureAttack && IsClaw(StrikeWeapon)))
            {
                return ClawSwipe;
            }

            if (IsCreatureAttack && StrikeWeapon.DamageType == "Piercing")
            {
                return Bite;
            }

            if (StrikeWeapon.DamageType != "Bludgeoning" || StrikeWeapon.HasTraitNamed("Agile"))
            {
                return UnarmedStrike;
            }

            if (IsCreatureAttack)
            {
                return HeavySlam;
            }

            // A weapon worn on the hand strikes with that hand.
            if (StrikeWeapon.WeaponCategory != Weapon.WeaponCategories.Unarmed)
            {
                return UnarmedStrike;
            }

            return Kick;
        }

        // Claws swipe, even those that pierce as a fang does.
        private static bool IsClaw(Weapon StrikeWeapon)
        {
            return StrikeWeapon.Name.EndsWith("Claw", StringComparison.Ordinal) || StrikeWeapon.Name.EndsWith("Talon", StringComparison.Ordinal);
        }

        // At the end of a leap the body strikes feet first. A weapon is used as on the ground.
        public static MeleeStrikeMotion GetLeapingMotion(Weapon StrikeWeapon)
        {
            if (IsBodyAttack(StrikeWeapon))
            {
                return Kick;
            }

            return GetMotion(StrikeWeapon);
        }

        // A weapon in hand comes down from above at the end of a leap made to Strike.
        public static bool IsRaisedInLeap(Weapon HeldWeapon)
        {
            return HeldWeapon != null && HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && !IsBodyAttack(HeldWeapon) && !IsWorn(HeldWeapon);
        }

        public static MeleeStrikeMotion GetRaisedMotion(Weapon StrikeWeapon)
        {
            if (!IsRaisedInLeap(StrikeWeapon))
            {
                return Kick;
            }

            if (StrikeWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                return LeapingTwoHanded;
            }
            return LeapingOneHanded;
        }

        // A foe a step too far for the usual blow. A creature keeps the way its body attacks.
        public static MeleeStrikeMotion GetLungingMotion(Weapon StrikeWeapon)
        {
            if (IsBodyAttack(StrikeWeapon) || IsWorn(StrikeWeapon))
            {
                if (IsStrikeOfHands(StrikeWeapon))
                {
                    return LungingUnarmed;
                }
                return GetMotion(StrikeWeapon);
            }

            if (StrikeWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                return LungingTwoHanded;
            }
            return LungingOneHanded;
        }

        // A foe that looks away and doesn't know the attacker is there. A creature keeps the way its body attacks.
        public static MeleeStrikeMotion GetAmbushMotion(Weapon StrikeWeapon)
        {
            if (IsBodyAttack(StrikeWeapon) || IsWorn(StrikeWeapon))
            {
                if (IsStrikeOfHands(StrikeWeapon))
                {
                    return AmbushUnarmed;
                }
                return GetMotion(StrikeWeapon);
            }

            if (StrikeWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                return AmbushTwoHanded;
            }
            return AmbushOneHanded;
        }

        // A punch or a kick, which the hands can do as well.
        private static bool IsStrikeOfHands(Weapon StrikeWeapon)
        {
            MeleeStrikeMotion UsualMotion = GetMotion(StrikeWeapon);
            return UsualMotion == UnarmedStrike || UsualMotion == Kick;
        }

        private static bool IsWorn(Weapon StrikeWeapon)
        {
            return StrikeWeapon.GetShownVisual() != null && StrikeWeapon.GetShownVisual().IsWorn();
        }

        // A creature that lies on the ground is struck there.
        public static MeleeStrikeMotion GetDownwardMotion(Weapon StrikeWeapon)
        {
            if (IsBodyAttack(StrikeWeapon))
            {
                return DownwardUnarmed;
            }

            if (StrikeWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                return DownwardTwoHanded;
            }
            return DownwardOneHanded;
        }

        // A creature knocked prone strikes without standing up.
        public static MeleeStrikeMotion GetProneMotion(Weapon StrikeWeapon)
        {
            if (IsBodyAttack(StrikeWeapon))
            {
                return ProneUnarmed;
            }

            if (StrikeWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                return ProneTwoHanded;
            }
            return ProneOneHanded;
        }

        // What a prone creature does with its hands to reach someone, whatever it does there.
        public static MeleeStrikeMotion GetProneReach(string HandsName)
        {
            switch (HandsName)
            {
                case "One Handed":
                    return ProneOneHanded;

                case "Two Handed":
                    return ProneTwoHanded;

                default:
                    return ProneUnarmed;
            }
        }

        // A fist, a stance's attack or a gauntlet. A bestiary strike has no category or group of its own, and one of the body, as jaws, has no material.
        private static bool IsBodyAttack(Weapon StrikeWeapon)
        {
            if (StrikeWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed || StrikeWeapon.WeaponGroup == Weapon.WeaponGroups.Brawling)
            {
                return true;
            }

            return StrikeWeapon.HasPrintedAttackBonus && string.IsNullOrEmpty(StrikeWeapon.Material);
        }

        private static bool IsSwungOverhead(Weapon.WeaponGroups WeaponGroup)
        {
            return WeaponGroup == Weapon.WeaponGroups.Axe || WeaponGroup == Weapon.WeaponGroups.Hammer || WeaponGroup == Weapon.WeaponGroups.Pick || WeaponGroup == Weapon.WeaponGroups.Club;
        }
    }
}
