using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon its user chose leaves its hand and floats beside it while the spell lasts (ActiveSpell.StoredWeapon). It falls when the spell ends.
    public sealed class SpellWeaponCradleFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            Weapon CradledWeapon = SpellItemChoices.FindHeldWeapon(SpellUser, LastingSpell.Choice);
            if (CradledWeapon != null && SpellUser.ActiveSpells.IsLasting(LastingSpell))
            {
                SpellUser.Combat.RemoveHeldWeapon(CradledWeapon);
                LastingSpell.StoredWeapon = CradledWeapon;
                Fight.ReportOutcome(new CombatLogLine().AddAction(CradledWeapon.Name).AddText(" floats beside ").AddCombatant(SpellUser).AddText("."));
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
