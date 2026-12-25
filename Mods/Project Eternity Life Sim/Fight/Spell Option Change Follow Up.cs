using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of an action changes the option of a spell it cast that still lasts, once the action took effect.
    public sealed class SpellOptionChangeFollowUp : SpellFollowUp
    {
        private readonly ActiveSpell ChangedSpell;
        private readonly string Choice;

        public SpellOptionChangeFollowUp(ActiveSpell ChangedSpell, string Choice)
        {
            this.ChangedSpell = ChangedSpell;
            this.Choice = Choice;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            return new EncounterSpellOptionChange(Fight, ChangedSpell, Choice);
        }
    }
}
