using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class SpellPointOutFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            return new SpellPointOut(Fight, LastingSpell.SpellUser, LastingSpell.CastSpell.Name, ListReachedCreature);
        }
    }
}
