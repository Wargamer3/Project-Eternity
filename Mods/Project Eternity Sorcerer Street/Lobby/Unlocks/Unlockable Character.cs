using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class UnlockablePlayerCharacter : UnlockableItem
    {
        public const string CharacterType = "Character";

        private PlayerCharacter _CharacterToBuy;
        public List<UnlockableCharacterSkin> ListUnlockedSkin;
        public List<UnlockableCharacterSkin> ListLockedSkin;
        public List<UnlockableCharacterAlt> ListUnlockedAlt;
        public List<UnlockableCharacterAlt> ListLockedAlt;
        public bool ShowSkin;
        public PlayerCharacter CharacterToBuy
        {
            get
            {
                UnlockablePlayerCharacter ShopCharacter;
                if (SorcererStreetPlayerUnlockInventory.CharacterLoader.DicUnlockableCharacter.TryGetValue(Path, out ShopCharacter) && ShopCharacter != this)
                {
                    return ShopCharacter.CharacterToBuy;
                }

                return _CharacterToBuy;
            }
            set
            {
                UnlockablePlayerCharacter ShopCharacter;
                if (SorcererStreetPlayerUnlockInventory.CharacterLoader.DicUnlockableCharacter.TryGetValue(Path, out ShopCharacter) && ShopCharacter != this)
                {
                    ShopCharacter.CharacterToBuy = value;
                }
                else
                {
                    _CharacterToBuy = value;
                }
            }
        }

        public UnlockablePlayerCharacter(string Path)
            : base(CharacterType)
        {
            ListUnlockedSkin = new List<UnlockableCharacterSkin>();
            ListLockedSkin = new List<UnlockableCharacterSkin>();
            ListUnlockedAlt = new List<UnlockableCharacterAlt>();
            ListLockedAlt = new List<UnlockableCharacterAlt>();
            this.Path = Path;
            UnlockQuantity = 0;
        }

        public UnlockablePlayerCharacter(string Path, Dictionary<string, string> DicHeaderValue)
            : base(CharacterType)
        {
            ListUnlockedSkin = new List<UnlockableCharacterSkin>();
            ListLockedSkin = new List<UnlockableCharacterSkin>();
            ListUnlockedAlt = new List<UnlockableCharacterAlt>();
            ListLockedAlt = new List<UnlockableCharacterAlt>();
            this.Path = Path;
            Load(DicHeaderValue);
        }

        public UnlockablePlayerCharacter(string Path, byte UnlockQuantity, bool IsInShop)
            : base(Path, UnlockQuantity, IsInShop)
        {
            ListUnlockedSkin = new List<UnlockableCharacterSkin>();
            ListLockedSkin = new List<UnlockableCharacterSkin>();
            ListUnlockedAlt = new List<UnlockableCharacterAlt>();
            ListLockedAlt = new List<UnlockableCharacterAlt>();
        }

        public override List<string> Unlock(Player ConditionsOwner)
        {
            List<string> ListUnlockMessage = new List<string>();

            if (UnlockConditions != null)
            {
                UnlockConditions.IsUnlocked = true;
            }

            ConditionsOwner.UnlockInventory.RootCharacterContainer.ListLockedCharacter.Remove(this);
            ConditionsOwner.UnlockInventory.RootCharacterContainer.ListUnlockedCharacter.Add(this);
            CharacterToBuy = new PlayerCharacter(Path, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);

            if (UnlockQuantity > 0)
            {
                ConditionsOwner.Inventory.DicOwnedCharacter.Add(Path, new PlayerCharacterInfo(CharacterToBuy));
                ListUnlockMessage.Add("You just received " + UnlockQuantity + "x " + CharacterToBuy.Name + "!");
            }

            if (IsInShop)
            {
                ListUnlockMessage.Add(CharacterToBuy.Name + " is now available in the shop!");
            }

            return ListUnlockMessage;
        }

        public UnlockablePlayerCharacter Copy()
        {
            UnlockablePlayerCharacter Copy = new UnlockablePlayerCharacter(Path);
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
