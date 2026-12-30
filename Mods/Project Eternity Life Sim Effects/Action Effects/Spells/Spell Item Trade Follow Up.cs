using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon its user chose, in its own hand, and the one in the hand of the creature trade places, when the save of the creature lets them.
    public sealed class SpellItemTradeFollowUp : SpellFollowUp
    {
        private readonly string When;
        private readonly long MaximumBulkUnits;

        public SpellItemTradeFollowUp(string When, long MaximumBulkUnits)
        {
            this.When = When;
            this.MaximumBulkUnits = MaximumBulkUnits;
        }

        public override bool HarmsTarget()
        {
            return true;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            foreach (PlayerCharacter Holder in ListReachedCreature)
            {
                if (LastingSpell.HasSaveResult(Holder, When))
                {
                    Trade(Fight, LastingSpell.SpellUser, Holder, LastingSpell.Choice);
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        private void Trade(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Holder, string OptionName)
        {
            Weapon OwnWeapon = SpellItemChoices.FindHeldWeapon(SpellUser, OptionName);
            List<Weapon> ListForeignWeapon = SpellItemChoices.GetHeldWeapons(Holder, MaximumBulkUnits);
            if (OwnWeapon == null || ListForeignWeapon.Count == 0)
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("There is nothing to trade."));
                return;
            }

            Weapon ForeignWeapon = ListForeignWeapon[0];
            SpellUser.Combat.RemoveHeldWeapon(OwnWeapon);
            Holder.Combat.RemoveHeldWeapon(ForeignWeapon);
            SpellItemChoices.HandOver(Fight, SpellUser, ForeignWeapon);
            SpellItemChoices.HandOver(Fight, Holder, OwnWeapon);
        }
    }
}
