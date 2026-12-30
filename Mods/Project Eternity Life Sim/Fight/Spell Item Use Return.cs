using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spent item its user chose can be activated once more today.
    public sealed class SpellItemUseReturn : SpellDeed
    {
        // The level of the item is at most that of its user divided by this.
        private readonly int LevelDivisor;

        public SpellItemUseReturn(int LevelDivisor)
        {
            this.LevelDivisor = LevelDivisor;
        }

        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            return SpentItems.FindSpentItem(SpellUser, SpellUser.Level / LevelDivisor, Choice) != null;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            Item SpentItem = SpentItems.FindSpentItem(DoingSpell.SpellUser, DoingSpell.SpellUser.Level / LevelDivisor, DoingSpell.Choice);
            if (SpentItem != null)
            {
                SpentItem.GiveUseBack();
                DoingSpell.SpellUser.Logs.AddLog(SpentItem.Name + " can be activated once more today.");
            }
        }
    }
}
