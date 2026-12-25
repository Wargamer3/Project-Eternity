using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Whatever holds the spell user lets it go.
    public sealed class SpellBrokenHoldsFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            return new EncounterBrokenHolds(Fight, SpellCastContext.LastingSpell.SpellUser);
        }
    }
}
