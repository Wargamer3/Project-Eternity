using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The master of the companion that used the action pays a Focus Point for it.
    public sealed class SpellMasterFocusFollowUp : SpellFollowUp
    {
        public SpellMasterFocusFollowUp()
        {
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            SpellCastContext.LastingSpell.SpellUser.Combat.Owner.Combat.Focus.SpendPoint();
            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
