using System;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class UnlockableCard : UnlockableItem
    {
        public const string UnitType = "Card";

        private Card _CardToBuy;
        public List<UnlockableCardSkin> ListUnlockedSkin;
        public List<UnlockableCardSkin> ListLockedSkin;
        public List<UnlockableCardAlt> ListUnlockedAlt;
        public List<UnlockableCardAlt> ListLockedAlt;
        public Card CardToBuy
        {
            get
            {
                UnlockableCard ShopCard;
                if (SorcererStreetPlayerUnlockInventory.CardLoader.DicUnlockableCard.TryGetValue(Path, out ShopCard) && ShopCard != this)
                {
                    return ShopCard.CardToBuy;
                }

                return _CardToBuy;
            }
            set
            {
                UnlockableCard ShopCard;
                if (SorcererStreetPlayerUnlockInventory.CardLoader.DicUnlockableCard.TryGetValue(Path, out ShopCard) && ShopCard != this)
                {
                    ShopCard.CardToBuy = value;
                }
                else
                {
                    _CardToBuy = value;
                }
            }
        }

        public UnlockableCard(string Path)
            : base(UnitType)
        {
            ListUnlockedSkin = new List<UnlockableCardSkin>();
            ListLockedSkin = new List<UnlockableCardSkin>();
            ListUnlockedAlt = new List<UnlockableCardAlt>();
            ListLockedAlt = new List<UnlockableCardAlt>();
            this.Path = Path;
            IsInShop = false;
        }

        public UnlockableCard(string Path, Dictionary<string, string> DicHeaderValue)
            : base(UnitType)
        {
            ListUnlockedSkin = new List<UnlockableCardSkin>();
            ListLockedSkin = new List<UnlockableCardSkin>();
            ListUnlockedAlt = new List<UnlockableCardAlt>();
            ListLockedAlt = new List<UnlockableCardAlt>();
            this.Path = Path;
            Load(DicHeaderValue);
        }

        public UnlockableCard(string Path, byte UnlockQuantity, bool IsInShop)
            : base(Path, UnlockQuantity, IsInShop)
        {
            ListUnlockedSkin = new List<UnlockableCardSkin>();
            ListLockedSkin = new List<UnlockableCardSkin>();
            ListUnlockedAlt = new List<UnlockableCardAlt>();
            ListLockedAlt = new List<UnlockableCardAlt>();
        }

        public override List<string> Unlock(Player ConditionsOwner)
        {
            List<string> ListUnlockMessage = new List<string>();

            if (UnlockConditions != null)
            {
                UnlockConditions.IsUnlocked = true;
            }

            ConditionsOwner.UnlockInventory.RootCardContainer.ListLockedCard.Remove(this);
            ConditionsOwner.UnlockInventory.RootCardContainer.ListUnlockedCard.Add(this);
            CardToBuy = Card.LoadCard(Path, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);

            if (UnlockQuantity > 0)
            {
                ConditionsOwner.Inventory.GlobalBook.AddCopies(CardToBuy, UnlockQuantity);
                ListUnlockMessage.Add("You just received " + UnlockQuantity + "x " + CardToBuy.Name + "!");
            }

            if (IsInShop)
            {
                ListUnlockMessage.Add(CardToBuy.Name + " is now available in the shop!");
            }

            return ListUnlockMessage;
        }

        public UnlockableCard Copy()
        {
            UnlockableCard Copy = new UnlockableCard(Path);
            Copy.UnlockQuantity = UnlockQuantity;
            Copy.IsInShop = IsInShop;
            Copy.ShopOrder = ShopOrder;
            Copy.HiddenUntilUnlocked = HiddenUntilUnlocked;
            Copy.UnlockScenePath = UnlockScenePath;
            if (UnlockConditions != null)
            {
                Copy.UnlockConditions = UnlockConditions.Copy();
            }

            return Copy;
        }
    }
}
