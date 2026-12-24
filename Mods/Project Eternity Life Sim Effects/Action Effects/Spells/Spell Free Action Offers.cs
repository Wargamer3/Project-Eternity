using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The offers a spell or an action makes to its user once it took effect (SpellFreeActionOfferFollowUp).
    public sealed class SpellFreeActionOffers : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell LastingSpell;
        private readonly string CapabilityPath;
        private readonly List<PlayerCharacter> ListReachedCreature;

        public SpellFreeActionOffers(Skirmish Fight, ActiveSpell LastingSpell, string CapabilityPath, List<PlayerCharacter> ListReachedCreature)
        {
            this.Fight = Fight;
            this.LastingSpell = LastingSpell;
            this.CapabilityPath = CapabilityPath;
            this.ListReachedCreature = new List<PlayerCharacter>(ListReachedCreature);
        }

        public override void PlayStages()
        {
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (!ReachedCreature.ActiveSpells.SharesCast(LastingSpell))
                {
                    FreeActionOffer Offer = new FreeActionOffer(CapabilityPath, ReachedCreature, 0, 0, null);
                    Offer.Open(Fight, LastingSpell.SpellUser);
                }
            }

            IsComplete = true;
        }
    }
}
