using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion of the spell user takes the hand with some actions. Nothing happens when it already acted this turn or isn't there.
    public sealed class SpellCompanionCommandFollowUp : SpellFollowUp
    {
        private readonly int CompanionActions;

        public SpellCompanionCommandFollowUp(int CompanionActions)
        {
            this.CompanionActions = CompanionActions;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter Companion = Fight.GetCommandableMinion(SpellCastContext.LastingSpell.SpellUser);
            if (Companion == null)
            {
                return new EncounterOrderedSequences(new List<EncounterSequence>());
            }

            return new EncounterMinionCommand(Fight, Companion, CompanionActions);
        }
    }
}
