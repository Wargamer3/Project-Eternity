using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lets the spell user ask a question about each creature whose result matches, without a check of its own.
    public sealed class RecalledAnswerFollowUp : SpellFollowUp
    {
        private readonly string When;
        private readonly string CapabilityPath;

        public RecalledAnswerFollowUp(string When, string CapabilityPath)
        {
            this.When = When;
            this.CapabilityPath = CapabilityPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (LastingSpell.HasSaveResult(ReachedCreature, When))
                {
                    new FreeActionOffer(CapabilityPath, ReachedCreature).Open(Fight, LastingSpell.SpellUser);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
