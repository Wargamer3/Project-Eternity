using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell no longer holds the creatures whose result matches.
    public sealed class SpellReleaseFollowUp : SpellFollowUp
    {
        private readonly string When;

        public SpellReleaseFollowUp(string When)
        {
            this.When = When;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (LastingSpell.HasSaveResult(ReachedCreature, When))
                {
                    ReachedCreature.Combat.ReleaseGrapple(LastingSpell.SpellUser);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
