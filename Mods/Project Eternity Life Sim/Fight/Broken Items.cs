using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The things a character carries that broke, as a wand used once too often.
    public static class BrokenItems
    {
        public static List<Item> GetBrokenItems(PlayerCharacter Holder)
        {
            List<Item> ListBroken = new List<Item>();
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Holder.Inventory.CopyCarried(ListCarried);
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                if (CarriedStack.OwnedItem.IsBroken)
                {
                    ListBroken.Add(CarriedStack.OwnedItem);
                }
            }

            return ListBroken;
        }

        // Null when it carries no broken thing of that name.
        public static Item FindBrokenItem(PlayerCharacter Holder, string OptionName)
        {
            List<string> ListName = new List<string>();
            foreach (Item BrokenItem in GetBrokenItems(Holder))
            {
                SpellItemChoices.AddName(ListName, BrokenItem.Name);
                if (ListName[ListName.Count - 1] == OptionName)
                {
                    return BrokenItem;
                }
            }

            return null;
        }
    }
}
