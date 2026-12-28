using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature a spell reaches can use an action once for free, on one of its foes.
    public sealed class SpellActionOfferToCreatureFollowUp : SpellFollowUp
    {
        private readonly string CapabilityPath;

        public SpellActionOfferToCreatureFollowUp(string CapabilityPath)
        {
            this.CapabilityPath = CapabilityPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            foreach (PlayerCharacter OfferedCreature in ListReachedCreature)
            {
                List<PlayerCharacter> ListFoe = new List<PlayerCharacter>();
                foreach (PlayerCharacter Combatant in Fight.Bodies)
                {
                    if (Combatant.CurrentHP > 0 && Fight.Relations.IsEnemy(OfferedCreature, Combatant))
                    {
                        ListFoe.Add(Combatant);
                    }
                }

                new RepeatedFreeAction(CapabilityPath, ListFoe, 1).Open(OfferedCreature);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
