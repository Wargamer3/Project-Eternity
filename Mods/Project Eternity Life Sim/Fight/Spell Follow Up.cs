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

        // The average damage to the creature of an action the spell being weighed goes on with, at the rank of the spell.
        protected static int GetAIActionDamage(PlayerCharacter SpellUser, string ActionPath, PlayerCharacter Creature)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            int CastRank = LifeSimCharacterParams.GlobalParams.SpellCastContext.CastRank;
            SpellCasts.BeginNestedCast();
            CastableSpell FollowingAction = new CastableSpell(SpellUser, new Spell(ActionPath), string.Empty, null, CastRank, false);
            LifeSimSpellCastContext ActionContext = FollowingAction.Prepare(CastRank, 0, Creature);
            int AverageDamage = CastableSpell.GetAverageDamage(ActionContext);
            foreach (SpellFollowUp ActionFollowUp in new List<SpellFollowUp>(ActionContext.ListFollowUp))
            {
                AverageDamage += ActionFollowUp.GetAIDamage(SpellUser, Creature, StrikeDegree.Success);
            }

            SpellCasts.EndNestedCast();
            return AverageDamage;
        }

        // What it is worth to a friend it reaches, in average damage to the foes of that friend. A little, for an action the user has no better use for.
        public virtual int GetAIHelp(PlayerCharacter Friend)
        {
            return 1;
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
