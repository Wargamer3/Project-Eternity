using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action against each creature whose result matches, one after the other. Always takes every creature, with or without a result.
    public sealed class SpellResultActionFollowUp : SpellFollowUp
    {
        private readonly string When;
        private readonly string ActionPath;

        public SpellResultActionFollowUp(string When, string ActionPath)
        {
            this.When = When;
            this.ActionPath = ActionPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            List<EncounterSequence> ListSequence = new List<EncounterSequence>();
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (When == "Always" || LastingSpell.HasSaveResult(ReachedCreature, When))
                {
                    CastableSpell ResultAction = new CastableSpell(LastingSpell.SpellUser, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
                    ListSequence.Add(new EncounterFollowUpAction(Fight, ResultAction, ReachedCreature));
                }
            }

            return new EncounterOrderedSequences(ListSequence);
        }
    }
}
