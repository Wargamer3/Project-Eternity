using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the whole party has, for the treasures and the shops: the items of its bag with the weapons and the ridepod's parts, which each member keeps in a
    /// bag of its own, and what it pays with.
    /// </summary>
    public class DarkCloud2PartyGoods
    {
        /// <summary>
        /// robo_data.abs's limit.
        /// </summary>
        private const int RidepodAbsLimit = 99999;

        /// <summary>
        /// The flag of the Starglass once it was bought, and how many Shield Kits the ridepod takes.
        /// </summary>
        private const int StarglassBoughtFlag = 0x1B;
        private const int ShieldKitLimit = 0x15;

        private const int BadgeHimarra = 4;

        private readonly PartyBag Bag;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly List<ActionPartyMember> ListPartyMember;

        /// <summary>
        /// The weapon folder of each member, by the character's number.
        /// </summary>
        private readonly string[] ArrayWeaponFolder;

        /// <summary>
        /// Where the story keeps its flags.
        /// </summary>
        public StoryEventPlayer StoryEvents;

        public DarkCloud2PartyGoods(PartyBag Bag, DarkCloud2ItemTable ItemTable, List<ActionPartyMember> ListPartyMember, string[] ArrayWeaponFolder)
        {
            this.Bag = Bag;
            this.ItemTable = ItemTable;
            this.ListPartyMember = ListPartyMember;
            this.ArrayWeaponFolder = ArrayWeaponFolder;
            StoryEvents = null;
        }

        private ActionPartyMember GetMember(int CharacterNumber)
        {
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                if (Member.Character.Number == CharacterNumber)
                {
                    return Member;
                }
            }

            return null;
        }

        /// <summary>
        /// The board cells the party's weapons take (the bags' weapons of every member).
        /// </summary>
        public void RefreshWeaponCount()
        {
            Bag.WeaponCount = GetBagWeapons().Count;
        }

        /// <summary>
        /// The weapons and the parts of every member's bag, in the members' order.
        /// </summary>
        public List<OwnedWeapon> GetBagWeapons()
        {
            List<OwnedWeapon> ListWeapon = new List<OwnedWeapon>();
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                ListWeapon.AddRange(Member.ListBagWeapon);
            }

            return ListWeapon;
        }

        public void RemoveWeapon(OwnedWeapon LostWeapon)
        {
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                Member.ListBagWeapon.Remove(LostWeapon);
            }

            RefreshWeaponCount();
        }

        /// <summary>
        /// The item of a weapon file, found by its name among the weapons or the ridepod parts.
        /// </summary>
        public DarkCloud2ItemInfo GetWeaponInfo(OwnedWeapon BagWeapon)
        {
            DarkCloud2ItemInfo.UsedTypes UsedType = DarkCloud2ItemInfo.UsedTypes.Weapon;
            if (BagWeapon.Definition.RidepodPart != Weapon.RidepodParts.None)
            {
                UsedType = DarkCloud2ItemInfo.UsedTypes.RidepodPart;
            }

            return ItemTable.FindByName(BagWeapon.Definition.Name, UsedType);
        }

        private int CountWeapon(OwnedWeapon ActiveWeapon, int ItemNumber)
        {
            if (ActiveWeapon == null)
            {
                return 0;
            }

            DarkCloud2ItemInfo Info = GetWeaponInfo(ActiveWeapon);
            if (Info != null && Info.ItemNumber == ItemNumber)
            {
                return 1;
            }

            return 0;
        }

        /// <summary>
        /// GetNumSameItem: how many the party has, the ones in its hands, on the ridepod and in the Gift Capsules with them.
        /// </summary>
        public int GetCount(int ItemNumber)
        {
            int Total = Bag.GetCount(ItemNumber);
            foreach (PartyBagSlot ActiveSlot in Bag.ArraySlot)
            {
                Total += ActiveSlot.GetGiftCount(ItemNumber);
            }

            foreach (PartyBagSlot[] ArrayActiveItem in Bag.ArrayActiveItem)
            {
                foreach (PartyBagSlot ActiveSlot in ArrayActiveItem)
                {
                    Total += ActiveSlot.GetGiftCount(ItemNumber);
                }
            }

            foreach (ActionPartyMember Member in ListPartyMember)
            {
                Total += CountWeapon(Member.HeldMainWeapon, ItemNumber) + CountWeapon(Member.HeldSubWeapon, ItemNumber) + CountWeapon(Member.HeldLegs, ItemNumber)
                    + CountWeapon(Member.HeldBody, ItemNumber);
                foreach (OwnedWeapon BagWeapon in Member.ListBagWeapon)
                {
                    Total += CountWeapon(BagWeapon, ItemNumber);
                }
            }

            return Total;
        }

        /// <summary>
        /// What a shop gives without a cell of the bag: the ridepod's voice, the monster badges, and its core, which takes the place of the one before.
        /// </summary>
        private bool IsFitted(int ItemNumber)
        {
            switch (ItemNumber)
            {
                case DarkCloud2ItemTable.ItemVoiceUnit:
                case DarkCloud2ItemTable.ItemHimarraBadge:
                case DarkCloud2ItemTable.ItemStrongerFormBadge:
                case DarkCloud2ItemTable.ItemSlowerDrainBadge:
                    return true;

                default:
                    return IsRidepodCore(ItemNumber);
            }
        }

        /// <summary>
        /// How many of the item the cells of the bag have room for.
        /// </summary>
        public int GetRoom(int ItemNumber)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            if (Info == null)
            {
                return 0;
            }

            if (IsFitted(ItemNumber))
            {
                return 1;
            }

            return Bag.GetStackingRoom(Info);
        }

        public bool IsRidepodCore(int ItemNumber)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            return Info != null && Info.Type == DarkCloud2ItemInfo.TypeRidepodCore;
        }

        /// <summary>
        /// The core a shop has for the party's ridepod: the next one up from its own, 0 past the last.
        /// </summary>
        public int GetNextCore()
        {
            int OwnedCore = GetCore();
            if (OwnedCore <= 0 || !IsRidepodCore(OwnedCore + 1))
            {
                return 0;
            }

            return OwnedCore + 1;
        }

        private int GetCore()
        {
            foreach (PartyBagSlot ActiveSlot in Bag.ArraySlot)
            {
                if (!ActiveSlot.IsEmpty && IsRidepodCore(ActiveSlot.ItemNumber))
                {
                    return ActiveSlot.ItemNumber;
                }
            }

            return 0;
        }

        /// <summary>
        /// Whether the party has had the one of an item the shops sell only once.
        /// </summary>
        public bool IsSoldOut(int ItemNumber)
        {
            switch (ItemNumber)
            {
                case DarkCloud2ItemTable.ItemStarglass:
                    return StoryEvents.GetFlag(StarglassBoughtFlag) != 0;

                case DarkCloud2ItemTable.ItemMonsterNotes:
                case DarkCloud2ItemTable.ItemScoopMemo:
                case DarkCloud2ItemTable.ItemLureRod:
                case DarkCloud2ItemTable.ItemCookingStove:
                    return GetCount(ItemNumber) > 0;

                case DarkCloud2ItemTable.ItemVoiceUnit:
                    return Bag.HasVoiceUnit;

                case DarkCloud2ItemTable.ItemShieldKit:
                    return Bag.ShieldKitsBought >= ShieldKitLimit;

                case DarkCloud2ItemTable.ItemHimarraBadge:
                    return Bag.HasBadge(BadgeHimarra);

                default:
                    return false;
            }
        }

        /// <summary>
        /// What the party can pay in a shop's currency.
        /// </summary>
        public int GetFunds(DarkCloud2Shop.Currencies Currency)
        {
            if (Currency == DarkCloud2Shop.Currencies.Medals)
            {
                return Bag.Medals;
            }

            if (Currency == DarkCloud2Shop.Currencies.Gilda)
            {
                return Bag.Money;
            }

            ActionPartyMember Ridepod = GetMember(ActionCharacter.CharacterRidepod);
            if (Ridepod == null || Ridepod.HeldMainWeapon == null)
            {
                return 0;
            }

            return (int)Ridepod.HeldMainWeapon.Abs;
        }

        public void AddFunds(DarkCloud2Shop.Currencies Currency, int Amount)
        {
            if (Currency == DarkCloud2Shop.Currencies.Medals)
            {
                Bag.AddMedal(Amount);
                return;
            }

            if (Currency == DarkCloud2Shop.Currencies.Gilda)
            {
                Bag.AddMoney(Amount);
                return;
            }

            ActionPartyMember Ridepod = GetMember(ActionCharacter.CharacterRidepod);
            if (Ridepod != null && Ridepod.HeldMainWeapon != null)
            {
                Ridepod.HeldMainWeapon.Abs = Math.Min(Math.Max(Ridepod.HeldMainWeapon.Abs + Amount, 0f), RidepodAbsLimit);
            }
        }

        /// <summary>
        /// What a shop hands over: fitted at once for the ridepod's and Monica's forms' items, else into the bag.
        /// </summary>
        public void BuyItem(int ItemNumber, int Count)
        {
            switch (ItemNumber)
            {
                case DarkCloud2ItemTable.ItemVoiceUnit:
                    Bag.HasVoiceUnit = true;
                    return;

                case DarkCloud2ItemTable.ItemHimarraBadge:
                    Bag.AddBadge(BadgeHimarra);
                    return;

                case DarkCloud2ItemTable.ItemStrongerFormBadge:
                    Bag.AddBadge(PartyBag.BadgeStrongerForm);
                    return;

                case DarkCloud2ItemTable.ItemSlowerDrainBadge:
                    Bag.AddBadge(PartyBag.BadgeSlowerDrain);
                    return;

                case DarkCloud2ItemTable.ItemShieldKit:
                    Bag.ShieldKitsBought += Count;
                    break;

                case DarkCloud2ItemTable.ItemStarglass:
                    StoryEvents.SetFlag(StarglassBoughtFlag, 1);
                    break;
            }

            if (IsRidepodCore(ItemNumber) && GetCore() > 0)
            {
                Bag.RemoveItem(GetCore(), 1);
            }

            GiveItem(ItemNumber, Count);
        }

        /// <summary>
        /// GetItem: a weapon or a ridepod part goes to the bag of the member who holds its kind, the rest to the party's. False when the member or the
        /// weapon's file is missing.
        /// </summary>
        public bool GiveItem(int ItemNumber, int Count)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            if (Info.UsedType != DarkCloud2ItemInfo.UsedTypes.Weapon && Info.UsedType != DarkCloud2ItemInfo.UsedTypes.RidepodPart)
            {
                Bag.GetItem(ItemNumber, Count, ItemTable);
                return true;
            }

            int OwnerNumber = ActionCharacter.CharacterMax;
            if (Info.UsedType == DarkCloud2ItemInfo.UsedTypes.RidepodPart)
            {
                OwnerNumber = ActionCharacter.CharacterRidepod;
            }
            else if (Info.Type == DarkCloud2ItemInfo.TypeMonicaWeapon || Info.Type == DarkCloud2ItemInfo.TypeMonicaArmband)
            {
                OwnerNumber = ActionCharacter.CharacterMonica;
            }

            ActionPartyMember Owner = GetMember(OwnerNumber);
            string WeaponPath = ArrayWeaponFolder[OwnerNumber] + "/" + Info.FileName;
            if (Owner == null || !File.Exists(BrightSky2Content.WeaponsPath + WeaponPath + Weapon.FileExtension))
            {
                return false;
            }

            for (int W = 0; W < Count; ++W)
            {
                Owner.ListBagWeapon.Add(new OwnedWeapon(new Weapon(BrightSky2Content.WeaponsPath, WeaponPath), false));
            }

            RefreshWeaponCount();
            return true;
        }

        private static void RepairWeapon(OwnedWeapon ActiveWeapon)
        {
            if (ActiveWeapon != null)
            {
                ActiveWeapon.WHP = ActiveWeapon.MaximumWHP;
            }
        }

        /// <summary>
        /// AllWeaponRepair: Cedric gives the ridepod's arms their whole WHP back and fills its energy pack.
        /// </summary>
        public void RepairRidepod()
        {
            ActionPartyMember Ridepod = GetMember(ActionCharacter.CharacterRidepod);
            if (Ridepod == null)
            {
                return;
            }

            RepairWeapon(Ridepod.HeldMainWeapon);
            RepairWeapon(Ridepod.HeldSubWeapon);
            foreach (OwnedWeapon BagWeapon in Ridepod.ListBagWeapon)
            {
                RepairWeapon(BagWeapon);
            }
        }
    }
}
