using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user Feints each creature the spell reached, without needing to be next to it.
    public sealed class SpellFeintFollowUp : SpellFollowUp
    {
        // What the DC of the Feint comes from: Perception, or a save by its name.
        private readonly string Defense;

        public SpellFeintFollowUp(string Defense)
        {
            this.Defense = Defense;
        }

        public override bool HarmsTarget()
        {
            return true;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                new FeintManeuver("Deception", 1, Defense).Apply(Fight, SpellUser, ReachedCreature, RandomHelper.Next(20) + 1);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
