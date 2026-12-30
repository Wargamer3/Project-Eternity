using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of an action changes the option of a spell it cast that still lasts, once the action took effect.
    public sealed class SpellOptionChangeFollowUp : SpellFollowUp
    {
        private readonly ActiveSpell ChangedSpell;
        private readonly string Choice;
        private readonly int LostRounds;

        public SpellOptionChangeFollowUp(ActiveSpell ChangedSpell, string Choice)
            : this(ChangedSpell, Choice, 0)
        {
        }

        // LostRounds: the rounds the change costs the spell.
        public SpellOptionChangeFollowUp(ActiveSpell ChangedSpell, string Choice, int LostRounds)
        {
            this.LostRounds = LostRounds;
            this.ChangedSpell = ChangedSpell;
            this.Choice = Choice;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            return new EncounterSpellOptionChange(Fight, ChangedSpell, Choice, LostRounds);
        }
    }
}
