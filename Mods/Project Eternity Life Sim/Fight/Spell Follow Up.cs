using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a spell has creatures do once it took effect, or once its user Sustained it, as an ally that uses a reaction to Escape. The spell goes on once it is over.
    /// </summary>
    public abstract class SpellFollowUp
    {
        // The average damage it deals the creature once the check of the spell's user, or its save, has the degree. 0 for one that deals none.
        public virtual int GetAIDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            return 0;
        }

        // True when it is something the user of the spell only wants for a foe, as a spell that sends it away. The computer reads it to choose a target.
        public virtual bool HarmsTarget()
        {
            return false;
        }

        // ListReachedCreature: the creatures the cast reached, or those the spell affects as its user Sustains it.
        public abstract EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature);
    }
}
