using System;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class UnlockableItem
    {
        public string ItemType;
        public string Path;
        public byte UnlockQuantity;
        public bool IsInShop;
        public int ShopOrder;
        public bool HiddenUntilUnlocked;//Not visible in the shop until unlocked
        public string UnlockScenePath = string.Empty;
        public ItemUnlockConditions UnlockConditions;

        protected UnlockableItem(string ItemType)
        {
            this.ItemType = ItemType;
        }

        public UnlockableItem(string Path, byte UnlockQuantity, bool IsInShop)
        {
            this.Path = Path;
            this.UnlockQuantity = UnlockQuantity;
            this.IsInShop = IsInShop;
        }

        public void Load(Dictionary<string, string> DicHeaderValue)
        {
            string ShopOrderValue;
            if (DicHeaderValue.TryGetValue("Order", out ShopOrderValue))
            {
                ShopOrder = int.Parse(ShopOrderValue);
                IsInShop = true;
            }

            string UnlockQuantityValue;
            if (DicHeaderValue.TryGetValue("UnlockQuantity", out UnlockQuantityValue))
            {
                UnlockQuantity = byte.Parse(UnlockQuantityValue);
            }

            ReadHeaders(DicHeaderValue);
        }

        public void ReadHeaders(Dictionary<string, string> DicHeaderValue)
        {
            UnlockConditions = new ItemUnlockConditions(DicHeaderValue);

            string SceneValue;
            if (DicHeaderValue.TryGetValue("Scene", out SceneValue))
            {
                UnlockScenePath = SceneValue;
            }

            if (UnlockConditions.ListUnlockConditions.Count > 0)
            {
                string HiddenValue;
                if (DicHeaderValue.TryGetValue("Hidden", out HiddenValue))
                {
                    HiddenUntilUnlocked = bool.Parse(HiddenValue);
                }
            }
        }

        public abstract List<string> Unlock(Player ConditionsOwner);
    }
}