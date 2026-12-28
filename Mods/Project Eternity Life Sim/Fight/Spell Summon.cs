using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell summons, gathered from the effects of its Spell Cast moment: a bestiary creature with one of the traits, none of the excluded ones,
    // of the level or lower. The spell user chooses it among the spell's choices.
    public sealed class SpellSummon
    {
        public bool IsSummoning;
        // The user of the spell leaves a double of itself behind (SpellDecoy).
        public bool LeavesDecoy;
        // The Hit Points of the double of its target it makes. 0 for none.
        public int DuplicateHitPoints;
        public bool DuplicateDealsHalfDamage;
        // The double has the Hit Points of its target instead.
        public bool DuplicateKeepsHitPoints;
        public int MaxLevel;
        public readonly List<string> ListTraitPath;
        public readonly List<string> ListExcludedTraitPath;
        // It must also have one of these. Empty for no other trait.
        public readonly List<string> ListOtherTraitPath;

        public SpellSummon()
        {
            ListTraitPath = new List<string>();
            ListExcludedTraitPath = new List<string>();
            ListOtherTraitPath = new List<string>();
        }

        public bool IsRequested()
        {
            return IsSummoning;
        }

        // The creature has one of the traits, none of the excluded ones, and is not above the level.
        public bool CanSummon(BestiaryEntry Creature)
        {
            if (Creature.Level > MaxLevel)
            {
                return false;
            }

            foreach (string ExcludedTraitPath in ListExcludedTraitPath)
            {
                if (Creature.GetAbilityPaths().Contains(ExcludedTraitPath))
                {
                    return false;
                }
            }

            return HasOneOf(Creature, ListTraitPath) && (ListOtherTraitPath.Count == 0 || HasOneOf(Creature, ListOtherTraitPath));
        }

        private static bool HasOneOf(BestiaryEntry Creature, List<string> ListNeededTraitPath)
        {
            foreach (string TraitPath in ListNeededTraitPath)
            {
                if (Creature.GetAbilityPaths().Contains(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        public void Clear()
        {
            IsSummoning = false;
            LeavesDecoy = false;
            DuplicateHitPoints = 0;
            DuplicateDealsHalfDamage = false;
            DuplicateKeepsHitPoints = false;
            MaxLevel = 0;
            ListTraitPath.Clear();
            ListExcludedTraitPath.Clear();
            ListOtherTraitPath.Clear();
        }
    }
}
