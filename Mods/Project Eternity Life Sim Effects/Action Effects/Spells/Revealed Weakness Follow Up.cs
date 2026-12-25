using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Tells the spell user the highest weakness of each creature its check succeeded against, or everything about its defenses on a critical success.
    public sealed class RevealedWeaknessFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (LastingSpell.HasSaveResult(ReachedCreature, "Critical") && DefenseFact.HasAnswer(ReachedCreature))
                {
                    string Answer = DefenseFact.GetAnswer(ReachedCreature);
                    Fight.Knowledge.GetAttempts(SpellUser, ReachedCreature).NoteAnswer(EncounterKnowledge.Questions.Defenses);
                    Fight.Knowledge.NoteFact(SpellUser.Combat.Side, ReachedCreature, EncounterKnowledge.Questions.Defenses, Answer);
                    Fight.ReportLearned(SpellUser, new CombatLogLine().AddCombatant(SpellUser).AddText(" recalls about ").AddCombatant(ReachedCreature).AddText(": " + Answer));
                }
                else if (LastingSpell.HasSaveResult(ReachedCreature, "Success|Critical"))
                {
                    ReportHighestWeakness(Fight, SpellUser, ReachedCreature);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        private static void ReportHighestWeakness(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Creature)
        {
            string WeaknessName = Creature.Combat.GetHighestWeaknessName();
            string Fact = " has no weakness.";
            if (WeaknessName.Length > 0)
            {
                Fact = " is weak to " + DamageTypeGroups.GetShownName(WeaknessName) + ".";
            }

            Fight.ReportLearned(SpellUser, new CombatLogLine().AddCombatant(SpellUser).AddText(" recalls that ").AddCombatant(Creature).AddText(Fact));
        }
    }
}
