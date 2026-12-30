using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the action takes the weapon the spell that grants the action keeps aside, when its check has the degree, which ends that spell.
    public sealed class SpellStoredWeaponSnatchFollowUp : SpellFollowUp
    {
        private readonly string When;

        public SpellStoredWeaponSnatchFollowUp(string When)
        {
            this.When = When;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            ActiveSpell GrantingSpell = LastingSpell.SourceCastableSpell.GrantingSpell;
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (GrantingSpell != null && GrantingSpell.StoredWeapon != null && LastingSpell.HasSaveResult(ReachedCreature, When))
                {
                    Weapon SnatchedWeapon = GrantingSpell.StoredWeapon;
                    GrantingSpell.StoredWeapon = null;
                    SpellItemChoices.HandOver(Fight, LastingSpell.SpellUser, SnatchedWeapon);
                    GrantingSpell.SpellUser.ActiveSpells.EndSpell(GrantingSpell);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }
    }
}
