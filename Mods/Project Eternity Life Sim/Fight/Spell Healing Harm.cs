using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell's healing harms instead, such as an undead creature that takes vitality damage from a heal: those with one of the traits, or without
    // any of them when they are excluded. They take the amount rolled for the healing as damage of the type, with a basic save; the flat part of the healing
    // counts only when it says so, as the 8 more Hit Points a heal restores to a living creature at range.
    public sealed class SpellHealingHarm
    {
        public bool IsRequested;
        public string TraitPaths;
        public bool Excluded;
        public string DamageType;
        public string Save;
        public bool CountsFlatHealing;
        // What the creatures it harms take besides, on the same save.
        public readonly List<DamagePacket> ListAddedDamage;
        // It also harms the foes of its user that have one of these traits, with damage of a type of its own. Empty for none.
        private PlayerCharacter CastigatingCreature;
        private string FoeTraitPaths;
        private string FoeDamageType;

        public SpellHealingHarm()
        {
            ListAddedDamage = new List<DamagePacket>();
            Clear();
        }

        public void Clear()
        {
            IsRequested = false;
            TraitPaths = string.Empty;
            Excluded = false;
            DamageType = string.Empty;
            Save = string.Empty;
            CountsFlatHealing = false;
            ListAddedDamage.Clear();
            CastigatingCreature = null;
            FoeTraitPaths = string.Empty;
            FoeDamageType = string.Empty;
        }

        public void HarmFoes(PlayerCharacter SpellUser, string TraitPaths, string DamageType)
        {
            CastigatingCreature = SpellUser;
            FoeTraitPaths = TraitPaths;
            FoeDamageType = DamageType;
        }

        private bool HarmsAsFoe(PlayerCharacter Creature)
        {
            if (FoeTraitPaths.Length == 0 || CastigatingCreature.Combat.CombatEncounter == null || !CastigatingCreature.Combat.CombatEncounter.Fight.Relations.IsHostile(CastigatingCreature, Creature))
            {
                return false;
            }

            foreach (string TraitPath in FoeTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Creature.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // The type of the damage the creature takes instead of the healing.
        public string GetDamageType(PlayerCharacter Creature)
        {
            if (HarmsAsFoe(Creature))
            {
                return FoeDamageType;
            }

            return DamageType;
        }

        // HealingSpellPath: the path of the spell that heals, which can count the creature as undead (ActiveSpellAddedTrait).
        public bool Harms(PlayerCharacter Creature, string HealingSpellPath)
        {
            if (HarmsAsFoe(Creature))
            {
                return true;
            }

            if (!IsRequested)
            {
                return false;
            }

            bool HasListedTrait = false;
            foreach (string TraitPath in TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Creature.HasCreatureTrait(TraitPath) || Creature.ActiveSpells.CountsAsHavingTrait(TraitPath, HealingSpellPath))
                {
                    HasListedTrait = true;
                }
            }

            return HasListedTrait != Excluded;
        }
    }
}
