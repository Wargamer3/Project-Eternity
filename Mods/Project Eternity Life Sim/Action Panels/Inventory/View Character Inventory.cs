using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelViewCharacterInventory : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacterInventory";

        private readonly PlayerCharacter ActiveCharacter;
        private readonly List<Item> ListWearable;
        private int WearableCursor;

        public ActionPanelViewCharacterInventory(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
            ListWearable = new List<Item>();
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputLeftPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterActions(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterProficiencies(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
            else
            {
                ActiveCharacter.Inventory.CopyWearableItems(ListWearable);
                if (ListWearable.Count == 0)
                {
                    return;
                }

                WearableCursor = System.Math.Clamp(WearableCursor, 0, ListWearable.Count - 1);
                if (ActiveInputManager.InputUpPressed())
                {
                    WearableCursor = System.Math.Max(0, WearableCursor - 1);
                }
                else if (ActiveInputManager.InputDownPressed())
                {
                    WearableCursor = System.Math.Min(ListWearable.Count - 1, WearableCursor + 1);
                }
                else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
                {
                    ActiveCharacter.Inventory.ToggleWornItem(ListWearable[WearableCursor]);
                }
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
            ListCoins.Add("Carried coins: " + ActiveCharacter.Inventory.GetCarriedCoins());
            if (MapManager != null)
            {
                ListCoins.Add("Household funds: " + MapManager.Home.Funds);
            }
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
                if (ActiveCharacter.Combat.HeldShield != null)
                {
                    ListWeapons.Add(ActiveCharacter.Combat.HeldShield.Name);
                }
                else
                {
                    ListWeapons.Add("Shield");
                }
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
                    string Line = Owned.GetDisplayName();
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

            List<string> ListBulk = new List<string>();
            string Bulk = ActiveCharacter.Inventory.GetCarriedBulk() + " carried / " + ActiveCharacter.Inventory.GetMaximumBulk() + " max";
            if (ActiveCharacter.Inventory.IsEncumbered())
            {
                Bulk += " (Encumbered, Clumsy 1)";
            }
            ListBulk.Add(Bulk + "  |  Unencumbered up to " + ActiveCharacter.Inventory.GetEncumbranceLimit());
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Bulk", ListBulk);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Coins", ListCoins);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Weapons & Shields", ListWeapons);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Armor", ListArmor);
            ActiveCharacter.Inventory.CopyWearableItems(ListWearable);
            if (ListWearable.Count > 0)
            {
                List<string> ListWearableLine = new List<string>();
                for (int W = 0; W < ListWearable.Count; W++)
                {
                    Item Wearable = ListWearable[W];
                    string Line = Wearable.Name;
                    if (W == WearableCursor)
                    {
                        Line = "> " + Line;
                    }
                    if (ActiveCharacter.Inventory.IsWorn(Wearable))
                    {
                        Line += " (worn)";
                    }
                    ListWearableLine.Add(Line);
                }
                MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Wearables (Confirm to wear or remove)", ListWearableLine);
            }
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
