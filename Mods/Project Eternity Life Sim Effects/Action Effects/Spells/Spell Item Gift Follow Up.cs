using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon its user holds or the thing it carries, whichever it chose, goes to the creature the spell was cast at.
    public sealed class SpellItemGiftFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            if (ListReachedCreature.Count > 0 && ListReachedCreature[0].CurrentHP > 0)
            {
                Give(Fight, LastingSpell.SpellUser, ListReachedCreature[0], LastingSpell.Choice);
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        private static void Give(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Receiver, string OptionName)
        {
            Weapon GivenWeapon = SpellItemChoices.FindHeldWeapon(SpellUser, OptionName);
            if (GivenWeapon != null)
            {
                SpellUser.Combat.RemoveHeldWeapon(GivenWeapon);
                SpellItemChoices.HandOver(Fight, Receiver, GivenWeapon);
                return;
            }

            Item GivenItem = SpellItemChoices.FindCarriedItem(SpellUser, OptionName);
            ItemInfo GivenStack = new ItemInfo(GivenItem, 1);
            if (GivenItem == null || !Receiver.Inventory.CanAddItem(GivenStack))
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Receiver).AddText(" has no room for it."));
                return;
            }

            Receiver.Inventory.AddItem(GivenStack);
            SpellUser.Inventory.ConsumeOne(GivenItem);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Receiver).AddText(" receives ").AddAction(GivenItem.Name).AddText("."));
        }
    }
}
