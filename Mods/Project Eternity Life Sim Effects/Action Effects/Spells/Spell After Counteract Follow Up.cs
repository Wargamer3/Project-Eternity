using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell counteracted an effect: its user goes on with an action on the creature that had it, at the rank of the spell.
    public sealed class SpellAfterCounteractFollowUp : SpellFollowUp
    {
        private readonly string ActionPath;

        public SpellAfterCounteractFollowUp(string ActionPath)
        {
            this.ActionPath = ActionPath;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            if (!SpellCastContext.Counteract.HasCounteracted || SpellCastContext.Target == null)
            {
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            CastableSpell FollowingAction = new CastableSpell(SpellUser, new Spell(ActionPath), string.Empty, null, SpellCastContext.CastRank, false);
            return new EncounterFollowUpAction(Fight, FollowingAction, SpellCastContext.Target);
        }

        // The action does nothing unless the check succeeds, about once in two.
        public override int GetAIDamage(PlayerCharacter SpellUser, PlayerCharacter Creature, StrikeDegree Degree)
        {
            SpellCounteract Counteract = LifeSimCharacterParams.GlobalParams.SpellCastContext.Counteract;
            if (!SpellUser.Combat.CombatEncounter.Fight.Spells.HasCounteractTarget(SpellUser, Creature, Counteract))
            {
                return 0;
            }

            return GetAIActionDamage(SpellUser, ActionPath, Creature) / 2;
        }

        // The blast would hurt a friend.
        public override int GetAIHelp(PlayerCharacter Friend)
        {
            return 0;
        }
    }
}
