using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelViewCharacterInventory : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacterInventory";

        private readonly PlayerCharacter ActiveCharacter;

        public ActionPanelViewCharacterInventory(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputLeftPressed())
            {
                AddToPanelListAndSelect(new ActionPanelViewCharacterActions(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                AddToPanelListAndSelect(new ActionPanelViewCharacterProficiencies(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelViewCharacterInventory(Owner, ActiveCharacter, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelViewCharacter.DrawHeader(g, ActiveCharacter);
            ActionPanelViewCharacter.DrawLeftPart(g, ActiveCharacter);

            int MenuWidth = 600;
            int MenuX = 200;
            int MenuY = 30;
            List<string> ListCoins = new List<string>();
            ListCoins.Add(ActiveCharacter.Money.ToString());
            List<string> ListWeapons = new List<string>();
            List<string> ListArmor = new List<string>();
            List<string> ListEquipment = new List<string>();
            List<string> ListConsumables = new List<string>();
            List<string> ListTreasure = new List<string>();
            if (ActiveCharacter.Combat.ListWeapon != null)
            {
                for (int W = 0; W < ActiveCharacter.Combat.ListWeapon.Count; W++)
                {
                    Weapon Held = ActiveCharacter.Combat.ListWeapon[W];
                    if (Held != null && Held.Name != null && Held.Name.Length > 0)
                    {
                        ListWeapons.Add(Held.Name);
                    }
                }
            }

            if (ActiveCharacter.Combat.HasShield)
            {
                ListWeapons.Add("Shield");
            }

            if (ActiveCharacter.Combat.WornArmor != null && ActiveCharacter.Combat.WornArmor.Name != null && ActiveCharacter.Combat.WornArmor.Name.Length > 0)
            {
                ListArmor.Add(ActiveCharacter.Combat.WornArmor.Name);
            }

            List<ItemInfo> ListCarried = new List<ItemInfo>();
            ActiveCharacter.Inventory.CopyCarried(ListCarried);
            for (int C = 0; C < ListCarried.Count; C++)
            {
                Item Owned = ListCarried[C].OwnedItem;
                if (Owned != null && !AlreadyWorn(Owned.Name))
                {
                    string Line = Owned.Name;
                    if (ListCarried[C].QuantityOwned > 1)
                    {
                        Line += " x" + ListCarried[C].QuantityOwned.ToString();
                    }

                    if (Tagged(Owned, "Food") || Tagged(Owned, "Potion") || Tagged(Owned, "Consumable") || Tagged(Owned, "Jerky"))
                    {
                        ListConsumables.Add(Line);
                    }
                    else if (Tagged(Owned, "Treasure") || Tagged(Owned, "Coin") || Tagged(Owned, "Valuable"))
                    {
                        ListTreasure.Add(Line);
                    }
                    else
                    {
                        ListEquipment.Add(Line);
                    }
                }
            }

            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Coins", ListCoins);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Weapons & Shields", ListWeapons);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Armor", ListArmor);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Equipment", ListEquipment);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Consumables", ListConsumables);
            ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Treasure", ListTreasure);
        }

        bool AlreadyWorn(string Name)
        {
            if (Name == null || Name.Length == 0)
            {
                return false;
            }

            if (ActiveCharacter.Combat.ListWeapon != null)
            {
                for (int W = 0; W < ActiveCharacter.Combat.ListWeapon.Count; W++)
                {
                    Weapon Held = ActiveCharacter.Combat.ListWeapon[W];
                    if (Held != null && Held.Name == Name)
                    {
                        return true;
                    }
                }
            }

            if (ActiveCharacter.Combat.WornArmor != null && ActiveCharacter.Combat.WornArmor.Name == Name)
            {
                return true;
            }

            return false;
        }

        static bool Tagged(Item Owned, string Tag)
        {
            if (Owned.ArrayTags == null)
            {
                return false;
            }

            for (int T = 0; T < Owned.ArrayTags.Length; T++)
            {
                if (Owned.ArrayTags[T] == Tag)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
