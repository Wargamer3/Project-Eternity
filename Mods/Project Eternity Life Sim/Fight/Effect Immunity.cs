using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The immunities of a creature against more than damage: a condition, or a whole effect for one of its traits, as fear.
    public static class EffectImmunity
    {
        public const string HealingTraitName = "Healing";

        // The name of the trait the creature ignores the effect for. Empty for none. ListDamage is the damage the effect deals. A trait that is also a type of damage,
        // as fire, only has the creature ignore an effect without another damage that can hurt it, and immunity to healing doesn't stop what a healing effect harms.
        public static string GetIgnoredTraitName(PlayerCharacter Creature, IReadOnlyList<string> ListEffectTrait, List<DamagePacket> ListDamage)
        {
            foreach (string TraitPath in ListEffectTrait)
            {
                string TraitName = SaveEffect.GetTraitName(TraitPath);
                if (Creature.Combat.IsImmune(TraitName) && !HasPartLeft(Creature, TraitName, ListDamage))
                {
                    return TraitName;
                }
            }

            return string.Empty;
        }

        private static bool HasPartLeft(PlayerCharacter Creature, string IgnoredTraitName, List<DamagePacket> ListDamage)
        {
            bool IsHealing = IgnoredTraitName == HealingTraitName;
            if (!IsHealing && !DamageTypeGroups.IsDamageType(IgnoredTraitName))
            {
                return false;
            }

            foreach (DamagePacket EffectDamage in ListDamage)
            {
                if (!Creature.Combat.IsImmune(EffectDamage.Type))
                {
                    return true;
                }
            }

            return false;
        }

        public static void ReportIgnoredEffect(Skirmish Fight, PlayerCharacter Creature, string IgnoredTraitName)
        {
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" is immune to " + IgnoredTraitName.ToLowerInvariant() + " effects."));
        }

        // Tells the fight of the creature, when it is in one, about a condition or a persistent damage it is immune to.
        public static void ReportImmunity(PlayerCharacter Creature, string ImmunityName)
        {
            OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" is immune to ").AddCondition(ImmunityName.ToLowerInvariant()).AddText("."));
            }
        }
    }
}
