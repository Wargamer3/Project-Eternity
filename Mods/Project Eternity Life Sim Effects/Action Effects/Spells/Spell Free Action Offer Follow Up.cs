using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell can use an action for free on each creature the spell reached, except on the allies that share it.
    public sealed class SpellFreeActionOfferFollowUp : SpellFollowUp
    {
        private readonly string CapabilityPath;

        public SpellFreeActionOfferFollowUp(string CapabilityPath)
        {
            this.CapabilityPath = CapabilityPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            return new SpellFreeActionOffers(Fight, SpellCastContext.LastingSpell, CapabilityPath, ListReachedCreature);
        }
    }
}
