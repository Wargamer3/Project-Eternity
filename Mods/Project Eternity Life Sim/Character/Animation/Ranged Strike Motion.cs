using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body motion of a ranged Strike: its clip, when the shot or the weapon leaves the hand in it, and what flies to the target.
    // The release seconds are the ones the clips are authored with, in Tools/Blender/create_ranged_strikes.py.
    public sealed class RangedStrikeMotion
    {
        // The arrow leaves at full draw, where the clips end.
        private static readonly RangedStrikeMotion BowShot = new RangedStrikeMotion("Standing Draw Arrow", 1.03f, 1.03f, "Prone Draw Arrow", 1.03f, string.Empty, string.Empty,
            StrikeProjectile.Arrow, false);
        private static readonly RangedStrikeMotion CrossbowShot = new RangedStrikeMotion("Aimed Shot Two Handed", .66f, 1.55f, "Prone Aimed Shot Two Handed", .66f, "Reload Two Handed",
            "Prone Reload Two Handed", StrikeProjectile.Bolt, false);
        private static readonly RangedStrikeMotion HandCrossbowShot = new RangedStrikeMotion("Aimed Shot One Handed", .48f, 1.25f, "Prone Aimed Shot One Handed", .48f,
            "Reload One Handed", "Prone Reload One Handed", StrikeProjectile.Bolt, false);
        private static readonly RangedStrikeMotion LongGunShot = new RangedStrikeMotion("Aimed Shot Two Handed", .66f, 1.55f, "Prone Aimed Shot Two Handed", .66f, "Reload Long Gun",
            "Prone Reload Two Handed", StrikeProjectile.Bullet, false);
        private static readonly RangedStrikeMotion PistolShot = new RangedStrikeMotion("Aimed Shot One Handed", .48f, 1.25f, "Prone Aimed Shot One Handed", .48f, "Reload One Handed",
            "Prone Reload One Handed", StrikeProjectile.Bullet, false);
        private static readonly RangedStrikeMotion SlingShot = new RangedStrikeMotion("Sling Shot", 1.1f, 1.75f, "Prone Strike Unarmed", .36f, "Reload Sling", "Prone Reload One Handed",
            StrikeProjectile.Stone, false);
        private static readonly RangedStrikeMotion DartSlingShot = new RangedStrikeMotion("Sling Shot", 1.1f, 1.75f, "Prone Strike Unarmed", .36f, "Reload Sling", "Prone Reload One Handed",
            StrikeProjectile.SlingDart, false);
        private static readonly RangedStrikeMotion StaffSlingShot = new RangedStrikeMotion("Staff Sling Shot", .74f, 1.6f, "Prone Strike Two Handed", .42f, "Reload Staff Sling",
            "Prone Reload Two Handed", StrikeProjectile.Stone, false);
        // The launchers a body wears: two throw over the shoulder, and one from the forearm. Those on the back take minutes to load again.
        private static readonly RangedStrikeMotion BackLauncherShot = new RangedStrikeMotion("Back Launcher Shot", .62f, 1.4f, "Prone Strike Unarmed", .36f, string.Empty, string.Empty,
            StrikeProjectile.Rock, false);
        private static readonly RangedStrikeMotion BackBallistaShot = new RangedStrikeMotion("Back Launcher Shot", .62f, 1.4f, "Prone Strike Unarmed", .36f, string.Empty, string.Empty,
            StrikeProjectile.BallistaBolt, false);
        private static readonly RangedStrikeMotion ArmLauncherShot = new RangedStrikeMotion("Aimed Shot One Handed", .48f, 1.25f, "Prone Aimed Shot One Handed", .48f, "Reload One Handed",
            "Prone Reload One Handed", StrikeProjectile.IronWeight, false);
        // A bola is whirled as a sling, and the whole of it goes.
        private static readonly RangedStrikeMotion BolaThrow = new RangedStrikeMotion("Sling Shot", 1.1f, 1.75f, "Prone Strike Unarmed", .36f, string.Empty, string.Empty, null, true);
        // What a throw sends is the weapon thrown: StrikeProjectile.GetThrown.
        private static readonly RangedStrikeMotion WeaponThrow = new RangedStrikeMotion("Throw One Handed", .44f, 1.2f, "Prone Strike One Handed", .42f, string.Empty, string.Empty, null, true);
        private static readonly RangedStrikeMotion OpenHandThrow = new RangedStrikeMotion("Throw Unarmed", .44f, 1.2f, "Prone Strike Unarmed", .36f, string.Empty, string.Empty, null, true);
        // Nothing is seen to fly from these two: a blow that carries through the air, and a hand that sends an energy, as a spell does.
        private static readonly RangedStrikeMotion FarBlow = new RangedStrikeMotion("Unarmed Strike", .36f, 1f, "Prone Strike Unarmed", .36f, string.Empty, string.Empty, null, false);
        private static readonly RangedStrikeMotion EnergyThrow = new RangedStrikeMotion("Standing 1H Magic Attack 01", .88f, 1.8f, "Prone Cast Unarmed", .5f, string.Empty, string.Empty, null, false);
        // A Strike that no weapon file describes doesn't say its hands: one that is reloaded and shoots farther than this takes both.
        private const float ShortArmRangeFeet = 60f;

        public readonly string ClipName;
        public readonly float ReleaseSeconds;
        // When the body goes back to what it was doing.
        public readonly float EndSeconds;
        public readonly string ProneClipName;
        public readonly float ProneReleaseSeconds;
        // Empty for a Strike that needs no reload.
        public readonly string ReloadClipName;
        public readonly string ProneReloadClipName;
        private readonly StrikeProjectile Projectile;
        private readonly bool ThrowsWeapon;

        private RangedStrikeMotion(string ClipName, float ReleaseSeconds, float EndSeconds, string ProneClipName, float ProneReleaseSeconds, string ReloadClipName,
            string ProneReloadClipName, StrikeProjectile Projectile, bool ThrowsWeapon)
        {
            this.ClipName = ClipName;
            this.ReleaseSeconds = ReleaseSeconds;
            this.EndSeconds = EndSeconds;
            this.ProneClipName = ProneClipName;
            this.ProneReleaseSeconds = ProneReleaseSeconds;
            this.ReloadClipName = ReloadClipName;
            this.ProneReloadClipName = ProneReloadClipName;
            this.Projectile = Projectile;
            this.ThrowsWeapon = ThrowsWeapon;
        }

        // A weapon with a group is used the way its group is. The strikes of the bestiary have none: what they are made of, their reload and their range tell.
        public static RangedStrikeMotion GetMotion(Weapon RangedWeapon)
        {
            // The traits give the weapon its damage type and its thrown range.
            RangedWeapon.EnsureTraits();
            bool TwoHanded = RangedWeapon.HandType == Weapon.HandTypes.TwoHands || HasShoulderStock(RangedWeapon);
            switch (RangedWeapon.WeaponGroup)
            {
                case Weapon.WeaponGroups.Bow:
                    return BowShot;

                case Weapon.WeaponGroups.Crossbow:
                    if (TwoHanded)
                    {
                        WeaponVisual CrossbowVisual = RangedWeapon.GetShownVisual();
                        if (CrossbowVisual != null && CrossbowVisual.IsWorn())
                        {
                            return BackBallistaShot;
                        }
                        return CrossbowShot;
                    }
                    return HandCrossbowShot;

                case Weapon.WeaponGroups.Firearm:
                    if (TwoHanded)
                    {
                        return LongGunShot;
                    }
                    return PistolShot;

                case Weapon.WeaponGroups.Sling:
                    return GetSlingMotion(RangedWeapon);

                case Weapon.WeaponGroups.Bomb:
                case Weapon.WeaponGroups.Dart:
                    return GetThrow(RangedWeapon);

                case Weapon.WeaponGroups.Brawling:
                    return FarBlow;
            }

            if (RangedWeapon.GetShownVisual() != null && RangedWeapon.HasTraitNamed("Ranged Trip"))
            {
                return BolaThrow;
            }

            if (RangedWeapon.ThrownRangeFeet > 0f || RangedWeapon.HasTraitNamed("Splash"))
            {
                return GetThrow(RangedWeapon);
            }

            // A creature shoots the way of the weapon its Strike is named after.
            if (ShotWeaponCatalog.HasWeapon(RangedWeapon.Name))
            {
                return GetMotion(ShotWeaponCatalog.GetWeapon(RangedWeapon.Name));
            }

            // The rest is a weapon that no file describes. Only the firearms are concussive there.
            if (RangedWeapon.HasTraitNamed("Concussive"))
            {
                if (TwoHanded || RangedWeapon.HasTraitNamed("Kickback") || RangedWeapon.GetRangeIncrementFeet() > ShortArmRangeFeet)
                {
                    return LongGunShot;
                }
                return PistolShot;
            }

            if (RangedWeapon.Reload > 0)
            {
                if (TwoHanded || RangedWeapon.GetRangeIncrementFeet() > ShortArmRangeFeet)
                {
                    return CrossbowShot;
                }
                return HandCrossbowShot;
            }

            bool IsPhysical = RangedWeapon.DamageType == "Bludgeoning" || RangedWeapon.DamageType == "Piercing" || RangedWeapon.DamageType == "Slashing";
            if (!IsPhysical)
            {
                return EnergyThrow;
            }

            // A rock, an icicle, a harpoon.
            return GetThrow(RangedWeapon);
        }

        private static RangedStrikeMotion GetSlingMotion(Weapon SlingWeapon)
        {
            WeaponVisual Visual = SlingWeapon.GetShownVisual();
            if (SlingWeapon.HandType == Weapon.HandTypes.TwoHands)
            {
                if (Visual == null || !Visual.IsWorn())
                {
                    return StaffSlingShot;
                }

                if (Visual.BoneName.EndsWith("ForeArm", StringComparison.Ordinal))
                {
                    return ArmLauncherShot;
                }
                return BackLauncherShot;
            }

            if (SlingWeapon.HasTraitNamed("Thrown") && Visual != null)
            {
                return BolaThrow;
            }

            if (SlingWeapon.DamageType == "Piercing")
            {
                return DartSlingShot;
            }
            return SlingShot;
        }

        // A long gun or a crossbow that one hand can fire from under the arm is shot from the shoulder with both.
        private static bool HasShoulderStock(Weapon RangedWeapon)
        {
            return RangedWeapon.HasTraitNamed("Fatal Aim d10") || RangedWeapon.HasTraitNamed("Fatal Aim d12");
        }

        public static bool IsOnBack(Weapon ShownWeapon)
        {
            if (ShownWeapon.WeaponType != Weapon.WeaponTypes.Range)
            {
                return false;
            }

            RangedStrikeMotion Motion = GetMotion(ShownWeapon);
            return Motion == BackLauncherShot || Motion == BackBallistaShot;
        }

        public static bool IsBow(Weapon ShownWeapon)
        {
            return ShownWeapon.WeaponType == Weapon.WeaponTypes.Range && GetMotion(ShownWeapon) == BowShot;
        }

        // True for what is shot with both hands, even when nothing says that it takes more than one.
        public static bool TakesBothHands(Weapon ShownWeapon)
        {
            if (ShownWeapon.WeaponType != Weapon.WeaponTypes.Range)
            {
                return false;
            }

            RangedStrikeMotion Motion = GetMotion(ShownWeapon);
            return Motion == BowShot || Motion == CrossbowShot || Motion == LongGunShot || Motion == StaffSlingShot;
        }

        // True for a sling, a bola and a flail in the hand, which hang from it by their cords.
        public static bool IsHanging(Weapon ShownWeapon)
        {
            WeaponVisual Visual = ShownWeapon.GetShownVisual();
            if (Visual != null && Visual.HangsFromHand)
            {
                return true;
            }

            if (ShownWeapon.WeaponType != Weapon.WeaponTypes.Range || Visual == null || !Visual.IsInRightHand())
            {
                return false;
            }

            RangedStrikeMotion Motion = GetMotion(ShownWeapon);
            return Motion == SlingShot || Motion == DartSlingShot || Motion == BolaThrow;
        }

        // The hand closes on a weapon that has a model, and opens under the rest.
        public static RangedStrikeMotion GetThrow(Weapon ThrownWeapon)
        {
            if (ThrownWeapon.GetShownVisual() != null)
            {
                return WeaponThrow;
            }

            return OpenHandThrow;
        }

        // What flies from a Strike with this weapon, null for a Strike that sends nothing to be seen.
        public StrikeProjectile GetProjectile(Weapon RangedWeapon)
        {
            if (ThrowsWeapon)
            {
                return StrikeProjectile.GetThrown(RangedWeapon);
            }

            return Projectile;
        }
    }
}
