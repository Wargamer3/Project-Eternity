using System;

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

        public SpellHealingHarm()
        {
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
        }

        // HealingSpellPath: the path of the spell that heals, which can count the creature as undead (ActiveSpellAddedTrait).
        public bool Harms(PlayerCharacter Creature, string HealingSpellPath)
        {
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
