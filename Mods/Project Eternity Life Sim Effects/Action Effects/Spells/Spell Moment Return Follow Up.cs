using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class SpellMomentReturnFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            return new EncounterMomentReturn(Fight, SpellCastContext.LastingSpell.SourceCastableSpell.GrantingSpell);
        }
    }
}
