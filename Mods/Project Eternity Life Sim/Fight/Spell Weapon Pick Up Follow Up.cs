using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell picks up the nearest weapon that lies within its reach, once the rest of the spell is done.
    public sealed class SpellWeaponPickUpFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            return new EncounterWeaponSnatch(Fight, SpellCastContext.LastingSpell.SpellUser);
        }
    }
}
