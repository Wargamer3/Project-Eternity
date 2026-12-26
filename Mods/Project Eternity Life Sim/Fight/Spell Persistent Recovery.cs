using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The help a spell gives a creature against one persistent damage of some types, the worst it takes, on the degree of its result: the damage ends, or the creature
    // attempts a flat check against it at once. It can first deal its damage once more. Gathered from the effects of a moment of the spell.
    public sealed class SpellPersistentRecovery
    {
        public readonly string When;
        // The types of damage, separated by |.
        public readonly string DamageTypes;
        // 0 when the damage ends without a flat check.
        public readonly int DifficultyClass;
        public readonly bool DealsDamage;

        public SpellPersistentRecovery(string When, string DamageTypes, int DifficultyClass, bool DealsDamage)
        {
            this.When = When;
            this.DamageTypes = DamageTypes;
            this.DifficultyClass = DifficultyClass;
            this.DealsDamage = DealsDamage;
        }

        public void ApplyTo(PlayerCharacter Creature, Skirmish Fight)
        {
            DamagePacket HelpedDamage = FightRoll.GetWorstPersistentDamage(Creature, DamageTypes);
            if (HelpedDamage == null)
            {
                return;
            }

            string DamageName = "persistent " + HelpedDamage.Type.ToLowerInvariant() + " damage";
            if (DealsDamage)
            {
                int DamageTaken = FightRoll.ApplyPersistentDamage(Creature, HelpedDamage, FightRoll.RollPersistentDamage(HelpedDamage, 0), new DamageReactions(), Fight);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" takes ").AddNumber(DamageTaken).AddText(" " + DamageName + "."));
            }

            CombatLogLine RecoveryLine = new CombatLogLine().AddCombatant(Creature);
            int FlatCheck = RandomHelper.Next(20) + 1;
            int HelpedDifficulty = Creature.ActiveSpells.GetHelpedPersistentDifficulty(HelpedDamage.Type, DifficultyClass);
            if (DifficultyClass > 0)
            {
                RecoveryLine.AddText(" rolled ").AddNumber(FlatCheck).AddText(" against DC ").AddNumber(HelpedDifficulty).AddText(":");
            }

            if (DifficultyClass <= 0 || FlatCheck >= HelpedDifficulty)
            {
                FightRoll.EndPersistentDamage(Creature, HelpedDamage);
                Fight.ReportOutcome(RecoveryLine.AddText(" the " + DamageName + " ends."));
            }
            else
            {
                Fight.ReportOutcome(RecoveryLine.AddText(" the " + DamageName + " goes on."));
            }
        }
    }
}
