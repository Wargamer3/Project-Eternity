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

        /// <summary>
        /// GetShiledKitLimmit: three more Shield Kits with each core, and the defence each one gives (GetDefenceVol).
        /// </summary>
        private const int FirstCore = 246;
        private const int ShieldKitsPerCore = 3;
        private const int ShieldKitDefense = 4;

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

        /// <summary>
        /// The member whose bag has the weapon, or null when no bag has it.
        /// </summary>
        public ActionPartyMember GetBagOwner(OwnedWeapon BagWeapon)
        {
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                if (Member.ListBagWeapon.Contains(BagWeapon))
                {
                    return Member;
                }
            }

            return null;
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
        /// The item of a weapon, found by its file among the weapons or the ridepod parts: the editor can give a weapon another name.
        /// </summary>
        public DarkCloud2ItemInfo GetWeaponInfo(OwnedWeapon BagWeapon)
        {
            DarkCloud2ItemInfo.UsedTypes UsedType = DarkCloud2ItemInfo.UsedTypes.Weapon;
            if (BagWeapon.Definition.RidepodPart != Weapon.RidepodParts.None)
            {
                UsedType = DarkCloud2ItemInfo.UsedTypes.RidepodPart;
            }

            return ItemTable.FindByWeaponFile(Path.GetFileName(BagWeapon.Definition.RelativePath), UsedType);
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
        /// SetChrEquip: a member takes a weapon of its bag in its hands, unless it already holds one like it; tells whether it did.
        /// </summary>
        public bool EquipWeapon(ActionPartyMember Member, int ItemNumber)
        {
            if (CountWeapon(Member.HeldMainWeapon, ItemNumber) > 0 || CountWeapon(Member.HeldSubWeapon, ItemNumber) > 0)
            {
                return false;
            }

            foreach (OwnedWeapon BagWeapon in Member.ListBagWeapon)
            {
                if (CountWeapon(BagWeapon, ItemNumber) == 0)
                {
                    continue;
                }

                OwnedWeapon OldWeapon = Member.HeldMainWeapon;
                if (Member.IsSubWeaponFile(BagWeapon.Definition.RelativePath))
                {
                    OldWeapon = Member.HeldSubWeapon;
                    Member.HeldSubWeapon = BagWeapon;
                }
                else
                {
                    Member.HeldMainWeapon = BagWeapon;
                }

                Member.ListBagWeapon.Remove(BagWeapon);
                if (OldWeapon != null)
                {
                    Member.ListBagWeapon.Add(OldWeapon);
                }

                return true;
            }

            return false;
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
        /// The capacity of the party's core, 0 without one.
        /// </summary>
        public int GetCapacity()
        {
            int OwnedCore = GetCore();
            if (OwnedCore <= 0)
            {
                return 0;
            }

            return ItemTable.GetInfo(OwnedCore).ArrayValue[0];
        }

        /// <summary>
        /// CheckNowRoboUseCapacity: what the four fitted parts take of it.
        /// </summary>
        public static int GetUsedCapacity(ActionPartyMember Ridepod)
        {
            return GetPartCapacity(Ridepod.HeldBody) + GetPartCapacity(Ridepod.HeldMainWeapon) + GetPartCapacity(Ridepod.HeldLegs)
                + GetPartCapacity(Ridepod.HeldSubWeapon);
        }

        private static int GetPartCapacity(OwnedWeapon FittedPart)
        {
            if (FittedPart == null)
            {
                return 0;
            }

            return FittedPart.Definition.CapacityUse;
        }

        /// <summary>
        /// IsEnableChangeRoboParts: the core can bear the part in the place of the fitted one of its kind.
        /// </summary>
        public bool CanFit(ActionPartyMember Ridepod, Weapon NewPart)
        {
            OwnedWeapon FittedPart = Ridepod.HeldBody;
            switch (NewPart.RidepodPart)
            {
                case Weapon.RidepodParts.Arm:
                    FittedPart = Ridepod.HeldMainWeapon;
                    break;

                case Weapon.RidepodParts.Legs:
                    FittedPart = Ridepod.HeldLegs;
                    break;

                case Weapon.RidepodParts.Pack:
                    FittedPart = Ridepod.HeldSubWeapon;
                    break;
            }

            return GetUsedCapacity(Ridepod) - GetPartCapacity(FittedPart) + NewPart.CapacityUse <= GetCapacity();
        }

        /// <summary>
        /// How many Shield Kits the core takes, and the defence of as many kits.
        /// </summary>
        public int GetShieldLimit()
        {
            return (Math.Max(GetCore() - FirstCore, 0) + 1) * ShieldKitsPerCore;
        }

        public static int GetShieldDefense(int KitCount)
        {
            return KitCount * ShieldKitDefense;
        }

        /// <summary>
        /// CheckRoboShieldKit: one kit of the pile goes on the core. False when the core has no room left.
        /// </summary>
        public bool UseShieldKit(PartyBagSlot Slot)
        {
            if (Bag.ShieldKitsFitted >= GetShieldLimit())
            {
                return false;
            }

            ++Bag.ShieldKitsFitted;
            Slot.Remove(1);
            return true;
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
                    Bag.IsVoiceOn = true;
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

            int OwnerNumber = GetOwnerNumber(Info);
            ActionPartyMember Owner = GetMember(OwnerNumber);
            string WeaponPath = GetWeaponPath(Info);
            if (Owner == null || !File.Exists(BrightSky2Content.WeaponsPath + WeaponPath + Weapon.FileExtension))
            {
                return false;
            }

            // Cedric's scene hands over the parts the ridepod is made of.
            if (OwnerNumber == ActionCharacter.CharacterRidepod && !StoryEvents.HasPartyMember(OwnerNumber) && IsRidepodPiece(Owner, ItemNumber))
            {
                return true;
            }

            for (int W = 0; W < Count; ++W)
            {
                Owner.ListBagWeapon.Add(new OwnedWeapon(new Weapon(BrightSky2Content.WeaponsPath, WeaponPath), false));
            }

            RefreshWeaponCount();
            return true;
        }

        /// <summary>
        /// Whose bag a weapon or a part of the ridepod goes in.
        /// </summary>
        private static int GetOwnerNumber(DarkCloud2ItemInfo Info)
        {
            if (Info.UsedType == DarkCloud2ItemInfo.UsedTypes.RidepodPart)
            {
                return ActionCharacter.CharacterRidepod;
            }

            if (Info.Type == DarkCloud2ItemInfo.TypeMonicaWeapon || Info.Type == DarkCloud2ItemInfo.TypeMonicaArmband)
            {
                return ActionCharacter.CharacterMonica;
            }

            return ActionCharacter.CharacterMax;
        }

        private string GetWeaponPath(DarkCloud2ItemInfo Info)
        {
            return ArrayWeaponFolder[GetOwnerNumber(Info)] + "/" + BrightSky2Content.GetWeaponFileName(Info);
        }

        /// <summary>
        /// The name board's end for a weapon or a part of Member's bag. A weapon, rods aside, given the exact name of another becomes that one as
        /// it is found, which can be a weapon of the other character; none becomes a rod: the name is then refused. Tells whether it was taken.
        /// </summary>
        public bool RenameWeapon(ActionPartyMember Member, OwnedWeapon NamedWeapon, string NewName)
        {
            DarkCloud2ItemInfo OtherInfo = null;
            if (NamedWeapon.Definition.RidepodPart == Weapon.RidepodParts.None && !DarkCloud2FishingRod.IsRod(NamedWeapon))
            {
                OtherInfo = ItemTable.FindByName(NewName, DarkCloud2ItemInfo.UsedTypes.Weapon);
            }

            if (OtherInfo != null && (OtherInfo.ItemNumber == DarkCloud2ItemTable.ItemFishingRod || OtherInfo.ItemNumber == DarkCloud2ItemTable.ItemLureRod))
            {
                return false;
            }

            Bag.RemoveItem(DarkCloud2ItemTable.ItemNameChangeTicket, 1);
            if (OtherInfo == null || NewName == NamedWeapon.Definition.Name)
            {
                NamedWeapon.GivenName = NewName;
                return true;
            }

            OwnedWeapon OtherWeapon = new OwnedWeapon(new Weapon(BrightSky2Content.WeaponsPath, GetWeaponPath(OtherInfo)), false);
            OtherWeapon.GivenName = NewName;
            int Place = Member.ListBagWeapon.IndexOf(NamedWeapon);
            ActionPartyMember Owner = GetMember(GetOwnerNumber(OtherInfo));
            if (Owner == Member)
            {
                Member.ListBagWeapon[Place] = OtherWeapon;
            }
            else
            {
                Member.ListBagWeapon.RemoveAt(Place);
                Owner.ListBagWeapon.Add(OtherWeapon);
            }

            RefreshWeaponCount();
            return true;
        }

        private bool IsRidepodPiece(ActionPartyMember Ridepod, int ItemNumber)
        {
            return CountWeapon(Ridepod.HeldMainWeapon, ItemNumber) + CountWeapon(Ridepod.HeldSubWeapon, ItemNumber) + CountWeapon(Ridepod.HeldLegs, ItemNumber)
                + CountWeapon(Ridepod.HeldBody, ItemNumber) > 0;
        }

        /// <summary>
        /// The bags lose an item: a weapon of a member's bag, or what the party's holds.
        /// </summary>
        public void TakeItem(int ItemNumber, int Count)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            if (Info.UsedType != DarkCloud2ItemInfo.UsedTypes.Weapon && Info.UsedType != DarkCloud2ItemInfo.UsedTypes.RidepodPart)
            {
                Bag.RemoveItem(ItemNumber, Count);
                return;
            }

            int Left = Count;
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                for (int W = Member.ListBagWeapon.Count - 1; W >= 0 && Left > 0; --W)
                {
                    if (CountWeapon(Member.ListBagWeapon[W], ItemNumber) > 0)
                    {
                        Member.ListBagWeapon.RemoveAt(W);
                        --Left;
                    }
                }
            }

            RefreshWeaponCount();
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
