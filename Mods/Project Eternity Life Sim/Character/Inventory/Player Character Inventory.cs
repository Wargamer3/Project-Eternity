using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CharacterInventory
    {
        private readonly InventoryContainer RootInventoryContainer;

        public CharacterInventory()
        {
            RootInventoryContainer = new InventoryContainer("Root");
        }

        public void AddItem(ItemInfo ItemToAdd)
        {
            InventoryContainer CurrentUnitContainer = RootInventoryContainer;

            CurrentUnitContainer.AddItem(ItemToAdd);

            foreach (string ActiveTag in ItemToAdd.OwnedItem.ArrayTags)
            {
                CurrentUnitContainer = RootInventoryContainer;

                CurrentUnitContainer.AddItem(ItemToAdd);

                string[] ArraySubFolders = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveFolder in ArraySubFolders)
                {
                    InventoryContainer NewContainer;
                    if (!CurrentUnitContainer.DicFolderByName.TryGetValue(ActiveFolder, out NewContainer))
                    {
                        NewContainer = new InventoryContainer(ActiveFolder);
                        CurrentUnitContainer.DicFolderByName.Add(ActiveFolder, NewContainer);
                        CurrentUnitContainer.ListFolder.Add(NewContainer);
                    }

                    CurrentUnitContainer = NewContainer;

                    CurrentUnitContainer.AddItem(ItemToAdd);
                }
            }
        }

        public bool HasItem(string ItemName)
        {
            return RootInventoryContainer.HasItem(ItemName);
        }

        public void CopyCarried(List<ItemInfo> ListCarried)
        {
            ListCarried.Clear();
            foreach (ItemInfo CarriedItem in RootInventoryContainer.DicItemByName.Values)
            {
                if (CarriedItem.OwnedItem != null)
                {
                    ListCarried.Add(CarriedItem);
                }
            }
        }

        public bool RemoveCarried(ItemInfo Carried)
        {
            return RootInventoryContainer.ConsumeItem(Carried);
        }

        public bool FindCarriedFood(out string FoodName)
        {
            ItemInfo Food;
            if (RootInventoryContainer.TryFindTagged("Food", out Food) || RootInventoryContainer.TryFindInCategory("Food", out Food) || RootInventoryContainer.TryFindTagged("Jerky", out Food))
            {
                FoodName = Food.OwnedItem.Name;
                return !string.IsNullOrEmpty(FoodName);
            }

            FoodName = string.Empty;
            return false;
        }

        public bool HasItemInCategory(string ItemCategory)
        {
            return RootInventoryContainer.HasItemInCategory(ItemCategory);
        }

        public bool IsCarrying(string Name)
        {
            return RootInventoryContainer.ContainsTagged(Name);
        }

        public bool ConsumeCarried(string Name)
        {
            ItemInfo Found;
            if (RootInventoryContainer.TryFindTagged(Name, out Found))
            {
                return RootInventoryContainer.ConsumeItem(Found);
            }

            return false;
        }
    }
}
