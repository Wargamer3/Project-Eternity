using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gear changes made by hand, from the world editor's inventory page and from the Remote Control. They give and take gear for free,
    // but keep the Bulk limits of the equip rules. Each returns what happened, for the editor's message line or the Remote Control answer.
    public static class InventoryEditing
    {
        public const int MaximumStack = byte.MaxValue;

        // A weapon goes in a free hand, or is carried when both are taken. Armor and a shield replace the ones worn.
        // An item made with the spell it holds, such as a scroll, holds the spell at SpellPath, which it must be able to hold. SpellPath is empty for other gear.
        // Each copy with daily uses, such as a wand, is its own stack. False when the character did not get it; Result says why.
        public static bool AddGear(PlayerCharacter Who, GearCatalog.GearKinds Kind, string GearPath, int Quantity, string SpellPath, out string Result)
        {
            if (!GearCatalog.HasFile(Kind, GearPath))
            {
                Result = "No " + Kind.ToString().ToLowerInvariant() + " file " + GearPath + ".";
                return false;
            }

            switch (Kind)
            {
                case GearCatalog.GearKinds.Weapon:
                    if (!AddWeapon(Who, new Weapon(GearPath, null), out Result))
                    {
                        return false;
                    }
                    break;

                case GearCatalog.GearKinds.Armor:
                    Armor AddedArmor = new Armor(GearPath, null, null, null, null, null);
                    if (!Who.Combat.EquipArmor(AddedArmor))
                    {
                        Result = Who.Name + " cannot wear " + AddedArmor.Name + ": maximum Bulk exceeded.";
                        return false;
                    }
                    Result = Who.Name + " wears " + AddedArmor.Name + ".";
                    break;

                case GearCatalog.GearKinds.Shield:
                    Shield AddedShield = new Shield(GearPath, null);
                    if (!Who.Combat.EquipShield(AddedShield))
                    {
                        Result = Who.Name + " cannot hold " + AddedShield.Name + ": maximum Bulk exceeded.";
                        return false;
                    }
                    Result = Who.Name + " holds " + AddedShield.Name + ".";
                    break;

                default:
                    Item AddedItem = CreateItem(GearPath, SpellPath);
                    if (AddedItem == null)
                    {
                        Item EmptyItem = new Item(GearPath, null);
                        Result = EmptyItem.Name + " holds a spell of rank " + EmptyItem.HeldSpellRank + " or lower, not a cantrip or a focus spell: give its spell.";
                        return false;
                    }

                    int Count = Math.Clamp(Quantity, 1, MaximumStack);
                    if (AddedItem.UsesPerDay > 0)
                    {
                        for (int C = 1; C < Count; C++)
                        {
                            if (!Who.Inventory.AddItem(new ItemInfo(CreateItem(GearPath, SpellPath), 1)))
                            {
                                Result = Who.Name + " cannot carry " + Count + " " + AddedItem.GetDisplayName() + ": maximum Bulk exceeded.";
                                return false;
                            }
                        }

                        Count = 1;
                    }

                    if (!Who.Inventory.AddItem(new ItemInfo(AddedItem, Convert.ToByte(Count))))
                    {
                        Result = Who.Name + " cannot carry " + Count + " " + AddedItem.GetDisplayName() + ": maximum Bulk or stack size exceeded.";
                        return false;
                    }
                    Result = Who.Name + " carries " + Math.Clamp(Quantity, 1, MaximumStack) + " more " + AddedItem.GetDisplayName() + ".";
                    break;
            }

            KeepResidentInventory(Who);
            return true;
        }

        // A new copy of the item. An item made with the spell it holds holds the spell at SpellPath: null when it cannot hold it.
        private static Item CreateItem(string GearPath, string SpellPath)
        {
            Item CreatedItem = new Item(GearPath, null);
            if (!CreatedItem.HoldsChosenSpell())
            {
                return CreatedItem;
            }

            Spell HeldSpell = FindSpell(SpellPath);
            if (HeldSpell == null || !CreatedItem.CanHoldSpell(HeldSpell))
            {
                return null;
            }

            CreatedItem.StoreSpell(new Spell(HeldSpell.RelativePath));
            return CreatedItem;
        }

        // The spell of the catalog at the path, or whose name is the given one. Null when there is none.
        public static Spell FindSpell(string SpellPathOrName)
        {
            Spell SpellAtPath = LifeSimCharacterParams.SpellCatalog.GetSpell(SpellPathOrName);
            if (SpellAtPath != null)
            {
                return SpellAtPath;
            }

            foreach (Spell CatalogSpell in LifeSimCharacterParams.SpellCatalog.GetSpells())
            {
                if (string.Equals(CatalogSpell.Name, SpellPathOrName, StringComparison.OrdinalIgnoreCase))
                {
                    return CatalogSpell;
                }
            }

            return null;
        }

        // The spells of the catalog the item can hold, such as every 1st-rank spell for a 1st-rank scroll.
        public static List<Spell> GetHoldableSpells(Item HoldingItem)
        {
            List<Spell> ListHoldableSpell = new List<Spell>();
            foreach (Spell CatalogSpell in LifeSimCharacterParams.SpellCatalog.GetSpells())
            {
                if (HoldingItem.CanHoldSpell(CatalogSpell))
                {
                    ListHoldableSpell.Add(CatalogSpell);
                }
            }

            return ListHoldableSpell;
        }

        static bool AddWeapon(PlayerCharacter Who, Weapon AddedWeapon, out string Result)
        {
            Who.Combat.Hold(AddedWeapon);
            if (Who.Combat.ListWeapon == null || !Who.Combat.ListWeapon.Contains(AddedWeapon))
            {
                Result = Who.Name + " cannot carry " + AddedWeapon.Name + ": maximum Bulk exceeded.";
                return false;
            }

            if (Who.Combat.Weapon == AddedWeapon)
            {
                Result = Who.Name + " wields " + AddedWeapon.Name + ".";
            }
            else if (Who.Combat.OtherWeapon == AddedWeapon)
            {
                Result = Who.Name + " holds " + AddedWeapon.Name + " in the other hand.";
            }
            else
            {
                Result = Who.Name + " carries " + AddedWeapon.Name + ".";
            }

            return true;
        }

        public static string MakePrimaryWeapon(PlayerCharacter Who, Weapon CarriedWeapon)
        {
            Who.Combat.HoldAsPrimary(CarriedWeapon);
            KeepResidentInventory(Who);
            return Who.Name + " wields " + CarriedWeapon.Name + ".";
        }

        public static string RemoveWeapon(PlayerCharacter Who, Weapon CarriedWeapon)
        {
            Who.Combat.DiscardWeapon(CarriedWeapon);
            KeepResidentInventory(Who);
            return CarriedWeapon.Name + " taken from " + Who.Name + ".";
        }

        public static string RemoveArmor(PlayerCharacter Who)
        {
            if (Who.Combat.WornArmor == null)
            {
                return Who.Name + " wears no armor.";
            }

            string ArmorName = Who.Combat.WornArmor.Name;
            Who.Combat.EquipArmor(null);
            KeepResidentInventory(Who);
            return ArmorName + " taken from " + Who.Name + ".";
        }

        public static string RemoveShield(PlayerCharacter Who)
        {
            if (!Who.Combat.HasShield)
            {
                return Who.Name + " holds no shield.";
            }

            Who.Combat.EquipShield(null);
            KeepResidentInventory(Who);
            return "Shield taken from " + Who.Name + ".";
        }

        public static string ChangeItemCount(PlayerCharacter Who, Item CarriedItem, int Change)
        {
            int Changed = 0;
            if (Change > 0)
            {
                while (Changed < Change && Who.Inventory.AddItem(new ItemInfo(CarriedItem, 1)))
                {
                    Changed++;
                }
            }
            else
            {
                while (Changed < -Change && Who.Inventory.RemoveCarried(new ItemInfo(CarriedItem, 1)))
                {
                    Changed++;
                }
            }

            KeepResidentInventory(Who);
            return Who.Name + " carries " + GetCarriedCount(Who, CarriedItem) + " " + CarriedItem.Name + ".";
        }

        public static string RemoveItem(PlayerCharacter Who, Item CarriedItem)
        {
            return ChangeItemCount(Who, CarriedItem, -GetCarriedCount(Who, CarriedItem));
        }

        public static string ToggleWornItem(PlayerCharacter Who, Item CarriedItem)
        {
            if (!Who.Inventory.ToggleWornItem(CarriedItem))
            {
                return CarriedItem.Name + " cannot be worn.";
            }

            KeepResidentInventory(Who);
            if (Who.Inventory.IsWorn(CarriedItem))
            {
                return Who.Name + " wears " + CarriedItem.Name + ".";
            }

            return Who.Name + " took off " + CarriedItem.Name + ".";
        }

        public static string ChangeCoins(PlayerCharacter Who, int Change)
        {
            int Coins = Math.Max(0, Who.Inventory.GetCarriedCoins() + Change);
            if (!Who.Inventory.SetCarriedCoins(Coins))
            {
                return Who.Name + " cannot carry " + Coins + " coins: maximum Bulk exceeded.";
            }

            KeepResidentInventory(Who);
            return Who.Name + " carries " + Coins + " coins.";
        }

        public static int GetCarriedCount(PlayerCharacter Who, Item CarriedItem)
        {
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Who.Inventory.CopyCarried(ListCarried);
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                if (CarriedStack.OwnedItem == CarriedItem)
                {
                    return CarriedStack.QuantityOwned;
                }
            }

            return 0;
        }

        // A town resident's gear is saved with the town only once it has its own; an edit gives it one.
        static void KeepResidentInventory(PlayerCharacter Who)
        {
            if (TownLife.Book == null)
            {
                return;
            }

            TownPerson Resident = TownLife.Book.Find(Who.TownPersonId);
            if (Resident != null && Resident.SavedInventory == null)
            {
                Resident.SavedInventory = Array.Empty<byte>();
            }
        }
    }
}
