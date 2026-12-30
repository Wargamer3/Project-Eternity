using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a weapon without a model of its own looks like: a common weapon of its group, with the place where the hand closes on it.
    public static class WeaponGroupLook
    {
        // This many units of a body make a metre, and the models of the weapons are in metres.
        private const float BodyUnitsPerMeter = 20.88f;
        // A bow or a throwing weapon that reaches farther than these is a long one or a javelin.
        private const float ShortbowRangeFeet = 60f;
        private const float DartRangeFeet = 20f;

        private static readonly WeaponVisual Axe = CreateHeldLook("Battle Axe.glb", .8f, .05f);
        private static readonly WeaponVisual Club = CreateHeldLook("Mace.glb", 1.3f, 0f);
        private static readonly WeaponVisual Crossbow = CreateHeldLook("Crossbow.glb", 1f, 0f);
        private static readonly WeaponVisual Dart = CreateHeldLook("Leaf Spear.glb", .22f, .05f);
        private static readonly WeaponVisual Flail = CreateHeldLook("Flail.glb", 1f, 0f);
        private static readonly WeaponVisual GreatAxe = CreateHeldLook("Battle Axe.glb", 1.3f, .25f);
        private static readonly WeaponVisual GreatClub = CreateHeldLook("Mace.glb", 2.2f, .2f);
        private static readonly WeaponVisual GreatFlail = CreateHeldLook("War Flail.glb", 1f, 0f);
        private static readonly WeaponVisual GreatHammer = CreateHeldLook("War Hammer.glb", 1.6f, .25f);
        private static readonly WeaponVisual GreatPick = CreateHeldLook("Greatpick.glb", 1f, 0f);
        private static readonly WeaponVisual GreatSword = CreateHeldLook("Longsword.glb", 1.2f, .05f);
        private static readonly WeaponVisual Hammer = CreateHeldLook("War Hammer.glb", .9f, .05f);
        private static readonly WeaponVisual HandCrossbow = CreateHeldLook("Hand Crossbow.glb", 1f, 0f);
        private static readonly WeaponVisual Knife = CreateHeldLook("Baselard.glb", .75f, 0f);
        private static readonly WeaponVisual Knuckles = CreateHeldLook("Black Powder Knuckle Dusters.glb", 1f, 0f);
        private static readonly WeaponVisual LongGun = CreateHeldLook("Flintlock Musket.glb", 1f, 0f);
        private static readonly WeaponVisual LongSpear = CreateHeldLook("Boar Spear.glb", 1f, -.75f);
        private static readonly WeaponVisual Pick = CreateHeldLook("Pick.glb", 1f, 0f);
        private static readonly WeaponVisual Pistol = CreateHeldLook("Flintlock Pistol.glb", 1f, 0f);
        private static readonly WeaponVisual Sling = CreateHeldLook("Sling.glb", 1f, 0f);
        private static readonly WeaponVisual Spear = CreateHeldLook("Leaf Spear.glb", .7f, .25f);
        private static readonly WeaponVisual Sword = CreateHeldLook("Arming Sword.glb", 1f, 0f);
        private static readonly WeaponVisual Bomb = CreateBombLook();
        private static readonly WeaponVisual Longbow = CreateBowLook(.76f);
        private static readonly WeaponVisual Shield = CreateShieldLook();
        private static readonly WeaponVisual Shortbow = CreateBowLook(.505f);

        private static readonly Dictionary<string, WeaponVisual> DicVisualByWeaponName = new Dictionary<string, WeaponVisual>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, WeaponVisual> DicVisualByWeaponPath = new Dictionary<string, WeaponVisual>(StringComparer.OrdinalIgnoreCase);

        // Null for an attack of the body, for ammunition and for what is worn on the hand. A weapon made without a file does not say its group.
        public static WeaponVisual CreateVisual(Weapon ShownWeapon)
        {
            bool IsHeld = ShownWeapon.WeaponCategory != Weapon.WeaponCategories.Unarmed && ShownWeapon.WeaponCategory != Weapon.WeaponCategories.Ammunition;
            if (ShownWeapon.RelativePath.Length == 0 || !IsHeld)
            {
                return null;
            }

            // The traits tell how it is held and how far it is thrown.
            ShownWeapon.EnsureTraits();
            if (ShownWeapon.IsWornOnHand)
            {
                return null;
            }

            WeaponVisual BaseVisual = GetBaseVisual(ShownWeapon);
            if (BaseVisual != null)
            {
                return BaseVisual.Copy();
            }

            return GetGroupVisual(ShownWeapon).Copy();
        }

        // A magic weapon looks like the ordinary one it is made from. Null for a weapon that isn't made from another.
        private static WeaponVisual GetBaseVisual(Weapon ShownWeapon)
        {
            if (ShownWeapon.BaseWeaponPath.Length == 0)
            {
                return null;
            }

            WeaponVisual BaseVisual;
            if (!DicVisualByWeaponPath.TryGetValue(ShownWeapon.BaseWeaponPath, out BaseVisual))
            {
                BaseVisual = new Weapon(ShownWeapon.BaseWeaponPath, null).GetShownVisual();
                DicVisualByWeaponPath.Add(ShownWeapon.BaseWeaponPath, BaseVisual);
            }

            return BaseVisual;
        }

        // The look of the weapon file of this name, as a creature holds the weapon that its strike is named after. Null when there is none.
        public static WeaponVisual CreateNamedVisual(string WeaponName)
        {
            WeaponVisual NamedVisual;
            if (!DicVisualByWeaponName.TryGetValue(WeaponName, out NamedVisual))
            {
                string WeaponPath = GearCatalog.FindPath(GearCatalog.GearKinds.Weapon, WeaponName);
                if (WeaponPath.Length > 0)
                {
                    Weapon NamedWeapon = new Weapon(WeaponPath, null);
                    NamedVisual = NamedWeapon.GetShownVisual();
                    if (NamedVisual != null)
                    {
                        NamedWeapon.EnsureTraits();
                        NamedVisual.TakesBothHands = NamedWeapon.HandType == Weapon.HandTypes.TwoHands && !NamedWeapon.HasGripChoice;
                    }
                }

                DicVisualByWeaponName.Add(WeaponName, NamedVisual);
            }

            if (NamedVisual == null)
            {
                return null;
            }

            return NamedVisual.Copy();
        }

        private static WeaponVisual GetGroupVisual(Weapon ShownWeapon)
        {
            // One made for either grip keeps the same look in both.
            bool TakesTwoHands = ShownWeapon.HandType == Weapon.HandTypes.TwoHands && !ShownWeapon.HasGripChoice;
            switch (ShownWeapon.WeaponGroup)
            {
                case Weapon.WeaponGroups.Axe:
                    if (TakesTwoHands)
                    {
                        return GreatAxe;
                    }

                    return Axe;

                case Weapon.WeaponGroups.Bomb:
                    return Bomb;

                case Weapon.WeaponGroups.Bow:
                    if (ShownWeapon.Reload > 0)
                    {
                        return GetCrossbowLook(TakesTwoHands);
                    }

                    if (ShownWeapon.GetRangeIncrementFeet() > ShortbowRangeFeet)
                    {
                        return Longbow;
                    }

                    return Shortbow;

                case Weapon.WeaponGroups.Brawling:
                    return Knuckles;

                case Weapon.WeaponGroups.Club:
                    if (TakesTwoHands)
                    {
                        return GreatClub;
                    }

                    return Club;

                case Weapon.WeaponGroups.Crossbow:
                    return GetCrossbowLook(TakesTwoHands);

                case Weapon.WeaponGroups.Dart:
                    if (ShownWeapon.GetRangeIncrementFeet() > DartRangeFeet)
                    {
                        return Spear;
                    }

                    return Dart;

                case Weapon.WeaponGroups.Firearm:
                    if (TakesTwoHands)
                    {
                        return LongGun;
                    }

                    return Pistol;

                case Weapon.WeaponGroups.Flail:
                    if (TakesTwoHands)
                    {
                        return GreatFlail;
                    }

                    return Flail;

                case Weapon.WeaponGroups.Pick:
                    if (TakesTwoHands)
                    {
                        return GreatPick;
                    }

                    return Pick;

                case Weapon.WeaponGroups.Hammer:
                    if (TakesTwoHands)
                    {
                        return GreatHammer;
                    }

                    return Hammer;

                case Weapon.WeaponGroups.Polearm:
                    return LongSpear;

                case Weapon.WeaponGroups.Shield:
                    return Shield;

                case Weapon.WeaponGroups.Sling:
                    return Sling;

                case Weapon.WeaponGroups.Spear:
                    if (TakesTwoHands)
                    {
                        return LongSpear;
                    }

                    return Spear;

                case Weapon.WeaponGroups.Sword:
                    if (TakesTwoHands)
                    {
                        return GreatSword;
                    }

                    return Sword;

                default:
                    return Knife;
            }
        }

        private static WeaponVisual GetCrossbowLook(bool TakesTwoHands)
        {
            if (TakesTwoHands)
            {
                return Crossbow;
            }

            return HandCrossbow;
        }

        // The haft goes along the thumb of the right hand. HandMeters: where the hand closes on it, from the origin of the model toward its head.
        private static WeaponVisual CreateHeldLook(string ModelPath, float Size, float HandMeters)
        {
            Vector3 Haft = new Vector3(.996f, -.091f, -.014f);
            Vector3 Offset = new Vector3(.237f, 2.493f, .548f) - Haft * (HandMeters * BodyUnitsPerMeter);
            return CreateLook(ModelPath, "RightHand", Size, new Vector3(.201f, .793f, -95.249f), Offset);
        }

        // The neck of the flask points up from the fist.
        private static WeaponVisual CreateBombLook()
        {
            return CreateLook("Bomb Flask.glb", "RightHand", .2f, new Vector3(-5.2f, -89.2f, 0f), new Vector3(.237f, 2.493f, .548f));
        }

        // The string is toward the body, whose right hand draws it.
        private static WeaponVisual CreateBowLook(float Size)
        {
            return CreateLook("Shortbow.glb", "LeftHand", Size, new Vector3(16.083f, -174.85f, -73.264f), new Vector3(-.237f, 2.493f, .548f));
        }

        private static WeaponVisual CreateShieldLook()
        {
            WeaponVisual ShieldLook = CreateLook("Heater Shield.glb", "LeftHand", 1f, new Vector3(.074f, 179.125f, -95.777f), new Vector3(.663f, 1.626f, 2.165f));
            ShieldLook.IsStrapped = true;
            return ShieldLook;
        }

        // Turn: the pitch, the yaw and the roll, in degrees.
        private static WeaponVisual CreateLook(string ModelPath, string BoneName, float Size, Vector3 Turn, Vector3 Offset)
        {
            return new WeaponVisual
            {
                ModelPath = ModelPath,
                BoneName = BoneName,
                Scale = BodyUnitsPerMeter * Size,
                Pitch = Turn.X,
                Yaw = Turn.Y,
                Roll = Turn.Z,
                OffsetX = Offset.X,
                OffsetY = Offset.Y,
                OffsetZ = Offset.Z,
            };
        }
    }
}
