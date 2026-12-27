using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the action goes on by casting on itself a spell it knows from a pool of innate spells, which spends a use of the pool.
    public sealed class SpellInnateCastFollowUp : SpellFollowUp
    {
        private readonly string PoolName;
        private readonly string SpellPath;

        public SpellInnateCastFollowUp(string PoolName, string SpellPath)
        {
            this.PoolName = PoolName;
            this.SpellPath = SpellPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            return new EncounterFollowUpAction(Fight, new CastableSpell(SpellUser, new Spell(SpellPath)).CreateFromPool(PoolName), SpellUser);
        }
    }
}
