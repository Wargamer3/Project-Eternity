using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon on the ground its user chose appears in its hand, from wherever it lies within the range.
    public sealed class SpellWeaponCallFollowUp : SpellFollowUp
    {
        private readonly int RangeFeet;

        public SpellWeaponCallFollowUp(int RangeFeet)
        {
            this.RangeFeet = RangeFeet;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            EncounterWeaponTarget CalledWeapon = SpellItemChoices.FindFallenWeapon(SpellUser, RangeFeet, LastingSpell.Choice);
            if (CalledWeapon == null)
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("There is nothing left to call."));
            }
            else
            {
                CalledWeapon.DropChunk.RemoveDroppedWeapon(CalledWeapon.Weapon);
                SpellItemChoices.HandOver(Fight, SpellUser, CalledWeapon.Weapon);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
