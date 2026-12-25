using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the spell user, and the allies near it when they share it, a bonus for the first of the rolls that comes with each creature whose result matches.
    public sealed class NextRollModifierFollowUp : SpellFollowUp
    {
        private readonly ActiveSpellModifier Modifier;
        private readonly string When;
        // How near the spell user its allies have the bonus too. 0 for none.
        public int AlliesWithinFeet;

        public NextRollModifierFollowUp(ActiveSpellModifier Modifier, string When)
        {
            this.Modifier = Modifier;
            this.When = When;
            AlliesWithinFeet = 0;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (When != "Always" && !LastingSpell.HasSaveResult(ReachedCreature, When))
                {
                    continue;
                }

                CombatLogLine BonusLine = new CombatLogLine();
                string Separator = string.Empty;
                foreach (PlayerCharacter Combatant in Fight.Bodies)
                {
                    bool IsNearAlly = AlliesWithinFeet > 0 && Combatant.CurrentHP > 0 && Fight.Relations.IsAllied(SpellUser, Combatant)
                        && OverworldEncounter.IsWithinRange(SpellUser, Combatant, AlliesWithinFeet);
                    if (Combatant == SpellUser || IsNearAlly)
                    {
                        Combatant.ActiveSpells.AddNextRollModifier(new NextRollModifier(Modifier, ReachedCreature));
                        BonusLine.AddText(Separator).AddCombatant(Combatant);
                        Separator = ", ";
                    }
                }

                BonusLine.AddText(": +" + Modifier.Value + " " + Modifier.Kind.ToLowerInvariant() + " bonus for the next roll with ").AddCombatant(ReachedCreature);
                Fight.ReportOutcome(BonusLine.AddText(" (" + string.Join(", ", Modifier.Rolls.Split(',')) + ")."));
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
