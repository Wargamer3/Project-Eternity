using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// GetMenuCommandMsg and GetItemCommandMsg for the item board (MENU_SWAP_TYPE_ITEM_BOARD): the commands of an item's group of
    /// ItemCmdMsgTbl, with the menu's rules removing or greying them. The commands of what the mod has no screen for are kept but shown faint.
    /// </summary>
    public static class DarkCloud2ItemCommands
    {
        /// <summary>
        /// Where the thing the commands are for is: in the bag, in an active slot, in the member's hands, or shown with its status.
        /// </summary>
        public enum Places { Bag, Active, Held, Status }

        public const int MessageBase = 5000;

        public const int ThrowAway = 1;
        public const int Equip = 2;
        public const int Status = 3;
        public const int Repair = 4;
        public const int SetActive = 5;
        public const int RemoveActive = 7;
        public const int Spectrumize = 9;
        public const int EquipRidepodPart = 10;
        public const int Examine = 11;
        public const int CheckBadge = 12;
        public const int GiftBoxContents = 13;
        public const int PutInAquarium = 14;
        public const int UseOnMax = 15;
        public const int UseOnMonica = 16;
        public const int UseOnRidepod = 17;
        public const int UseOnMonster = 18;
        public const int UseOnPrimary = 19;
        public const int UseOnSecondary = 20;
        public const int RepairRidepod = 21;
        public const int Recharge = 22;
        public const int BuildUp = 23;
        public const int SetBait = 24;
        public const int SetLure = 25;
        public const int Rename = 26;
        public const int RemoveBait = 27;
        public const int RemoveLure = 28;
        public const int ViewQuests = 29;
        public const int TakeOne = 30;
        public const int EnableVoice = 34;
        public const int DisableVoice = 35;
        public const int UseOnCore = 37;
        public const int InsideScoops = 38;
        public const int Roast = 42;
        public const int EscapeDungeon = 43;
        public const int BreakSeal = 44;
        public const int ViewPassword = 45;
        public const int ViewRod = 46;
        public const int OpenMonsterBook = 47;

        private const int RodGroup = 14;

        /// <summary>
        /// ItemCmdMsgTbl: each group's commands.
        /// </summary>
        private static readonly int[][] ArrayGroup =
        {
            new int[] { 2, 3, 4, 9, 23, 26, 1 }, new int[] { 9, 3, 1 }, new int[] { 10, 9, 26, 1 }, new int[] { 15, 16, 5, 9, 1 }, new int[] { 5, 9, 1 },
            new int[] { 30, 3, 1 }, new int[] { 2, 3, 9, 1 }, new int[] { 3, 26, 34 }, new int[] { 2, 9, 1 }, new int[] { 11 }, new int[] { 12 },
            new int[] { 13, 5, 1 }, new int[] { 14, 45, 42, 9, 26, 1 }, new int[] { 19, 5, 9, 1 }, new int[] { 2, 3, 46, 26, 1 }, new int[] { 25, 9, 1 },
            new int[] { 10, 22, 9, 26, 1 }, new int[] { 20, 5, 9, 1 }, new int[] { 15 }, new int[] { 16 }, new int[] { 15, 16 }, new int[] { 29 },
            new int[] { 10, 3, 4, 9, 26, 1 }, new int[] { 22, 9, 1 }, new int[] { 9, 1 }, new int[] { 37, 9, 1 }, new int[] { 38 }, new int[] { 43, 9, 1 },
            new int[] { 44, 9, 1 }, new int[] { 15, 16, 1 }, new int[] { 47 }, new int[] { 19, 20, 9, 1 }, new int[] { 48 },
        };

        /// <summary>
        /// The commands kept but refused: the mod has no screen for them.
        /// </summary>
        private static readonly int[] ArrayMissingCommand = { 31, 36, 48 };

        private const int ItemMonsterNotes = 0xAC;
        private const int ItemSealScroll = 0xAE;
        private const int ItemHeartThrobCherry = 0x11F;
        private const int ItemEscapePowder = 0x125;
        private const int ItemInsideScoopMemo = 0x163;
        private const int ItemNotebook = 0x182;

        /// <summary>
        /// GetMenuCommandMsg's group of an item type (ITEM_DATA_TYPE) and number.
        /// </summary>
        public static int GetGroup(int Type, int ItemNumber)
        {
            switch (Type)
            {
                case 1:
                case 2:
                case 3:
                case 4:
                    return 0;

                case 5:
                case 6:
                case 7:
                case 8:
                case 9:
                case 10:
                    return 8;

                case DarkCloud2ItemInfo.TypeCrystal:
                case 18:
                case DarkCloud2ItemInfo.TypeMonsterDrop:
                    return 1;

                case DarkCloud2ItemInfo.TypeCoin:
                    return 24;

                case 17:
                    return 5;

                case DarkCloud2ItemInfo.TypeRidepodCore:
                    return 7;

                case 12:
                case 14:
                    return 2;

                case 13:
                    return 22;

                case DarkCloud2ItemInfo.TypeRidepodEnergyPack:
                    return 16;

                case 22:
                    return 3;

                case 29:
                    return 9;

                case 21:
                    return 10;

                case DarkCloud2ItemInfo.TypeGiftBox:
                    return 11;

                case DarkCloud2ItemInfo.TypeFish:
                    return 12;

                case DarkCloud2ItemInfo.TypeLure:
                    return 15;

                case DarkCloud2ItemInfo.TypeBoiled:
                    return 29;
            }

            return GetEtcGroup(ItemNumber);
        }

        private static int GetEtcGroup(int ItemNumber)
        {
            switch (ItemNumber)
            {
                case DarkCloud2ItemTable.ItemMeleeRepair:
                    return 13;

                case DarkCloud2ItemTable.ItemGunRepair:
                case DarkCloud2ItemTable.ItemMagicRepair:
                    return 17;

                case DarkCloud2ItemTable.ItemRidepodFuel:
                    return 23;

                case DarkCloud2ItemTable.ItemFruitOfEden:
                    return 20;

                case DarkCloud2ItemTable.ItemPotatoPie:
                    return 18;

                case DarkCloud2ItemTable.ItemWitchParfait:
                    return 19;

                case ItemNotebook:
                    return 21;

                case ItemHeartThrobCherry:
                case DarkCloud2ItemTable.ItemMellowBanana:
                case DarkCloud2ItemTable.ItemResurrectionPowder:
                    return 3;

                case ItemInsideScoopMemo:
                    return 26;

                case DarkCloud2ItemTable.ItemShieldKit:
                    return 25;

                case ItemEscapePowder:
                    return 27;

                case ItemSealScroll:
                    return 28;

                case ItemMonsterNotes:
                    return 30;

                case DarkCloud2ItemTable.ItemLevelUpPowder:
                    return 31;
            }

            return 4;
        }

        /// <summary>
        /// The commands of a weapon or ridepod part (Info its item, null when the table has none) of Member. A rod may only be equipped where
        /// fishing is allowed, and gives back the bait or the lure it has; the last weapon Max could take in its place is kept. A held weapon is
        /// not equipped, Spectrumized or thrown away, only one of the bag is renamed, with a Name-Change Ticket, and with its status shown a weapon
        /// is only built up; IsBuildUpReady marks that command. A ridepod part the core cannot bear (IsTooHeavy) is faint.
        /// </summary>
        public static List<DarkCloud2ItemCommand> GetWeaponCommands(OwnedWeapon BagWeapon, DarkCloud2ItemInfo Info, ActionPartyMember Member, PartyBag Bag,
            bool IsFishingAllowed, Places Place, bool IsBuildUpReady, bool IsTooHeavy)
        {
            bool IsKept = Info == null || IsLastWeapon(BagWeapon, Member);
            int Group = 0;
            bool IsRod = DarkCloud2FishingRod.IsRod(BagWeapon);
            if (IsRod)
            {
                Group = RodGroup;
            }
            else if (BagWeapon.Definition.RidepodPart == Weapon.RidepodParts.Arm)
            {
                Group = 22;
            }
            else if (BagWeapon.Definition.RidepodPart == Weapon.RidepodParts.Pack)
            {
                Group = 16;
            }
            else if (BagWeapon.Definition.RidepodPart != Weapon.RidepodParts.None)
            {
                Group = 2;
            }

            List<DarkCloud2ItemCommand> ListCommand = new List<DarkCloud2ItemCommand>();
            foreach (int Number in ArrayGroup[Group])
            {
                if (Number == Rename && !CanRename(Bag, Place))
                {
                    continue;
                }

                if ((Group == 16 && Number == Recharge) || (Place == Places.Status && Number != BuildUp))
                {
                    continue;
                }

                if (Place == Places.Held && (Number == Equip || Number == EquipRidepodPart || Number == Spectrumize || Number == ThrowAway))
                {
                    continue;
                }

                if (Number == Spectrumize && (IsKept || (Info.Attribute & DarkCloud2ItemInfo.AttributeSpectrumize) == 0))
                {
                    continue;
                }

                if (Number == BuildUp && BagWeapon.Definition.ListBuildUpWeaponPath.Count == 0)
                {
                    continue;
                }

                if (Number == ThrowAway && (IsKept || (Info.Attribute & DarkCloud2ItemInfo.AttributeTrush) == 0))
                {
                    continue;
                }

                DarkCloud2ItemCommand NewCommand = new DarkCloud2ItemCommand(Number);
                NewCommand.IsMarked = Number == BuildUp && IsBuildUpReady;
                if (Number == Equip && Member.Status.Has(ActionCharacterStatus.Curse | ActionCharacterStatus.Immobile))
                {
                    NewCommand.IsGrey = true;
                }

                if (Number == EquipRidepodPart && IsTooHeavy)
                {
                    NewCommand.IsGrey = true;
                }

                if (Number == Equip && IsRod && !IsFishingAllowed)
                {
                    NewCommand.IsGrey = true;
                }

                if (Number == Repair && (BagWeapon.WHP >= BagWeapon.MaximumWHP || Bag.GetCount(DarkCloud2ItemUse.GetRepairItem(Member, BagWeapon)) <= 0))
                {
                    NewCommand.IsGrey = true;
                }

                if (IsMissing(Number))
                {
                    NewCommand.IsGrey = true;
                }

                ListCommand.Add(NewCommand);
            }

            if (IsRod && Place != Places.Status && !DarkCloud2FishingRod.GetBait(BagWeapon, Bag).IsEmpty)
            {
                ListCommand.Add(GetBaitCommand(BagWeapon));
            }

            return ListCommand;
        }

        /// <summary>
        /// A weapon whose owner is not in the party cannot be equipped.
        /// </summary>
        public static void RemoveEquip(List<DarkCloud2ItemCommand> ListCommand)
        {
            for (int C = ListCommand.Count - 1; C >= 0; --C)
            {
                if (ListCommand[C].Number == Equip || ListCommand[C].Number == EquipRidepodPart)
                {
                    ListCommand.RemoveAt(C);
                }
            }
        }

        /// <summary>
        /// A name is only changed in the bag, with a Name-Change Ticket and no item over.
        /// </summary>
        private static bool CanRename(PartyBag Bag, Places Place)
        {
            return Place == Places.Bag && Bag.GetCount(DarkCloud2ItemTable.ItemNameChangeTicket) > 0 && Bag.GetOverflowCount() == 0;
        }

        /// <summary>
        /// What takes the bait or the lure off a rod.
        /// </summary>
        public static DarkCloud2ItemCommand GetBaitCommand(OwnedWeapon HeldRod)
        {
            if (new DarkCloud2FishingRod(HeldRod).IsLureRod)
            {
                return new DarkCloud2ItemCommand(RemoveLure);
            }

            return new DarkCloud2ItemCommand(RemoveBait);
        }

        /// <summary>
        /// IsDispTrushCommand: Max holds a rod, and the bag has no other weapon for him than this one.
        /// </summary>
        private static bool IsLastWeapon(OwnedWeapon BagWeapon, ActionPartyMember Member)
        {
            if (Member.Character.Number != ActionCharacter.CharacterMax || !DarkCloud2FishingRod.IsRod(Member.HeldMainWeapon)
                || Member.IsSubWeaponFile(BagWeapon.Definition.RelativePath))
            {
                return false;
            }

            foreach (OwnedWeapon OtherWeapon in Member.ListBagWeapon)
            {
                if (OtherWeapon != BagWeapon && !DarkCloud2FishingRod.IsRod(OtherWeapon) && !Member.IsSubWeaponFile(OtherWeapon.Definition.RelativePath))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// GetItemCommandMsg for an item pile on the board of Member's menu: Use on Max and Use on Monica in the character's order (the
        /// Potato Pie and the Witch Parfait keep theirs), each greyed when the item would do nothing to the character; Equip (to the active
        /// slots) removed for the ridepod or the items that do not go there, greyed when no active slot takes it; the hands' uses kept only
        /// for the repair powder of the held weapon (the Level Up Powder greyed on a weapon that cannot rise), the ridepod's arm instead
        /// for the ridepod; Equip kept for clothes when who wears them is in the party, greyed by a curse or a stop; Discard removed for the
        /// items that are no rubbish; Escape dungeon greyed while items are over; a fish's password only once the races of the Finny Frenzy are
        /// known; the ridepod's core shows the ridepod while it is in the party, renames it with a ticket, and turns its Voice Unit on or off.
        /// </summary>
        public static List<DarkCloud2ItemCommand> GetItemCommands(PartyBagSlot Slot, DarkCloud2ItemInfo Info, ActionPartyMember Member, ActionPartyMember Max,
            ActionPartyMember Monica, ActionPartyMember Ridepod, PartyBag Bag, DarkCloud2ItemTable ItemTable, System.Random UseRandom,
            ActionFloorTask FloorTask, bool IsRaceKnown, Places Place)
        {
            List<int> ListNumber = new List<int>(ArrayGroup[GetGroup(Info.Type, Info.ItemNumber)]);
            if (Place == Places.Active)
            {
                ListNumber.Remove(Spectrumize);
                ListNumber.Remove(SetLure);
                if (ListNumber.Contains(SetActive))
                {
                    ListNumber[ListNumber.IndexOf(SetActive)] = RemoveActive;
                }
            }
            int Character = Member.Character.Number;
            bool IsHuman = Info.ItemNumber != DarkCloud2ItemTable.ItemPotatoPie && Info.ItemNumber != DarkCloud2ItemTable.ItemWitchParfait;
            if (Character != ActionCharacter.CharacterRidepod && IsHuman)
            {
                for (int C = 0; C + 1 < ListNumber.Count; ++C)
                {
                    if (ListNumber[C] == UseOnMax || ListNumber[C] == UseOnMonica)
                    {
                        ListNumber[C] = UseOnMax;
                        ListNumber[C + 1] = UseOnMonica;
                        if (Character == ActionCharacter.CharacterMonica)
                        {
                            ListNumber[C] = UseOnMonica;
                            ListNumber[C + 1] = UseOnMax;
                        }

                        break;
                    }
                }
            }

            if ((Info.Attribute & DarkCloud2ItemInfo.AttributeUnique) != 0 && Bag.GetCount(Info.ItemNumber) > 1)
            {
                ListNumber.Add(ThrowAway);
            }

            bool HasBaitRod = false;
            bool HasLureRod = false;
            if (Max != null && DarkCloud2FishingRod.IsRod(Max.HeldMainWeapon))
            {
                HasLureRod = new DarkCloud2FishingRod(Max.HeldMainWeapon).IsLureRod;
                HasBaitRod = !HasLureRod;
            }

            if (HasBaitRod && Place == Places.Bag && (Info.Attribute & DarkCloud2ItemInfo.AttributeBait) != 0)
            {
                ListNumber.Insert(0, SetBait);
            }

            if (!HasLureRod)
            {
                ListNumber.Remove(SetLure);
            }

            List<DarkCloud2ItemCommand> ListCommand = new List<DarkCloud2ItemCommand>();
            for (int C = 0; C < ListNumber.Count; ++C)
            {
                int Number = ListNumber[C];
                if ((Number == Rename && (Info.Type != DarkCloud2ItemInfo.TypeRidepodCore || !CanRename(Bag, Place))) || (Number == ViewPassword && !IsRaceKnown))
                {
                    continue;
                }

                if ((Number == Status && Info.Type == DarkCloud2ItemInfo.TypeRidepodCore && Ridepod == null) || (Number == EnableVoice && !Bag.HasVoiceUnit))
                {
                    continue;
                }

                if (Number == EnableVoice && Bag.IsVoiceOn)
                {
                    Number = DisableVoice;
                }

                DarkCloud2ItemCommand NewCommand = new DarkCloud2ItemCommand(Number);
                if (Number == Equip)
                {
                    ActionPartyMember Wearer = Max;
                    if (CostumePiece.GetOwner(Info.Type) == ActionCharacter.CharacterMonica)
                    {
                        Wearer = Monica;
                    }

                    if (Wearer == null)
                    {
                        continue;
                    }

                    NewCommand.IsGrey = Wearer.Status.Has(ActionCharacterStatus.Curse | ActionCharacterStatus.Immobile);
                }
                else if (Number == UseOnMax || Number == UseOnMonica)
                {
                    ActionPartyMember Target = Max;
                    if (Number == UseOnMonica)
                    {
                        Target = Monica;
                    }

                    if (Target == null)
                    {
                        continue;
                    }

                    int Sound;
                    NewCommand.IsGrey = DarkCloud2ItemUse.Use(Slot, ItemTable, DarkCloud2ItemUse.Targets.Character, Target, null, Max, Monica, false,
                        Bag.AllyNumber, UseRandom, FloorTask, out Sound) == 0;
                    if (Info.ItemNumber == ItemHeartThrobCherry && !Target.Status.Has(ActionCharacterStatus.Stop))
                    {
                        NewCommand.IsGrey = true;
                    }
                }
                else if (Number == SetActive)
                {
                    if (Info.ActiveSet == 0 || Character == ActionCharacter.CharacterRidepod)
                    {
                        continue;
                    }

                    if ((Info.ItemNumber == DarkCloud2ItemTable.ItemGunRepair && Character != ActionCharacter.CharacterMax)
                        || (Info.ItemNumber == DarkCloud2ItemTable.ItemMagicRepair && Character != ActionCharacter.CharacterMonica))
                    {
                        continue;
                    }

                    NewCommand.IsGrey = !HasActiveSpace(Bag, Character, Info);
                }
                else if (Number == RemoveActive)
                {
                    NewCommand.IsGrey = Bag.GetEmptySlot() < 0;
                }
                else if (Number == Spectrumize)
                {
                    if ((Info.Attribute & DarkCloud2ItemInfo.AttributeSpectrumize) == 0)
                    {
                        continue;
                    }

                    NewCommand.IsGrey = Bag.GetEmptySlot() < 0 && Slot.Count > WeaponSynthesis.SpectrumizeLimit;
                }
                else if (Number == UseOnPrimary || Number == UseOnSecondary)
                {
                    if (!SetHandCommand(NewCommand, Info, Member, Ridepod, Bag))
                    {
                        continue;
                    }
                }
                else if (Number == Recharge)
                {
                    NewCommand.IsGrey = Ridepod == null || Ridepod.HP >= Ridepod.MaximumHP || FloorTask.IsHealingSealed();
                }
                else if (Number == ThrowAway)
                {
                    if ((Info.Attribute & DarkCloud2ItemInfo.AttributeTrush) == 0)
                    {
                        continue;
                    }
                }
                else if (Number == PutInAquarium)
                {
                    if (Bag.GetCount(DarkCloud2ItemTable.ItemAquarium) <= 0)
                    {
                        continue;
                    }

                    NewCommand.IsGrey = Bag.Fishing.GetEmptyPlace(DarkCloud2PartyFishing.TankFirst) == null;
                }
                else if (Number == Roast)
                {
                    if (Bag.GetCount(DarkCloud2ItemTable.ItemCookingStove) <= 0)
                    {
                        continue;
                    }
                }
                else if (Number == EscapeDungeon)
                {
                    NewCommand.IsGrey = Bag.GetOverflowCount() > 0;
                }
                else if (Number == BreakSeal)
                {
                    NewCommand.IsGrey = FloorTask.Seals == 0;
                }
                else if (Number == GiftBoxContents)
                {
                    NewCommand.IsGrey = Slot.GiftCount == 0;
                }

                if (IsMissing(Number))
                {
                    NewCommand.IsGrey = true;
                }

                ListCommand.Add(NewCommand);
            }

            return ListCommand;
        }

        /// <summary>
        /// The hands' commands: for Max and Monica the Level Up Powder on either weapon (greyed once it cannot rise), a repair powder only on
        /// the weapon it repairs (greyed when it is whole); for the ridepod only the first, as Use on Arm, greyed when the arm is whole.
        /// False when the command is removed.
        /// </summary>
        private static bool SetHandCommand(DarkCloud2ItemCommand Command, DarkCloud2ItemInfo Info, ActionPartyMember Member, ActionPartyMember Ridepod,
            PartyBag Bag)
        {
            if (Member.Character.Number == ActionCharacter.CharacterRidepod)
            {
                if (Command.Number == UseOnSecondary || Info.ItemNumber == DarkCloud2ItemTable.ItemLevelUpPowder)
                {
                    return false;
                }

                OwnedWeapon Arm = Member.HeldMainWeapon;
                Command.IsGrey = Arm == null || Arm.WHP >= Arm.MaximumWHP || Info.ItemNumber != DarkCloud2ItemTable.ItemMeleeRepair;
                return true;
            }

            OwnedWeapon Held = Member.HeldMainWeapon;
            if (Command.Number == UseOnSecondary)
            {
                Held = Member.HeldSubWeapon;
            }

            if (Info.ItemNumber == DarkCloud2ItemTable.ItemLevelUpPowder)
            {
                Command.IsGrey = Held == null || WeaponGrowth.IsLevelUp(Held);
                return true;
            }

            if (Held == null || DarkCloud2ItemUse.GetRepairItem(Member, Held) != Info.ItemNumber)
            {
                return false;
            }

            Command.IsGrey = Held.WHP >= Held.MaximumWHP;
            return true;
        }

        /// <summary>
        /// SearchActiveItemTableSpace: an active slot of the character that is empty or holds the item with room on its pile.
        /// </summary>
        private static bool HasActiveSpace(PartyBag Bag, int Character, DarkCloud2ItemInfo Info)
        {
            PartyBagSlot[] ArrayActive = Bag.GetActiveItems(Character);
            if (ArrayActive == null)
            {
                return false;
            }

            for (int A = 0; A < ArrayActive.Length; ++A)
            {
                if (ArrayActive[A].IsEmpty || (ArrayActive[A].ItemNumber == Info.ItemNumber && Info.IsStackable && ArrayActive[A].Count < Info.StackCount))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsMissing(int Number)
        {
            for (int M = 0; M < ArrayMissingCommand.Length; ++M)
            {
                if (ArrayMissingCommand[M] == Number)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
