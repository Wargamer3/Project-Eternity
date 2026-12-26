using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a kind of magic is seen: its effects in Content/Animations/Life Sim/Spells, named after it, and how it gets to its target.
    public sealed class SpellLook
    {
        public enum Moments { Gather, Cast, Flight, Beam, Impact, Cone, Line, Burst, Aura, Wave, Body, Ward, Mark, Zone }

        public enum Paths { Flight, Beam, Nothing }

        private const string Folder = "Spells/";

        private static readonly SpellLook Fire = new SpellLook("Fire", Paths.Flight, 14f, .03f, new Vector3(1f, .52f, .18f), 1.25f);
        private static readonly SpellLook Lightning = new SpellLook("Lightning", Paths.Beam, 0f, 0f, new Vector3(.55f, .78f, 1f), 1.5f);
        private static readonly SpellLook Cold = new SpellLook("Cold", Paths.Flight, 17f, .02f, new Vector3(.5f, .82f, 1f), .8f);
        private static readonly SpellLook Acid = new SpellLook("Acid", Paths.Flight, 12f, .12f, new Vector3(.5f, 1f, .2f), .6f);
        private static readonly SpellLook Force = new SpellLook("Force", Paths.Flight, 19f, .06f, new Vector3(.68f, .48f, 1f), 1f);
        private static readonly SpellLook Sound = new SpellLook("Sound", Paths.Flight, 22f, 0f, new Vector3(.75f, .92f, 1f), .35f);
        private static readonly SpellLook Healing = new SpellLook("Healing", Paths.Nothing, 0f, 0f, new Vector3(1f, .84f, .45f), 1f);
        private static readonly SpellLook Void = new SpellLook("Void", Paths.Flight, 11f, .02f, new Vector3(.6f, .22f, 1f), .6f);
        private static readonly SpellLook Mind = new SpellLook("Mind", Paths.Nothing, 0f, 0f, new Vector3(1f, .5f, .85f), .7f);
        private static readonly SpellLook Stone = new SpellLook("Stone", Paths.Flight, 13f, .08f, new Vector3(1f, .78f, .5f), .2f);
        private static readonly SpellLook Plant = new SpellLook("Plant", Paths.Nothing, 0f, 0f, new Vector3(.55f, 1f, .4f), .45f);
        private static readonly SpellLook Blade = new SpellLook("Blade", Paths.Flight, 18f, .02f, new Vector3(.8f, .88f, 1f), .45f);
        private static readonly SpellLook Water = new SpellLook("Water", Paths.Flight, 13f, .08f, new Vector3(.4f, .75f, 1f), .35f);
        // What a wound that bleeds shows. No spell looks like it.
        private static readonly SpellLook Blood = new SpellLook("Blood", Paths.Nothing, 0f, 0f, new Vector3(.8f, .1f, .08f), 0f);
        // Magic without an element of its own.
        private static readonly SpellLook Arcane = new SpellLook("Arcane", Paths.Nothing, 0f, 0f, new Vector3(.42f, .78f, 1f), .9f);

        public readonly string Name;
        public readonly Paths Path;
        public readonly float SpeedMeters;
        // How high its way rises over a straight line, for each metre of it.
        public readonly float ArcRise;
        // The color it shows as on the ground and lights with, and how much light it gives, 1 for a bright one.
        public readonly Vector3 LightColor;
        private readonly float LightShare;

        private SpellLook(string Name, Paths Path, float SpeedMeters, float ArcRise, Vector3 LightColor, float LightShare)
        {
            this.LightColor = LightColor;
            this.LightShare = LightShare;
            this.Name = Name;
            this.Path = Path;
            this.SpeedMeters = SpeedMeters;
            this.ArcRise = ArcRise;
        }

        // Null for an action that has nothing magical to show.
        public static SpellLook GetLook(LifeSimSpellCastContext SpellCastContext)
        {
            foreach (DamagePacket SpellDamage in SpellCastContext.ListDamage)
            {
                SpellLook EnergyLook = GetEnergyLook(SpellDamage.Type);
                if (EnergyLook != null)
                {
                    return EnergyLook;
                }
            }

            Spell CastSpell = SpellCastContext.CastSpell;
            SpellLook ElementLook = GetElementLook(SpellCastContext.ListEffectTraitPath);
            if (ElementLook == null)
            {
                ElementLook = GetElementLook(CastSpell.ListTraitsRelativePath);
            }

            if (ElementLook != null)
            {
                return ElementLook;
            }

            if (CastSpell.IsAction() && !IsMagical(CastSpell.ListTraitsRelativePath))
            {
                return null;
            }

            if (SpellCastContext.ListHealing.Count > 0)
            {
                return Healing;
            }

            foreach (DamagePacket SpellDamage in SpellCastContext.ListDamage)
            {
                SpellLook PhysicalLook = GetPhysicalLook(SpellDamage.Type);
                if (PhysicalLook != null)
                {
                    return PhysicalLook;
                }
            }

            return GetSpiritLook(CastSpell.ListTraitsRelativePath);
        }

        // How a damage that goes on turn after turn looks on the body that takes it. Null for one that doesn't show.
        public static SpellLook GetPersistentLook(string DamageType)
        {
            if (DamageType == "Bleed")
            {
                return Blood;
            }

            return GetEnergyLook(DamageType);
        }

        private static SpellLook GetEnergyLook(string DamageType)
        {
            switch (DamageType)
            {
                case "Fire":
                    return Fire;

                case "Electricity":
                    return Lightning;

                case "Cold":
                    return Cold;

                case "Acid":
                case "Poison":
                    return Acid;

                case "Force":
                case "Spirit":
                    return Force;

                case "Sonic":
                    return Sound;

                case "Vitality":
                    return Healing;

                case "Void":
                    return Void;

                case "Mental":
                    return Mind;

                default:
                    return null;
            }
        }

        private static SpellLook GetPhysicalLook(string DamageType)
        {
            switch (DamageType)
            {
                case "Bludgeoning":
                    return Stone;

                case "Piercing":
                case "Slashing":
                    return Blade;

                default:
                    return null;
            }
        }

        private static SpellLook GetElementLook(List<string> ListTraitPath)
        {
            if (SaveEffect.HasTraitName(ListTraitPath, "Fire"))
            {
                return Fire;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Electricity"))
            {
                return Lightning;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Cold"))
            {
                return Cold;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Acid") || SaveEffect.HasTraitName(ListTraitPath, "Poison"))
            {
                return Acid;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Sonic") || SaveEffect.HasTraitName(ListTraitPath, "Air"))
            {
                return Sound;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Water"))
            {
                return Water;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Plant") || SaveEffect.HasTraitName(ListTraitPath, "Wood"))
            {
                return Plant;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Earth"))
            {
                return Stone;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Metal"))
            {
                return Blade;
            }

            return null;
        }

        private static SpellLook GetSpiritLook(List<string> ListTraitPath)
        {
            if (SaveEffect.HasTraitName(ListTraitPath, "Healing") || SaveEffect.HasTraitName(ListTraitPath, "Vitality") || SaveEffect.HasTraitName(ListTraitPath, "Holy"))
            {
                return Healing;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Void") || SaveEffect.HasTraitName(ListTraitPath, "Unholy") || SaveEffect.HasTraitName(ListTraitPath, "Shadow")
                || SaveEffect.HasTraitName(ListTraitPath, "Darkness") || SaveEffect.HasTraitName(ListTraitPath, "Curse"))
            {
                return Void;
            }

            if (SaveEffect.HasTraitName(ListTraitPath, "Mental") || SaveEffect.HasTraitName(ListTraitPath, "Emotion") || SaveEffect.HasTraitName(ListTraitPath, "Illusion"))
            {
                return Mind;
            }

            return Arcane;
        }

        private static bool IsMagical(List<string> ListTraitPath)
        {
            return SaveEffect.HasTraitName(ListTraitPath, "Magical") || SaveEffect.HasTraitName(ListTraitPath, "Arcane") || SaveEffect.HasTraitName(ListTraitPath, "Divine")
                || SaveEffect.HasTraitName(ListTraitPath, "Occult") || SaveEffect.HasTraitName(ListTraitPath, "Primal");
        }

        // An effect made for the spell itself, as Fireball Impact, comes before that of its kind.
        public string GetAnimationName(Spell CastSpell, Moments Moment)
        {
            string OwnAnimationName = Folder + CastSpell.Name + " " + Moment;
            if (WorldBursts.HasAnimation(OwnAnimationName))
            {
                return OwnAnimationName;
            }

            return GetAnimationName(Moment);
        }

        public string GetAnimationName(Moments Moment)
        {
            return Folder + Name + " " + Moment;
        }

        // Radius: how far the light reaches. Offset: from the place of the effect to the light. FadeSeconds: how long a flash takes to fade, 0 for a light that stays.
        // Null for a look that gives no light.
        public BurstLight CreateLight(float Radius, float Strength, Vector3 Offset, float FadeSeconds)
        {
            if (LightShare <= 0f)
            {
                return null;
            }

            return new BurstLight(LightColor * (LightShare * Strength), Radius, Offset, FadeSeconds);
        }

        // It comes at its target, which can jump out of its way.
        public bool CanBeDodged()
        {
            return Path != Paths.Nothing;
        }
    }
}
