using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The magic items a creature carries that were activated as often as they can be in a day.
    public static class SpentItems
    {
        public static List<Item> GetSpentItems(PlayerCharacter Holder, int HighestLevel)
        {
            List<Item> ListSpent = new List<Item>();
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Holder.Inventory.CopyCarried(ListCarried);
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                Item CarriedItem = CarriedStack.OwnedItem;
                if (!CarriedItem.IsBroken && CarriedItem.NeedsOvercharge() && TreasureLevel.GetLevel(CarriedItem) <= HighestLevel)
                {
                    ListSpent.Add(CarriedItem);
                }
            }

            return ListSpent;
        }

        // Null when it carries no spent item of that name.
        public static Item FindSpentItem(PlayerCharacter Holder, int HighestLevel, string OptionName)
        {
            List<string> ListName = new List<string>();
            foreach (Item SpentItem in GetSpentItems(Holder, HighestLevel))
            {
                SpellItemChoices.AddName(ListName, SpentItem.Name);
                if (ListName[ListName.Count - 1] == OptionName)
                {
                    return SpentItem;
                }
            }

            return null;
        }
    }
}
