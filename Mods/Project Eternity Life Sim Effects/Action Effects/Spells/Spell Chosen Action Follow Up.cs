using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell goes on with another action, at the rank of the spell, on a creature it chooses or on the first one the action can target.
    public sealed class SpellChosenActionFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;
        private readonly bool HarmsTarget;
        private readonly bool AsksUser;
        private readonly bool WithinSpellRange;

        public SpellChosenActionFollowUp(string ActionPath, bool HarmsTarget, bool AsksUser, bool WithinSpellRange)
        {
            this.ActionPath = ActionPath;
            this.HarmsTarget = HarmsTarget;
            this.AsksUser = AsksUser;
            this.WithinSpellRange = WithinSpellRange;
        }

        // The action hurts the creature its user chooses, as the bolt of a storm.
        public override int GetAIDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            if (!HarmsTarget)
            {
                return 0;
            }

            return GetAIActionDamage(SpellUser, ActionPath, Creature);
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            CastableSpell ChosenAction = new CastableSpell(SpellUser, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
            ChosenAction.FollowedSpell = SpellCastContext.LastingSpell;
            int RangeFeet = -1;
            if (WithinSpellRange)
            {
                RangeFeet = SpellCastContext.RangeFeet;
            }

            return new SpellChosenAction(Fight, ChosenAction, HarmsTarget, AsksUser, RangeFeet);
        }
    }
}
