using System;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class UnlockableBook : UnlockableItem
    {
        public const string UnitType = "Book";

        private CardBook _BookToBuy;
        public List<UnlockableBookSkin> ListUnlockedSkin;
        public List<UnlockableBookSkin> ListLockedSkin;
        public List<UnlockableBookAlt> ListUnlockedAlt;
        public List<UnlockableBookAlt> ListLockedAlt;
        public bool ShowSkin;
        public CardBook BookToBuy
        {
            get
            {
                UnlockableBook ShopBook;
                if (SorcererStreetPlayerUnlockInventory.BookLoader.DicUnlockableBook.TryGetValue(Path, out ShopBook) && ShopBook != this)
                {
                    return ShopBook.BookToBuy;
                }

                return _BookToBuy;
            }
            set
            {
                UnlockableBook ShopBook;
                if (SorcererStreetPlayerUnlockInventory.BookLoader.DicUnlockableBook.TryGetValue(Path, out ShopBook) && ShopBook != this)
                {
                    ShopBook.BookToBuy = value;
                }
                else
                {
                    _BookToBuy = value;
                }
            }
        }

        public UnlockableBook(string Path)
            : base(UnitType)
        {
            ListUnlockedSkin = new List<UnlockableBookSkin>();
            ListLockedSkin = new List<UnlockableBookSkin>();
            ListUnlockedAlt = new List<UnlockableBookAlt>();
            ListLockedAlt = new List<UnlockableBookAlt>();
            this.Path = Path;
            IsInShop = false;
        }

        public UnlockableBook(string Path, Dictionary<string, string> DicHeaderValue)
            : base(UnitType)
        {
            ListUnlockedSkin = new List<UnlockableBookSkin>();
            ListLockedSkin = new List<UnlockableBookSkin>();
            ListUnlockedAlt = new List<UnlockableBookAlt>();
            ListLockedAlt = new List<UnlockableBookAlt>();
            this.Path = Path;
            Load(DicHeaderValue);
        }

        public UnlockableBook(string Path, byte UnlockQuantity, bool IsInShop)
            : base(Path, UnlockQuantity, IsInShop)
        {
            ListUnlockedSkin = new List<UnlockableBookSkin>();
            ListLockedSkin = new List<UnlockableBookSkin>();
            ListUnlockedAlt = new List<UnlockableBookAlt>();
            ListLockedAlt = new List<UnlockableBookAlt>();
        }

        public override List<string> Unlock(Player ConditionsOwner)
        {
            List<string> ListUnlockMessage = new List<string>();

            if (UnlockConditions != null)
            {
                UnlockConditions.IsUnlocked = true;
            }

            ConditionsOwner.UnlockInventory.RootBookContainer.ListLockedBook.Remove(this);
            ConditionsOwner.UnlockInventory.RootBookContainer.ListUnlockedBook.Add(this);
            BookToBuy = CardBook.GetCardBook(Path, ConditionsOwner.Inventory.GlobalBook, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);

            if (UnlockQuantity > 0)
            {
                ConditionsOwner.Inventory.DicOwnedBook.Add(Path, new CardBookInfo(BookToBuy));
                ListUnlockMessage.Add("You just received " + UnlockQuantity + "x " + BookToBuy.BookName + "!");
            }

            if (IsInShop)
            {
                ListUnlockMessage.Add(BookToBuy.BookName + " is now available in the shop!");
            }

            return ListUnlockMessage;
        }

        public UnlockableBook Copy()
        {
            UnlockableBook Copy = new UnlockableBook(Path);
            Copy.UnlockQuantity = UnlockQuantity;
            Copy.IsInShop = IsInShop;
            Copy.ShopOrder = ShopOrder;
            Copy.HiddenUntilUnlocked = HiddenUntilUnlocked;
            Copy.ShowSkin = ShowSkin;
            if (UnlockConditions != null)
            {
                Copy.UnlockConditions = UnlockConditions.Copy();
            }

            return Copy;
        }
    }
}
