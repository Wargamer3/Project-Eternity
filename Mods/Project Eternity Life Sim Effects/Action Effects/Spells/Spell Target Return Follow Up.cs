using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reached appears beside its user, as a familiar that is called.
    public sealed class SpellTargetReturnFollowUp : SpellFollowUp
    {
        public SpellTargetReturnFollowUp()
        {
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (ReachedCreature != SpellUser)
                {
                    Fight.Spells.BringBeside(SpellUser, ReachedCreature);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
