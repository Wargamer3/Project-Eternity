using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion merges with the spell user: it leaves the fight, if it was there.
    public sealed class SpellCompanionMeldFollowUp : SpellFollowUp
    {
        public SpellCompanionMeldFollowUp()
        {
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter Companion = Fight.GetLifeSharer(SpellCastContext.LastingSpell.SpellUser);
            if (Companion != null)
            {
                Companion.Combat.CombatEncounter.Banish(Companion);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
