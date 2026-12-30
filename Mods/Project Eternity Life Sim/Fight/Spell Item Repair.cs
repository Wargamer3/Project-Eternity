using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell mends the broken thing its user chose.
    public sealed class SpellItemRepair : SpellDeed
    {
        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            return BrokenItems.FindBrokenItem(SpellUser, Choice) != null;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            Item MendedItem = BrokenItems.FindBrokenItem(DoingSpell.SpellUser, DoingSpell.Choice);
            if (MendedItem != null)
            {
                MendedItem.Mend();
                DoingSpell.SpellUser.Logs.AddLog(MendedItem.Name + " is whole again.");
            }
        }
    }
}
