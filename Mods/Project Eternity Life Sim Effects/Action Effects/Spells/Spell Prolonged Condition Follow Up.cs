using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The worst timed condition of each creature the spell reached lasts one more round, once for each condition.
    public sealed class SpellProlongedConditionFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                ActiveCondition WorstCondition = GetWorstCondition(ReachedCreature);
                if (WorstCondition != null)
                {
                    WorstCondition.Rounds++;
                    WorstCondition.IsProlonged = true;
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(ReachedCreature).AddText(" stays ").AddAction(WorstCondition.Name).AddText(" for one more round."));
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        // The harmful condition with a time limit in rounds that weighs the most and wasn't prolonged yet. Null for a creature without any.
        public static ActiveCondition GetWorstCondition(PlayerCharacter Creature)
        {
            ActiveCondition WorstCondition = null;
            foreach (ActiveCondition HeldCondition in Creature.Combat.Conditions)
            {
                bool IsTimed = HeldCondition.Rounds > 0 && !HeldCondition.Help && !HeldCondition.IsProlonged && HeldCondition.Clock != "Persistent";
                if (IsTimed && (WorstCondition == null || HeldCondition.Weight > WorstCondition.Weight))
                {
                    WorstCondition = HeldCondition;
                }
            }

            return WorstCondition;
        }
    }
}
