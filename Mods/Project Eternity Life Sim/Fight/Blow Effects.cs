using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a blow does around it: its swing in the air, what it strikes with, and what the body it strikes is made of. Each is an effect of Content/Animations/Life Sim/Blows, whose animation
    // holds its sound and may show something too. An effect with several files, as "Fist Swing 2", takes one of them each time.
    public static class BlowEffects
    {
        // What a body is made of, for the one who strikes it.
        public enum Bodies { Flesh, Metal, Bone, Stone, Wood, Slime, Spirit }

        public const string Folder = "Blows/";
        private const string PiercingDamage = "Piercing";
        private const string SlashingDamage = "Slashing";
        // The swing is heard this long before it lands.
        private const float SwingLeadSeconds = .17f;
        // From where the body gives way to where it lies on the ground.
        private const float FallSeconds = .55f;

        // ContactSeconds: how long from now the blow lands, or the shot leaves the weapon.
        public static void ShowSwing(PlayerCharacter Attacker, Weapon Attack, float ContactSeconds)
        {
            float DelaySeconds = ContactSeconds;
            if (Attack.WeaponType != Weapon.WeaponTypes.Range)
            {
                DelaySeconds = Math.Max(0f, ContactSeconds - SwingLeadSeconds);
            }

            Add(GetSwingName(Attack), Attacker, DelaySeconds);
        }

        // The blow went through the defenses of its target.
        public static void ShowHit(StrikeContext Context)
        {
            Add(GetHitName(Context.Attack), Context.Target, 0f);
            Add("Struck " + GetBody(Context.Target), Context.Target, 0f);
            if (Context.Degree == StrikeDegree.CriticalSuccess)
            {
                Add("Critical Hit", Context.Target, 0f);
            }
        }

        // The armor stops the blow.
        public static void ShowGlance(PlayerCharacter Target)
        {
            Add("Glance", Target, 0f);
        }

        // IsTurnedAside: a guard raised at the right time, which takes nothing.
        public static void ShowGuard(PlayerCharacter Defender, bool IsTurnedAside)
        {
            if (IsTurnedAside)
            {
                Add("Parry", Defender, 0f);
            }
            else if (Defender.Combat.HasShield)
            {
                Add("Shield Block", Defender, 0f);
            }
            else
            {
                Add("Weapon Block", Defender, 0f);
            }
        }

        public static void ShowDodge(PlayerCharacter Dodger)
        {
            Add("Dodge", Dodger, 0f);
        }

        public static void ShowFall(PlayerCharacter FallenCreature)
        {
            Add("Fall", FallenCreature, FallSeconds);
        }

        public static string GetSwingName(Weapon Attack)
        {
            switch (Attack.WeaponGroup)
            {
                case Weapon.WeaponGroups.Firearm:
                    return "Gun Shot";

                case Weapon.WeaponGroups.Bow:
                    return "Bow Shot";

                case Weapon.WeaponGroups.Crossbow:
                    return "Crossbow Shot";

                case Weapon.WeaponGroups.Brawling:
                case Weapon.WeaponGroups.Shield:
                    return GetNaturalSwingName(Attack);

                case Weapon.WeaponGroups.Knife:
                case Weapon.WeaponGroups.Dart:
                case Weapon.WeaponGroups.Sling:
                    return "Light Swing";

                case Weapon.WeaponGroups.Spear:
                    return "Thrust";

                case Weapon.WeaponGroups.Sword:
                    return "Blade Swing";

                default:
                    return "Heavy Swing";
            }
        }

        // Jaws snap and claws cut the air as a light blade.
        private static string GetNaturalSwingName(Weapon Attack)
        {
            if (Attack.DamageType == PiercingDamage)
            {
                return "Bite";
            }

            if (Attack.DamageType == SlashingDamage)
            {
                return "Light Swing";
            }

            return "Fist Swing";
        }

        public static string GetHitName(Weapon Attack)
        {
            switch (Attack.DamageType)
            {
                case PiercingDamage:
                    return "Pierce Hit";

                case SlashingDamage:
                    return "Slash Hit";

                default:
                    return "Blunt Hit";
            }
        }

        public static Bodies GetBody(PlayerCharacter Target)
        {
            List<string> ListTraitName = new List<string>();
            foreach (Trait CreatureTrait in Target.Combat.ListCombatTrait)
            {
                ListTraitName.Add(SaveEffect.GetTraitName(CreatureTrait.AssetPath));
            }

            if (ListTraitName.Contains("Incorporeal"))
            {
                return Bodies.Spirit;
            }

            if (ListTraitName.Contains("Ooze"))
            {
                return Bodies.Slime;
            }

            if (ListTraitName.Contains("Skeleton"))
            {
                return Bodies.Bone;
            }

            if (ListTraitName.Contains("Plant") || ListTraitName.Contains("Wood"))
            {
                return Bodies.Wood;
            }

            if (ListTraitName.Contains("Metal") || IsArmoredInMetal(Target))
            {
                return Bodies.Metal;
            }

            if (ListTraitName.Contains("Construct") || ListTraitName.Contains("Earth"))
            {
                return Bodies.Stone;
            }

            return Bodies.Flesh;
        }

        private static bool IsArmoredInMetal(PlayerCharacter Target)
        {
            Armor WornArmor = Target.Combat.WornArmor;
            return WornArmor != null && (WornArmor.Group == "Plate" || WornArmor.Group == "Chain" || WornArmor.Group == "Composite");
        }

        // A large creature is heard lower.
        public static float GetPitch(PlayerCharacter Creature)
        {
            switch (Creature.CreatureSize.GetSize())
            {
                case CharacterAncestry.CharacterSizes.Tiny:
                    return 1.35f;

                case CharacterAncestry.CharacterSizes.Small:
                    return 1.15f;

                case CharacterAncestry.CharacterSizes.Medium:
                    return 1f;

                case CharacterAncestry.CharacterSizes.Large:
                    return .82f;

                case CharacterAncestry.CharacterSizes.Huge:
                    return .68f;

                default:
                    return .56f;
            }
        }

        private static void Add(string EffectName, PlayerCharacter Creature, float DelaySeconds)
        {
            if (Creature.SharedMapContex == null || Creature.SharedMapContex.CurrentMapInfo == null)
            {
                return;
            }

            WorldBurst NewBurst = new WorldBurst(WorldBursts.GetVariantName(Folder + EffectName), Creature.Animation.GetAbsoluteBonePosition(BodyBurst.ChestBoneName), Matrix.Identity);
            NewBurst.Pitch = GetPitch(Creature);
            WorldBursts.Add(NewBurst, DelaySeconds);
        }
    }
}
