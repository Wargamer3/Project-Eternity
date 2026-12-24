using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Remote Control's inventory commands: read a character's gear, list the gear files, and give, take, wield and wear gear
    // with the same edits as the world editor's inventory page. Without name=, they act on the controlled or selected character.
    public static class RemoteInventoryCommands
    {
        const int MaximumListedGear = 60;

        public static string GetInventory(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            PlayerCharacter GearOwner = RemoteQuery.GetCharacter(Manager, Query["name"]);
            if (GearOwner == null)
            {
                StatusCode = 404;
                return "No character by that name, and nobody is controlled or selected.";
            }

            StatusCode = 200;
            StringBuilder Report = new StringBuilder();
            CharacterInventory Gear = GearOwner.Inventory;
            Report.AppendLine(GearOwner.Name + "  " + Gear.GetCarriedCoins() + " coins, Bulk " + Gear.GetCarriedBulk() + " / " + Gear.GetMaximumBulk());
            Report.AppendLine("Weapons:");
            if (GearOwner.Combat.ListWeapon != null)
            {
                foreach (Weapon CarriedWeapon in GearOwner.Combat.ListWeapon)
                {
                    string Place = "carried";
                    if (CarriedWeapon == GearOwner.Combat.Weapon)
                    {
                        Place = "main hand";
                    }
                    else if (CarriedWeapon == GearOwner.Combat.OtherWeapon)
                    {
                        Place = "other hand";
                    }
                    Report.AppendLine("  " + CarriedWeapon.Name + "  (" + Place + ")  " + CarriedWeapon.RelativePath);
                }
            }
            if (GearOwner.Combat.WornArmor != null)
            {
                Report.AppendLine("Armor: " + GearOwner.Combat.WornArmor.Name + "  " + GearOwner.Combat.WornArmor.RelativePath);
            }
            if (GearOwner.Combat.HeldShield != null)
            {
                Report.AppendLine("Shield: " + GearOwner.Combat.HeldShield.Name + "  " + GearOwner.Combat.HeldShield.RelativePath);
            }
            Report.AppendLine("Items:");
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Gear.CopyCarried(ListCarried);
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                string Worn = "";
                if (Gear.IsWorn(CarriedStack.OwnedItem))
                {
                    Worn = "  (one worn)";
                }
                Report.AppendLine("  " + CarriedStack.OwnedItem.GetDisplayName() + " x" + CarriedStack.QuantityOwned + Worn + "  " + CarriedStack.OwnedItem.RelativePath);
            }

            return Report.ToString();
        }

        // kind=weapon|armor|shield|item&search=<words>: the gear paths that hold the words, as many as fit the answer.
        public static string GetGearList(NameValueCollection Query, out int StatusCode)
        {
            GearCatalog.GearKinds Kind;
            if (!ReadKind(Query["kind"], out Kind))
            {
                StatusCode = 400;
                return "Give kind=weapon, armor, shield or item.";
            }

            StatusCode = 200;
            string Search = Query["search"];
            if (Search == null)
            {
                Search = "";
            }
            List<string> ListGearPath = new List<string>();
            GearCatalog.CopyPaths(Kind, ListGearPath);
            StringBuilder Report = new StringBuilder();
            int Listed = 0;
            int Found = 0;
            foreach (string GearPath in ListGearPath)
            {
                if (GearPath.IndexOf(Search, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                Found++;
                if (Listed < MaximumListedGear)
                {
                    Report.AppendLine(GearPath);
                    Listed++;
                }
            }
            Report.AppendLine(Found + " found, " + Listed + " listed.");
            return Report.ToString();
        }

        // weapon=|armor=|shield=|item=<name or path>&count=<n>&spell=<name or path>: a name is a file name, with or without its [AoN n], or a part of one.
        // spell= gives the spell an item that holds one, such as a scroll, holds.
        public static string Give(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            PlayerCharacter GearOwner = RemoteQuery.GetCharacter(Manager, Query["name"]);
            GearCatalog.GearKinds Kind;
            string GearName;
            int Count;
            if (GearOwner == null || !ReadGearQuery(Query, out Kind, out GearName) || !RemoteQuery.ParseInt(Query["count"], 1, out Count) || Count < 1)
            {
                StatusCode = 400;
                return "Give weapon=, armor=, shield= or item= with a name or a path, count=<n> for items, spell=<spell> for a scroll, and name=<character> or a controlled character.";
            }

            string GearPath = GearCatalog.FindPath(Kind, GearName);
            if (GearPath.Length == 0)
            {
                StatusCode = 404;
                return "No " + Kind.ToString().ToLowerInvariant() + " named " + GearName + ". GET /gear?kind=" + Kind.ToString().ToLowerInvariant() + "&search=<words> lists them.";
            }

            string SpellPath = string.Empty;
            if (!string.IsNullOrEmpty(Query["spell"]))
            {
                Spell HeldSpell = InventoryEditing.FindSpell(Query["spell"]);
                if (HeldSpell == null)
                {
                    StatusCode = 404;
                    return "No spell named " + Query["spell"] + ".";
                }

                SpellPath = HeldSpell.RelativePath;
            }

            StatusCode = 200;
            string Result;
            InventoryEditing.AddGear(GearOwner, Kind, GearPath, Count, SpellPath, out Result);
            return Result;
        }

        // weapon=|item=<name>&count=<n>, armor=1 or shield=1: takes the gear away. An item without count goes entirely.
        public static string Take(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            PlayerCharacter GearOwner = RemoteQuery.GetCharacter(Manager, Query["name"]);
            if (GearOwner == null)
            {
                StatusCode = 404;
                return "No character by that name, and nobody is controlled or selected.";
            }

            StatusCode = 200;
            if (Query["armor"] != null)
            {
                return InventoryEditing.RemoveArmor(GearOwner);
            }
            if (Query["shield"] != null)
            {
                return InventoryEditing.RemoveShield(GearOwner);
            }
            if (Query["weapon"] != null)
            {
                Weapon CarriedWeapon = GetCarriedWeapon(GearOwner, Query["weapon"]);
                if (CarriedWeapon == null)
                {
                    StatusCode = 404;
                    return GearOwner.Name + " carries no weapon named " + Query["weapon"] + ".";
                }
                return InventoryEditing.RemoveWeapon(GearOwner, CarriedWeapon);
            }
            if (Query["item"] != null)
            {
                Item CarriedItem = GetCarriedItem(GearOwner, Query["item"]);
                int Count;
                if (CarriedItem == null)
                {
                    StatusCode = 404;
                    return GearOwner.Name + " carries no item named " + Query["item"] + ".";
                }
                if (Query["count"] == null)
                {
                    return InventoryEditing.RemoveItem(GearOwner, CarriedItem);
                }
                if (!RemoteQuery.ParseInt(Query["count"], 1, out Count) || Count < 1)
                {
                    StatusCode = 400;
                    return "count must be a positive whole number.";
                }
                return InventoryEditing.ChangeItemCount(GearOwner, CarriedItem, -Count);
            }

            StatusCode = 400;
            return "Give weapon=<name>, item=<name>, armor=1 or shield=1.";
        }

        // weapon=<name>: puts a carried weapon in the main hand.
        public static string Wield(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            PlayerCharacter GearOwner = RemoteQuery.GetCharacter(Manager, Query["name"]);
            if (GearOwner == null || Query["weapon"] == null)
            {
                StatusCode = 400;
                return "Give weapon=<name> of a carried weapon, and name=<character> or a controlled character.";
            }

            Weapon CarriedWeapon = GetCarriedWeapon(GearOwner, Query["weapon"]);
            if (CarriedWeapon == null)
            {
                StatusCode = 404;
                return GearOwner.Name + " carries no weapon named " + Query["weapon"] + ".";
            }

            StatusCode = 200;
            return InventoryEditing.MakePrimaryWeapon(GearOwner, CarriedWeapon);
        }

        // item=<name>: wears a carried item, or takes it off when it is worn.
        public static string Wear(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            PlayerCharacter GearOwner = RemoteQuery.GetCharacter(Manager, Query["name"]);
            if (GearOwner == null || Query["item"] == null)
            {
                StatusCode = 400;
                return "Give item=<name> of a carried item, and name=<character> or a controlled character.";
            }

            Item CarriedItem = GetCarriedItem(GearOwner, Query["item"]);
            if (CarriedItem == null)
            {
                StatusCode = 404;
                return GearOwner.Name + " carries no item named " + Query["item"] + ".";
            }

            StatusCode = 200;
            return InventoryEditing.ToggleWornItem(GearOwner, CarriedItem);
        }

        // add=<n>: adds coins, or takes them away when n is negative.
        public static string ChangeCoins(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            PlayerCharacter GearOwner = RemoteQuery.GetCharacter(Manager, Query["name"]);
            int Change;
            if (GearOwner == null || !RemoteQuery.ParseInt(Query["add"], 0, out Change) || Change == 0)
            {
                StatusCode = 400;
                return "Give add=<n>, negative to take coins, and name=<character> or a controlled character.";
            }

            StatusCode = 200;
            return InventoryEditing.ChangeCoins(GearOwner, Change);
        }

        static bool ReadKind(string KindName, out GearCatalog.GearKinds Kind)
        {
            foreach (GearCatalog.GearKinds GearKind in Enum.GetValues<GearCatalog.GearKinds>())
            {
                if (string.Equals(GearKind.ToString(), KindName, StringComparison.OrdinalIgnoreCase))
                {
                    Kind = GearKind;
                    return true;
                }
            }

            Kind = GearCatalog.GearKinds.Item;
            return false;
        }

        static bool ReadGearQuery(NameValueCollection Query, out GearCatalog.GearKinds Kind, out string GearName)
        {
            foreach (GearCatalog.GearKinds GearKind in Enum.GetValues<GearCatalog.GearKinds>())
            {
                string Value = Query[GearKind.ToString().ToLowerInvariant()];
                if (!string.IsNullOrEmpty(Value))
                {
                    Kind = GearKind;
                    GearName = Value;
                    return true;
                }
            }

            Kind = GearCatalog.GearKinds.Item;
            GearName = "";
            return false;
        }

        // The carried weapon whose name or path is the given one, or else whose name holds it.
        static Weapon GetCarriedWeapon(PlayerCharacter GearOwner, string WeaponName)
        {
            if (GearOwner.Combat.ListWeapon == null)
            {
                return null;
            }

            Weapon PartialMatch = null;
            foreach (Weapon CarriedWeapon in GearOwner.Combat.ListWeapon)
            {
                if (string.Equals(CarriedWeapon.Name, WeaponName, StringComparison.OrdinalIgnoreCase) || string.Equals(CarriedWeapon.RelativePath, WeaponName, StringComparison.OrdinalIgnoreCase))
                {
                    return CarriedWeapon;
                }
                if (PartialMatch == null && CarriedWeapon.Name.IndexOf(WeaponName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    PartialMatch = CarriedWeapon;
                }
            }

            return PartialMatch;
        }

        static Item GetCarriedItem(PlayerCharacter GearOwner, string ItemName)
        {
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            GearOwner.Inventory.CopyCarried(ListCarried);
            Item PartialMatch = null;
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                Item CarriedItem = CarriedStack.OwnedItem;
                if (string.Equals(CarriedItem.Name, ItemName, StringComparison.OrdinalIgnoreCase) || string.Equals(CarriedItem.RelativePath, ItemName, StringComparison.OrdinalIgnoreCase))
                {
                    return CarriedItem;
                }
                if (PartialMatch == null && CarriedItem.Name.IndexOf(ItemName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    PartialMatch = CarriedItem;
                }
            }

            return PartialMatch;
        }
    }
}
