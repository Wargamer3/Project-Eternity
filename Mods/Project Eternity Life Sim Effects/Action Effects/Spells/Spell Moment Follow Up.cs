using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is cast: it keeps the moment, for its user to come back to.
    public sealed class SpellMomentFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell BeaconSpell = SpellCastContext.LastingSpell;
            BeaconSpell.Moment = new SpellMoment(Fight, BeaconSpell.SpellUser);
            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
