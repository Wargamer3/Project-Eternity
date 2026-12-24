using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class GrantingSpellShorteningFollowUp : SpellFollowUp
    {
        private readonly int Rounds;

        public GrantingSpellShorteningFollowUp(int Rounds)
        {
            this.Rounds = Rounds;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            return new GrantingSpellShortening(SpellCastContext.GrantingSpell, Rounds);
        }
    }
}
