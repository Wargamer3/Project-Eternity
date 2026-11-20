using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct InventoryContainer
    {
        internal Dictionary<string, InventoryContainer> DicFolderByName;
        internal List<InventoryContainer> ListFolder;//Share the same folders as the dictionnary
        internal Dictionary<string, ItemInfo> DicItemByName;

        public string Name;
        public ActionLogHolder Logs;

        public InventoryContainer(string Name)
        {
            this.Name = Name;

            DicFolderByName = new Dictionary<string, InventoryContainer>();
            ListFolder = new List<InventoryContainer>();
            DicItemByName = new Dictionary<string, ItemInfo>();
            Logs = new ActionLogHolder();
        }

        public void Init(LifeSimCharacterParams SharedMapContex)
        {
        }

        public bool HasItemInCategory(string Category)
        {
            return DicFolderByName.ContainsKey(Category);
        }

        public bool HasItem(string ItemName)
        {
            return DicItemByName.ContainsKey(ItemName);
        }

        public bool ContainsTagged(string Name)
        {
            ItemInfo Found;
            return TryFindTagged(Name, out Found);
        }

        public bool TryFindTagged(string Name, out ItemInfo Found)
        {
            foreach (ItemInfo Info in DicItemByName.Values)
            {
                if (ItemMatches(Info, Name))
                {
                    Found = Info;
                    return true;
                }
            }

            foreach (InventoryContainer Folder in ListFolder)
            {
                if (Folder.TryFindTagged(Name, out Found))
                {
                    return true;
                }
            }

            Found = new ItemInfo();
            return false;
        }

        public bool TryFindInCategory(string Category, out ItemInfo Found)
        {
            InventoryContainer CategoryContainer;
            if (DicFolderByName.TryGetValue(Category, out CategoryContainer))
            {
                return CategoryContainer.TryFindFirst(out Found);
            }

            Found = new ItemInfo();
            return false;
        }

        private bool TryFindFirst(out ItemInfo Found)
        {
            foreach (ItemInfo Info in DicItemByName.Values)
            {
                if (Info.OwnedItem != null)
                {
                    Found = Info;
                    return true;
                }
            }

            foreach (InventoryContainer ActiveFolder in ListFolder)
            {
                if (ActiveFolder.TryFindFirst(out Found))
                {
                    return true;
                }
            }

            Found = new ItemInfo();
            return false;
        }

        private static bool ItemMatches(ItemInfo Info, string Name)
        {
            if (Info.OwnedItem == null)
            {
                return false;
            }

            if (Info.OwnedItem.Name == Name)
            {
                return true;
            }

            if (Info.OwnedItem.ArrayTags == null)
            {
                return false;
            }

            for (int T = 0; T < Info.OwnedItem.ArrayTags.Length; T++)
            {
                if (Info.OwnedItem.ArrayTags[T] == Name)
                {
                    return true;
                }
            }

            return false;
        }

        public void AddItem(ItemInfo ItemToAdd)
        {
            if (!DicItemByName.ContainsKey(ItemToAdd.OwnedItem.RelativePath))
            {
                DicItemByName.Add(ItemToAdd.OwnedItem.RelativePath, ItemToAdd);
                Logs.AddLog("Added " + ItemToAdd.OwnedItem.RelativePath);
            }
        }

        public bool ConsumeItem(ItemInfo ItemToConsume)
        {
            if (ItemToConsume.OwnedItem == null)
            {
                throw new System.ArgumentException("Cannot consume an item without an owned item.", nameof(ItemToConsume));
            }

            if (!TryFindOwned(ItemToConsume.OwnedItem, out ItemInfo Stored) || Stored.QuantityOwned == 0)
            {
                return false;
            }

            SetQuantity(Stored.OwnedItem, (byte)(Stored.QuantityOwned - 1));
            Logs.AddLog("Consumed " + Stored.OwnedItem.RelativePath);
            return true;
        }

        bool TryFindOwned(Item OwnedItem, out ItemInfo Stored)
        {
            if (DicItemByName.TryGetValue(OwnedItem.RelativePath, out Stored) && ReferenceEquals(Stored.OwnedItem, OwnedItem))
            {
                return true;
            }

            foreach (InventoryContainer ActiveFolder in ListFolder)
            {
                if (ActiveFolder.TryFindOwned(OwnedItem, out Stored))
                {
                    return true;
                }
            }

            Stored = new ItemInfo();
            return false;
        }

        void SetQuantity(Item OwnedItem, byte Quantity)
        {
            string Key = OwnedItem.RelativePath;
            if (DicItemByName.TryGetValue(Key, out ItemInfo Stored) && ReferenceEquals(Stored.OwnedItem, OwnedItem))
            {
                if (Quantity == 0)
                {
                    DicItemByName.Remove(Key);
                }
                else
                {
                    Stored.QuantityOwned = Quantity;
                    DicItemByName[Key] = Stored;
                }
            }

            foreach (InventoryContainer ActiveFolder in ListFolder)
            {
                ActiveFolder.SetQuantity(OwnedItem, Quantity);
            }
        }
    }

    public struct ItemInfo
    {
        public Item OwnedItem;
        public byte QuantityOwned;

        public ItemInfo(Item OwnedItem, byte QuantityOwned)
        {
            this.OwnedItem = OwnedItem;
            this.QuantityOwned = QuantityOwned;
        }
    }

}
