using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the user of the spell named have a condition that ends with the spell.
    public sealed class SpellNamedConditionFollowUp : SpellFollowUp
    {
        private readonly string ConditionName;
        private readonly int Value;

        public SpellNamedConditionFollowUp(string ConditionName, int Value)
        {
            this.ConditionName = ConditionName;
            this.Value = Value;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            foreach (PlayerCharacter NamedCreature in LastingSpell.Naming.ListCreature)
            {
                if (!LastingSpell.ListAffected.Contains(NamedCreature))
                {
                    LastingSpell.SpellUser.ActiveSpells.AddAffectedCreature(LastingSpell, NamedCreature);
                }

                RollCondition GivenCondition = new RollCondition();
                GivenCondition.Name = ConditionName;
                GivenCondition.Value = Value;
                GivenCondition.Clock = "Spell";
                GivenCondition.SourceSpell = LastingSpell;
                GivenCondition.OriginSpell = LastingSpell;
                BattleCondition.Ensure(GivenCondition);
                NamedCreature.Combat.TakeCondition(GivenCondition, LastingSpell.SpellUser);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(NamedCreature).AddText(" is ").AddCondition(ConditionName.ToLowerInvariant()).AddText("."));
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
