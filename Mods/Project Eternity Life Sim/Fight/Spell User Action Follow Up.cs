using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action on itself, at the rank of the spell.
    public sealed class SpellUserActionFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;

        public SpellUserActionFollowUp(string ActionPath)
        {
            this.ActionPath = ActionPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            return new EncounterFollowUpAction(Fight, new CastableSpell(SpellUser, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false), SpellUser);
        }
    }
}
