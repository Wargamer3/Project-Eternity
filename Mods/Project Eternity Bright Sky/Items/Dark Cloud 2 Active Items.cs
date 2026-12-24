using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The active items of the character on the floor (DngStatus.active_item and CActionChara::UsedItemAction): the slot under the cursor of
    /// the status board is used when the action script asks (_SET_ITEM_USED, the square button), on the character itself or, for the repair
    /// powders, on the weapon they fit. A thrown item (the bombs, the stones, the fruits, the Gift Capsule) is put in the character's hand
    /// (EntryThrowItem): the 手投げ爆弾 effect carries the item's model (ItemBaseData, by ThrowItemTable) and flies once it is thrown.
    /// </summary>
    public class DarkCloud2ActiveItems
    {
        /// <summary>
        /// UsedItemAction's results (ACTION_ITEM): nothing used, used on the character, put in its hands to throw, no slot chosen.
        /// </summary>
        public const int ResultNone = 0;
        public const int ResultUsed = 1;
        public const int ResultThrow = 2;
        public const int ResultEmpty = 3;

        /// <summary>
        /// The cursor's place when no slot is chosen.
        /// </summary>
        public const int EmptyCursor = 3;

        /// <summary>
        /// EntryThrowItem's ThrowItemTable: the thrown items in the order of ItemBaseData's models (dungeon_main's item_file of item01b.chr);
        /// an item not in it takes the first model.
        /// </summary>
        public static readonly int[] ArrayThrowItem = { 0x114, 0x118, 0x119, 0x11A, 0x11B, 0x11C, 0x11D, 0x11E, 0x11F, 0x120, 0x121, 0x122, 0x123, 0x124,
            0x130, 0x186, 0x187, 0x133 };
        public static readonly string[] ArrayThrowModelName = { "seisui", "bom", "isi", "maseki_hi", "maseki_rei", "maseki_rai", "maseki_kaze",
            "maseki_sei", "tokimeki", "isi_berry", "neba_momo", "bom_nattu", "dokuring", "m_banana", "gift_cp", "bom_kai", "f_bom", "denkou" };

        /// <summary>
        /// The models of ArrayThrowModelName, loaded by the screen; null where one is missing.
        /// </summary>
        public readonly CharacterModel[] ArrayThrowModel;

        public readonly PartyBag Bag;
        public readonly DarkCloud2ItemTable ItemTable;
        public readonly Random UseRandom;

        /// <summary>
        /// The floor's task, set by the screen: healing counts against it.
        /// </summary>
        public ActionFloorTask FloorTask;
        public ActionPartyMember Member;
        public ActionPartyMember Max;
        public ActionPartyMember Monica;
        public ActionSounds Sounds;
        public string SystemBank;

        /// <summary>
        /// The floor's battle sound bank, for the sound of a condition an item brings.
        /// </summary>
        public string BattleBank;
        public int Cursor;

        /// <summary>
        /// Set by the last use of an item eaten or drunk: the glow to show on the character (0 the blue of food, 1 the yellow of the Stamina
        /// Drink), -1 for none.
        /// </summary>
        public int GlowKind;

        public DarkCloud2ActiveItems(PartyBag Bag, DarkCloud2ItemTable ItemTable)
        {
            this.Bag = Bag;
            this.ItemTable = ItemTable;
            UseRandom = new Random();
            Member = null;
            Max = null;
            Monica = null;
            Sounds = null;
            SystemBank = string.Empty;
            BattleBank = string.Empty;
            Cursor = 0;
            GlowKind = -1;
            ArrayThrowModel = new CharacterModel[ArrayThrowModelName.Length];
        }

        /// <summary>
        /// The model a thrown item flies as.
        /// </summary>
        public CharacterModel GetThrowModel(int ItemNumber)
        {
            int Index = Array.IndexOf(ArrayThrowItem, ItemNumber);
            if (Index < 0)
            {
                Index = 0;
            }

            return ArrayThrowModel[Index];
        }

        /// <summary>
        /// The slot under the cursor, or null for a character without active items or no slot chosen.
        /// </summary>
        public PartyBagSlot GetSlot()
        {
            if (Member == null || Cursor < 0 || Cursor >= PartyBag.ActiveItemCount)
            {
                return null;
            }

            PartyBagSlot[] ArrayActive = Bag.GetActiveItems(Member.Character.Number);
            if (ArrayActive == null)
            {
                return null;
            }

            return ArrayActive[Cursor];
        }

        /// <summary>
        /// CActionChara's cursor keys while standing: the next or the previous slot, round the three.
        /// </summary>
        public void MoveCursor(int Step)
        {
            Cursor = (Cursor + Step + PartyBag.ActiveItemCount) % PartyBag.ActiveItemCount;
        }

        /// <summary>
        /// UsedItemAction for the character on the floor, whose life is CurrentHP: an item used on the character, or a repair powder on the
        /// weapon it fits (UseActiveItem), returns ResultUsed whether or not it did anything; a thrown item ResultThrow (the character then
        /// puts it in its hand); an empty slot ResultNone.
        /// The character's life after the use is put back into CurrentHP.
        /// </summary>
        public int Use(ref int CurrentHP)
        {
            GlowKind = -1;
            if (Cursor == EmptyCursor)
            {
                return ResultEmpty;
            }

            PartyBagSlot Slot = GetSlot();
            if (Slot == null || Slot.IsEmpty)
            {
                return ResultNone;
            }

            DarkCloud2ItemInfo Info = ItemTable.GetInfo(Slot.ItemNumber);
            if (Info == null || !Info.HasUse)
            {
                return ResultNone;
            }

            if ((Info.ActionFlags & (DarkCloud2ItemInfo.ActionThrow | DarkCloud2ItemInfo.ActionThrowOther)) != 0)
            {
                return ResultThrow;
            }

            if ((Info.ActionFlags & (DarkCloud2ItemInfo.ActionUse | DarkCloud2ItemInfo.ActionDrinkWater | DarkCloud2ItemInfo.ActionEat)) == 0)
            {
                return ResultNone;
            }

            int ItemNumber = Slot.ItemNumber;
            DarkCloud2ItemUse.Targets Target = DarkCloud2ItemUse.Targets.Character;
            OwnedWeapon TargetWeapon = null;
            if (ItemNumber == DarkCloud2ItemTable.ItemMeleeRepair)
            {
                Target = DarkCloud2ItemUse.Targets.Weapon;
                TargetWeapon = Member.HeldMainWeapon;
            }

            if (ItemNumber == DarkCloud2ItemTable.ItemGunRepair || ItemNumber == DarkCloud2ItemTable.ItemMagicRepair)
            {
                Target = DarkCloud2ItemUse.Targets.Weapon;
                TargetWeapon = Member.HeldSubWeapon;
            }

            Member.HP = CurrentHP;
            int Sound;
            int Used = DarkCloud2ItemUse.Use(Slot, ItemTable, Target, Member, TargetWeapon, Max, Monica, true, Bag.AllyNumber, UseRandom, FloorTask, out Sound);
            CurrentHP = Member.HP;
            if (Used == 0)
            {
                return ResultUsed;
            }

            if (Sound >= 0 && Sounds != null)
            {
                Sounds.Play(SystemBank, Sound);
            }
            else if (Sound == DarkCloud2ItemUse.SoundStatusRequest && Sounds != null)
            {
                Sounds.Play(BattleBank, DarkCloud2ItemUse.SoundStatusBattle);
            }

            if ((Info.ActionFlags & (DarkCloud2ItemInfo.ActionDrinkWater | DarkCloud2ItemInfo.ActionEat)) != 0)
            {
                GlowKind = 0;
                if (ItemNumber == DarkCloud2ItemTable.ItemStaminaDrink)
                {
                    GlowKind = 1;
                }
            }

            return ResultUsed;
        }

        /// <summary>
        /// CheckAmuletAvoid: whether the character holds the amulet in an active slot, which then wards the condition off; one time in three
        /// the amulet is used up.
        /// </summary>
        public bool CheckAmuletAvoid(int ItemNumber)
        {
            PartyBagSlot Slot = GetHeldSlot(ItemNumber);
            if (Slot == null)
            {
                return false;
            }

            if (UseRandom.Next(100) % 3 == 0)
            {
                Slot.Remove(1);
            }

            return true;
        }

        /// <summary>
        /// CheckEquipSetItem: whether the character holds the item in an active slot, which is then used up.
        /// </summary>
        public bool CheckEquipSetItem(int ItemNumber)
        {
            PartyBagSlot Slot = GetHeldSlot(ItemNumber);
            if (Slot == null)
            {
                return false;
            }

            Slot.Remove(1);
            return true;
        }

        private PartyBagSlot GetHeldSlot(int ItemNumber)
        {
            if (Member == null)
            {
                return null;
            }

            PartyBagSlot[] ArrayActive = Bag.GetActiveItems(Member.Character.Number);
            if (ArrayActive == null)
            {
                return null;
            }

            for (int S = 0; S < ArrayActive.Length; ++S)
            {
                if (ArrayActive[S].ItemNumber == ItemNumber && !ArrayActive[S].IsEmpty)
                {
                    return ArrayActive[S];
                }
            }

            return null;
        }
    }
}
