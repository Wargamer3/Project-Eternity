using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion that lives by the life of the spell user appears beside it.
    public sealed class SpellCompanionReturnFollowUp : SpellFollowUp
    {
        public SpellCompanionReturnFollowUp()
        {
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            PlayerCharacter Companion = Fight.GetLifeSharer(SpellUser);
            if (Companion != null)
            {
                Fight.Spells.BringBeside(SpellUser, Companion);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
