using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CharacterInventory
    {
        // What an activation did to the copy: a daily use spent, the copy used up, or an overcharged copy broken or destroyed.
        public enum ItemUseOutcomes { Used, UsedUp, Broken, Destroyed }

        private const int DefaultEncumbranceLimit = 5;
        // The DC of the flat check an overcharged copy rolls: it breaks on a success and is destroyed on a failure.
        private const int OverchargeFlatCheckDifficulty = 10;
        private const int DefaultMaximumBulk = 10;
        private const int LightItemsPerBulk = 10;
        private const int CoinsPerBulk = 1000;
        private const int EncumberedSpeedPenalty = 10;
        private const int MinimumEncumberedSpeed = 5;

        private readonly PlayerCharacter Character;
        private readonly Dictionary<string, ItemInfo> DicCarriedItem;
        private readonly Dictionary<string, Item> DicWornItem;
        private int CarriedCoins;
        public int BaseEncumbranceLimit = DefaultEncumbranceLimit;
        public int BaseMaximumBulk = DefaultMaximumBulk;
        public int BulkLimitBonus;
        // Added to the most it can carry only.
        public int MaximumBulkBonus;

        public CharacterInventory(PlayerCharacter Character)
        {
            this.Character = Character;
            DicCarriedItem = new Dictionary<string, ItemInfo>();
            DicWornItem = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
        }

        public long GetCarriedBulk()
        {
            return GetGearBulkUnits() / LightItemsPerBulk + CarriedCoins / CoinsPerBulk;
        }

        public int GetCarriedCoins()
        {
            return CarriedCoins;
        }

        internal void RestoreStack(ItemInfo Stack, bool Worn)
        {
            DicCarriedItem[Stack.OwnedItem.InventoryKey] = Stack;
            if (Worn && !string.IsNullOrEmpty(Stack.OwnedItem.GetWearSlot()))
            {
                DicWornItem[Stack.OwnedItem.GetWearSlot()] = Stack.OwnedItem;
            }
        }

        internal void ClearForLoad()
        {
            DicCarriedItem.Clear();
            DicWornItem.Clear();
        }

        internal void RestoreCoins(int Quantity)
        {
            CarriedCoins = Quantity;
        }

        public bool SetCarriedCoins(int Quantity)
        {
            if (Quantity < 0 || (Quantity > CarriedCoins && GetCarriedBulk() + Quantity / CoinsPerBulk - CarriedCoins / CoinsPerBulk > GetMaximumBulk()))
            {
                return false;
            }

            CarriedCoins = Quantity;
            return true;
        }

        public int GetEncumbranceLimit()
        {
            return Math.Max(0, BaseEncumbranceLimit + Character.STR + BulkLimitBonus);
        }

        public int GetMaximumBulk()
        {
            return Math.Max(0, BaseMaximumBulk + Character.STR + BulkLimitBonus + MaximumBulkBonus);
        }

        public bool IsEncumbered()
        {
            return GetCarriedBulk() > GetEncumbranceLimit();
        }

        public int AdjustSpeedForEncumbrance(int SpeedFeet)
        {
            if (SpeedFeet > MinimumEncumberedSpeed && IsEncumbered())
            {
                return Math.Max(MinimumEncumberedSpeed, SpeedFeet - EncumberedSpeedPenalty);
            }
            return SpeedFeet;
        }

        public bool CanAddItem(ItemInfo ItemToAdd)
        {
            if (ItemToAdd.OwnedItem == null || ItemToAdd.QuantityOwned == 0 || string.IsNullOrEmpty(ItemToAdd.OwnedItem.InventoryKey))
            {
                return false;
            }

            int QuantityInStack = 0;
            Item ItemForBulk = ItemToAdd.OwnedItem;
            if (DicCarriedItem.TryGetValue(ItemForBulk.InventoryKey, out ItemInfo Stored))
            {
                QuantityInStack = Stored.QuantityOwned;
                ItemForBulk = Stored.OwnedItem;
            }

            if (QuantityInStack + ItemToAdd.QuantityOwned > byte.MaxValue)
            {
                return false;
            }
            long AddedBulk = GetBulkUnits(ItemForBulk.Bulk) * ItemToAdd.QuantityOwned;
            return FitsBulkLimit(GetGearBulkUnits() + AddedBulk);
        }

        public bool AddItem(ItemInfo ItemToAdd)
        {
            if (!CanAddItem(ItemToAdd))
            {
                return false;
            }

            string Key = ItemToAdd.OwnedItem.InventoryKey;
            if (DicCarriedItem.TryGetValue(Key, out ItemInfo Stored))
            {
                Stored.QuantityOwned = Convert.ToByte(Stored.QuantityOwned + ItemToAdd.QuantityOwned);
            }
            else
            {
                Stored = ItemToAdd;
            }
            DicCarriedItem[Key] = Stored;
            return true;
        }

        internal void ResetPassiveBonuses()
        {
            BaseEncumbranceLimit = DefaultEncumbranceLimit;
            BaseMaximumBulk = DefaultMaximumBulk;
            BulkLimitBonus = 0;
            MaximumBulkBonus = 0;
        }

        public bool IsWorn(Item Item)
        {
            return DicWornItem.TryGetValue(Item.GetWearSlot(), out Item Worn) && Worn == Item;
        }

        public bool ToggleWornItem(Item Item)
        {
            if (!DicCarriedItem.TryGetValue(Item.InventoryKey, out ItemInfo Stored))
            {
                return false;
            }

            Item OwnedItem = Stored.OwnedItem;
            string Slot = OwnedItem.GetWearSlot();
            if (string.IsNullOrEmpty(Slot))
            {
                return false;
            }

            if (IsWorn(OwnedItem))
            {
                DicWornItem.Remove(Slot);
            }
            else
            {
                DicWornItem[Slot] = OwnedItem;
            }
            Character.RefreshPassiveBonuses();
            return true;
        }

        public void CopyWearableItems(List<Item> ListWearable)
        {
            ListWearable.Clear();
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                if (!string.IsNullOrEmpty(CarriedStack.OwnedItem.GetWearSlot()))
                {
                    ListWearable.Add(CarriedStack.OwnedItem);
                }
            }
        }

        // True when the character wears an item with the trait, as a magic one.
        public bool WearsItemWithTrait(string TraitPath)
        {
            foreach (Item WornItem in DicWornItem.Values)
            {
                if (WornItem.ListTraitsRelativePath.Contains(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        internal void CopyWornTraits(List<Trait> ListTrait)
        {
            foreach (Item WornItem in DicWornItem.Values)
            {
                ListTrait.AddRange(WornItem.ListTraits);
            }
        }

        internal bool CanEquipWeapon(Weapon Weapon)
        {
            if (Weapon == null)
            {
                return true;
            }

            return FitsBulkLimit(GetItemBulkUnits() + GetArmorBulkUnits() + GetShieldBulkUnits() + GetBulkUnits(Weapon.Bulk));
        }

        internal bool CanCarryAdditionalWeapon(Weapon Weapon)
        {
            if (Weapon == null)
            {
                return true;
            }

            return FitsBulkLimit(GetGearBulkUnits() + GetBulkUnits(Weapon.Bulk));
        }

        internal bool CanEquipArmor(Armor Armor)
        {
            return Armor == null || FitsBulkLimit(GetItemBulkUnits() + GetWeaponBulkUnits() + GetShieldBulkUnits() + GetBulkUnits(Armor.Bulk));
        }

        internal bool CanEquipShield(Shield Shield)
        {
            return Shield == null || FitsBulkLimit(GetItemBulkUnits() + GetWeaponBulkUnits() + GetArmorBulkUnits() + GetBulkUnits(Shield.Bulk));
        }

        private bool FitsBulkLimit(long BulkUnits)
        {
            return BulkUnits / LightItemsPerBulk + CarriedCoins / CoinsPerBulk <= GetMaximumBulk();
        }

        private long GetGearBulkUnits()
        {
            return GetItemBulkUnits() + GetWeaponBulkUnits() + GetArmorBulkUnits() + GetShieldBulkUnits();
        }

        private long GetArmorBulkUnits()
        {
            if (Character.Combat.WornArmor != null)
            {
                return GetBulkUnits(Character.Combat.WornArmor.Bulk);
            }
            return 0;
        }

        private long GetShieldBulkUnits()
        {
            if (Character.Combat.HeldShield != null)
            {
                return GetBulkUnits(Character.Combat.HeldShield.Bulk);
            }
            return 0;
        }

        private long GetItemBulkUnits()
        {
            long BulkUnits = 0;
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                BulkUnits += GetBulkUnits(CarriedStack.OwnedItem.Bulk) * CarriedStack.QuantityOwned;
            }
            return BulkUnits;
        }

        private long GetWeaponBulkUnits()
        {
            long BulkUnits = 0;
            if (Character.Combat.ListWeapon != null)
            {
                foreach (Weapon CarriedWeapon in Character.Combat.ListWeapon)
                {
                    if (CarriedWeapon != null)
                    {
                        BulkUnits += GetBulkUnits(CarriedWeapon.Bulk);
                    }
                }
            }
            Weapon CurrentWeapon = Character.Combat.Weapon;
            if (CurrentWeapon != null && (Character.Combat.ListWeapon == null || !Character.Combat.ListWeapon.Contains(CurrentWeapon)))
            {
                BulkUnits += GetBulkUnits(CurrentWeapon.Bulk);
            }
            return BulkUnits;
        }

        // 1 for something light, 10 for each Bulk.
        public static long GetBulkUnits(string Bulk)
        {
            if (string.IsNullOrWhiteSpace(Bulk))
            {
                return 0;
            }
            Bulk = Bulk.Trim();
            if (string.Equals(Bulk, "L", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }
            if (int.TryParse(Bulk, out int WholeBulk) && WholeBulk > 0)
            {
                return WholeBulk * Convert.ToInt64(LightItemsPerBulk);
            }
            return 0;
        }

        public bool HasItem(string ItemName)
        {
            if (string.IsNullOrEmpty(ItemName))
            {
                return false;
            }

            if (DicCarriedItem.ContainsKey(ItemName))
            {
                return true;
            }

            foreach (ItemInfo ActiveStack in DicCarriedItem.Values)
            {
                if (ActiveStack.OwnedItem.Name == ItemName)
                {
                    return true;
                }
            }
            return false;
        }

        // The capabilities of the carried items, one per stack.
        public void CopyCarriedItemCapabilities(List<CharacterCapability> ListCapability)
        {
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                ListCapability.AddRange(CarriedStack.OwnedItem.ArrayCapability);
            }
        }

        // True when the item is the item of one of the carried stacks.
        public bool CarriesItem(Item CarriedItem)
        {
            ItemInfo Stored;
            return DicCarriedItem.TryGetValue(CarriedItem.InventoryKey, out Stored) && Stored.OwnedItem == CarriedItem;
        }

        // Uses up one of the carried item, such as a scroll whose spell was cast.
        public bool ConsumeOne(Item CarriedItem)
        {
            return RemoveCarried(new ItemInfo(CarriedItem, 1));
        }

        // One activation of a carried copy, such as casting the spell of a scroll or a wand. A copy without daily uses is used up.
        // A copy activated as many times as it can be today is overcharged: it breaks on a DC 10 flat check success and is destroyed on a failure.
        public ItemUseOutcomes UseItem(Item UsedItem, int FlatCheckNatural)
        {
            if (UsedItem.UsesPerDay == 0)
            {
                ConsumeOne(UsedItem);
                return ItemUseOutcomes.UsedUp;
            }

            if (!UsedItem.NeedsOvercharge())
            {
                UsedItem.UsesToday++;
                UsedItem.RefreshCapabilityNames();
                return ItemUseOutcomes.Used;
            }

            UsedItem.OverchargedToday = true;
            if (FlatCheckNatural >= OverchargeFlatCheckDifficulty)
            {
                UsedItem.IsBroken = true;
                UsedItem.RefreshCapabilityNames();
                return ItemUseOutcomes.Broken;
            }

            ConsumeOne(UsedItem);
            return ItemUseOutcomes.Destroyed;
        }

        // Daily preparations: the character prepares one carried staff with a spell on one of its lists, the one it chose or else the first one.
        // The staff holds as many charges as the rank of the character's highest spell slot, plus the bonus charges; the other staves lose theirs.
        public void PrepareStaff(int BonusCharges)
        {
            Item PreparedStaff = null;
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                Item CarriedStaff = CarriedStack.OwnedItem;
                if (!CarriedStaff.IsStaff())
                {
                    continue;
                }

                CarriedStaff.Charges = 0;
                if (CanPrepareStaff(CarriedStaff) && (PreparedStaff == null || (CarriedStaff.IsChosenForPreparation && !PreparedStaff.IsChosenForPreparation)))
                {
                    PreparedStaff = CarriedStaff;
                }
            }

            if (PreparedStaff != null)
            {
                ChooseStaffForPreparation(PreparedStaff);
                PreparedStaff.Charges = Character.Combat.GetHighestDailySpellSlotRank() + BonusCharges;
            }

            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                CarriedStack.OwnedItem.RefreshCapabilityNames();
            }
        }

        // A staff can be prepared by a character that has one of its spells on one of its lists.
        public bool CanPrepareStaff(Item CarriedStaff)
        {
            foreach (StaffSpell ListedSpell in CarriedStaff.ListStaffSpell)
            {
                foreach (string SourceName in Character.Combat.GetSpellcastingSourceNames())
                {
                    if (CarriedStaff.ArrayCapability.Length > 0 && Character.Combat.IsOnSourceSpellList(SourceName, GetStaffCapabilitySpell(CarriedStaff, ListedSpell)))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static Spell GetStaffCapabilitySpell(Item CarriedStaff, StaffSpell ListedSpell)
        {
            return CarriedStaff.ArrayCapability[CarriedStaff.ListStaffSpell.IndexOf(ListedSpell)].SourceItemSpell;
        }

        // The staff the character prepares at its next daily preparations. The other staves are no longer chosen.
        public void ChooseStaffForPreparation(Item ChosenStaff)
        {
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                CarriedStack.OwnedItem.IsChosenForPreparation = CarriedStack.OwnedItem == ChosenStaff;
            }
        }

        // The carried items with the trait that hold a spell, such as scrolls, in the order the stacks are kept.
        public List<Item> GetItemsHoldingSpellWithTrait(string TraitPath)
        {
            List<Item> ListHoldingItem = new List<Item>();
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                if (CarriedStack.OwnedItem.GetStoredSpell() != null && CarriedStack.OwnedItem.ListTraitsRelativePath.Contains(TraitPath))
                {
                    ListHoldingItem.Add(CarriedStack.OwnedItem);
                }
            }

            return ListHoldingItem;
        }

        // The carried items with the trait, such as magic items, in the order the stacks are kept.
        public List<Item> GetCarriedItemsWithTrait(string TraitPath)
        {
            List<Item> ListItemWithTrait = new List<Item>();
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                if (CarriedStack.OwnedItem.ListTraitsRelativePath.Contains(TraitPath))
                {
                    ListItemWithTrait.Add(CarriedStack.OwnedItem);
                }
            }

            return ListItemWithTrait;
        }

        // The copy of the stack that gets its own state, such as a torch being lit: the item itself when it is alone in its stack, or else one copy taken from the stack
        // into a stack of its own.
        public Item TakeOwnCopy(Item StackItem)
        {
            ItemInfo Stored = DicCarriedItem[StackItem.InventoryKey];
            if (Stored.QuantityOwned == 1)
            {
                DicCarriedItem.Remove(StackItem.InventoryKey);
                StackItem.MakeOwnCopy();
                DicCarriedItem[StackItem.InventoryKey] = Stored;
                return StackItem;
            }

            Stored.QuantityOwned--;
            DicCarriedItem[StackItem.InventoryKey] = Stored;
            Item SeparatedCopy = new Item(StackItem.RelativePath, null);
            if (StackItem.HasStoredSpell())
            {
                SeparatedCopy.StoreSpell(StackItem.GetStoredSpell());
            }

            SeparatedCopy.MakeOwnCopy();
            DicCarriedItem[SeparatedCopy.InventoryKey] = new ItemInfo(SeparatedCopy, 1);
            return SeparatedCopy;
        }

        // A light can be put out, and lit again while it still burns, or once burnt out with a fuel item carried, or when it needs none, such as a crank torch.
        public bool CanToggleLight(Item LightItem)
        {
            ItemLight CopyLight = LightItem.GetLight();
            if (!CopyLight.IsLightSource())
            {
                return false;
            }

            if (LightItem.IsLit || !CopyLight.BurnsOut() || LightItem.LightHoursLeft > 0d || CopyLight.FuelItemPath.Length == 0)
            {
                return true;
            }

            return FindCarriedItem(CopyLight.FuelItemPath) != null;
        }

        // Puts the light out, or lights one copy of the stack. A light that burnt out burns again for its full time, using up a fuel item when it needs one.
        // Returns the copy whose light changed.
        public Item ToggleLight(Item LightItem)
        {
            Item ToggledCopy = TakeOwnCopy(LightItem);
            if (ToggledCopy.IsLit)
            {
                ToggledCopy.IsLit = false;
                ToggledCopy.RefreshCapabilityNames();
                return ToggledCopy;
            }

            ItemLight CopyLight = ToggledCopy.GetLight();
            if (CopyLight.BurnsOut() && ToggledCopy.LightHoursLeft <= 0d)
            {
                if (CopyLight.FuelItemPath.Length > 0)
                {
                    ConsumeOne(FindCarriedItem(CopyLight.FuelItemPath));
                }

                ToggledCopy.LightHoursLeft = CopyLight.BurnHours;
            }

            ToggledCopy.IsLit = true;
            ToggledCopy.RefreshCapabilityNames();
            return ToggledCopy;
        }

        // Puts out everything it carries that burns, as a gust on its torch.
        public void SnuffFires()
        {
            foreach (ItemInfo CarriedStack in new List<ItemInfo>(DicCarriedItem.Values))
            {
                if (CarriedStack.OwnedItem.IsLit && CarriedStack.OwnedItem.GetLight().BurnsOut())
                {
                    ToggleLight(CarriedStack.OwnedItem);
                }
            }
        }

        // Lights the brightest thing it carries that burns, as a torch or a lantern, unless one burns already.
        public void LightOneFire()
        {
            Item BrightestLight = null;
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                Item CarriedItem = CarriedStack.OwnedItem;
                ItemLight CarriedLight = CarriedItem.GetLight();
                if (!CarriedLight.BurnsOut())
                {
                    continue;
                }

                if (CarriedItem.IsLit)
                {
                    return;
                }

                if (CanToggleLight(CarriedItem) && (BrightestLight == null || CarriedLight.BrightRadiusFeet > BrightestLight.GetLight().BrightRadiusFeet))
                {
                    BrightestLight = CarriedItem;
                }
            }

            if (BrightestLight != null)
            {
                ToggleLight(BrightestLight);
            }
        }

        // The lit copies burn for the hours that passed. A light that burns out goes out, and an item used up by its light, such as a torch, is gone.
        public void BurnLights(double Hours)
        {
            List<Item> ListBurntOut = null;
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                Item CarriedItem = CarriedStack.OwnedItem;
                if (!CarriedItem.IsLit || !CarriedItem.GetLight().BurnsOut())
                {
                    continue;
                }

                CarriedItem.LightHoursLeft -= Hours;
                if (CarriedItem.LightHoursLeft <= 0d)
                {
                    if (ListBurntOut == null)
                    {
                        ListBurntOut = new List<Item>();
                    }

                    ListBurntOut.Add(CarriedItem);
                }
            }

            if (ListBurntOut == null)
            {
                return;
            }

            foreach (Item BurntOutItem in ListBurntOut)
            {
                BurntOutItem.IsLit = false;
                BurntOutItem.LightHoursLeft = 0d;
                Character.Logs.AddLog(BurntOutItem.Name + " burns out.");
                if (BurntOutItem.GetLight().ConsumedWhenBurntOut)
                {
                    ConsumeOne(BurntOutItem);
                }
                else
                {
                    BurntOutItem.RefreshCapabilityNames();
                }
            }
        }

        // Adds the light of each lit copy the character carries, around it or in a cone toward where it faces.
        public void AddLightSourcesTo(List<EncounterLightSource> ListSource)
        {
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                if (CarriedStack.OwnedItem.ShedsLight())
                {
                    ListSource.Add(new EncounterLightSource(CarriedStack.OwnedItem.GetLight(), Character));
                }
            }
        }

        // The lit light the character carries that reaches the farthest, which the picture shows around it. Null when it carries none.
        public ItemLight GetWidestShedLight()
        {
            ItemLight WidestLight = null;
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                if (!CarriedStack.OwnedItem.ShedsLight())
                {
                    continue;
                }

                ItemLight CarriedLight = CarriedStack.OwnedItem.GetLight();
                if (WidestLight == null || CarriedLight.BrightRadiusFeet + CarriedLight.DimRadiusFeet > WidestLight.BrightRadiusFeet + WidestLight.DimRadiusFeet)
                {
                    WidestLight = CarriedLight;
                }
            }

            return WidestLight;
        }

        // The first carried copy of the item at the path. Null when none is carried.
        public Item FindCarriedItem(string ItemPath)
        {
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                if (string.Equals(CarriedStack.OwnedItem.RelativePath, ItemPath, StringComparison.OrdinalIgnoreCase))
                {
                    return CarriedStack.OwnedItem;
                }
            }

            return null;
        }

        // The carried staves, in the order the stacks are kept.
        public List<Item> GetStaves()
        {
            List<Item> ListStaff = new List<Item>();
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                if (CarriedStack.OwnedItem.IsStaff())
                {
                    ListStaff.Add(CarriedStack.OwnedItem);
                }
            }

            return ListStaff;
        }

        // Daily preparations: every carried copy with daily uses can be activated again, and overcharged again.
        public void RefreshDailyUses()
        {
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                CarriedStack.OwnedItem.UsesToday = 0;
                CarriedStack.OwnedItem.OverchargedToday = false;
                CarriedStack.OwnedItem.RefreshCapabilityNames();
            }
        }

        public void CopyCarried(List<ItemInfo> ListCarried)
        {
            ListCarried.Clear();
            ListCarried.AddRange(DicCarriedItem.Values);
        }

        public bool RemoveCarried(ItemInfo Carried)
        {
            Item OwnedItem = Carried.OwnedItem;
            if (OwnedItem == null || !DicCarriedItem.TryGetValue(OwnedItem.InventoryKey, out ItemInfo Stored) || Stored.OwnedItem != OwnedItem)
            {
                return false;
            }

            if (Stored.QuantityOwned > 1)
            {
                Stored.QuantityOwned--;
                DicCarriedItem[OwnedItem.InventoryKey] = Stored;
                return true;
            }

            DicCarriedItem.Remove(OwnedItem.InventoryKey);
            if (IsWorn(OwnedItem))
            {
                DicWornItem.Remove(OwnedItem.GetWearSlot());
                Character.RefreshPassiveBonuses();
            }
            return true;
        }

        public bool FindCarriedFood(out string FoodName)
        {
            Item Food = FindItem("Food", false);
            if (Food == null)
            {
                Food = FindItem("Food", true);
            }
            if (Food == null)
            {
                Food = FindItem("Jerky", false);
            }
            if (Food != null)
            {
                FoodName = Food.Name;
                return !string.IsNullOrEmpty(FoodName);
            }

            FoodName = string.Empty;
            return false;
        }

        public bool HasItemInCategory(string ItemCategory)
        {
            return FindItem(ItemCategory, true) != null;
        }

        // True when it holds as many items of the names or of the categories, each separated by |. A category covers those below it, as Gem for Gem/Greater Precious.
        public bool CarriesItems(string ItemNames, string ItemCategories, int NeededCount)
        {
            string[] ArrayName = ItemNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            string[] ArrayCategory = ItemCategories.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            int CarriedCount = 0;
            foreach (ItemInfo CarriedStack in DicCarriedItem.Values)
            {
                if (Array.IndexOf(ArrayName, CarriedStack.OwnedItem.Name) >= 0 || IsInOneCategory(CarriedStack.OwnedItem, ArrayCategory))
                {
                    CarriedCount += CarriedStack.QuantityOwned;
                }
            }

            return CarriedCount >= NeededCount;
        }

        private static bool IsInOneCategory(Item CarriedItem, string[] ArrayCategory)
        {
            if (CarriedItem.ArrayTags == null)
            {
                return false;
            }

            foreach (string ItemTag in CarriedItem.ArrayTags)
            {
                foreach (string ItemCategory in ArrayCategory)
                {
                    if (ItemTag == ItemCategory || ItemTag.StartsWith(ItemCategory + "/", StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool IsCarrying(string Name)
        {
            return FindItem(Name, false) != null;
        }

        public bool ConsumeCarried(string Name)
        {
            Item Found = FindItem(Name, false);
            if (Found != null)
            {
                return RemoveCarried(DicCarriedItem[Found.InventoryKey]);
            }

            return false;
        }

        private Item FindItem(string Name, bool ByCategory)
        {
            if (string.IsNullOrEmpty(Name))
            {
                return null;
            }

            string CategoryPrefix = Name + "/";
            foreach (ItemInfo ActiveStack in DicCarriedItem.Values)
            {
                Item OwnedItem = ActiveStack.OwnedItem;
                if (!ByCategory && OwnedItem.Name == Name)
                {
                    return OwnedItem;
                }

                if (OwnedItem.ArrayTags == null)
                {
                    continue;
                }

                foreach (string ActiveTag in OwnedItem.ArrayTags)
                {
                    if (ActiveTag == Name || (ByCategory && ActiveTag != null && ActiveTag.StartsWith(CategoryPrefix, StringComparison.Ordinal)))
                    {
                        return OwnedItem;
                    }
                }
            }
            return null;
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
