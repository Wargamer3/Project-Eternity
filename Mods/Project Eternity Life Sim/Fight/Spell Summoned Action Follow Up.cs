using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the spell summoned goes on with an action on itself, at the rank of the spell.
    public sealed class SpellSummonedActionFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;

        public SpellSummonedActionFollowUp(string ActionPath)
        {
            this.ActionPath = ActionPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.ActiveSpells.SummoningSpell == SpellCastContext.LastingSpell)
                {
                    CastableSpell SummonedAction = new CastableSpell(Combatant, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
                    ListSequence.Add(new EncounterFollowUpAction(Fight, SummonedAction, Combatant));
                }
            }

            return new EncounterOrderedSequences(ListSequence);
        }
    }
}
