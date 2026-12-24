using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The party's belongings as CUserDataManager keeps them, from floor to floor: the money, the item board (0x8A cells, each a pile of one
    /// item up to its stack_num), the three active items of Max and of Monica, the monster transformation badges (CMonsterBox) and the ally
    /// (now_npc, 0 for none). The weapons stay in each member's own bag but each takes a cell of the board (WeaponCount of them), as they
    /// share used_data in the game. After the board come the 12 cells for the items over (GetItemBoardOverNum), which GetItem fills when the
    /// board is full and which must be emptied before the menu closes or the party leaves the floor.
    /// </summary>
    public class PartyBag
    {
        /// <summary>
        /// CUserDataManager::AddMoney's limit.
        /// </summary>
        public const int MoneyLimit = 999999;
        public const int MedalLimit = 999;

        /// <summary>
        /// GetItemBoardMaxNum(ITEM_BOARD_MAIN) before the board is expanded.
        /// </summary>
        public const int BoardSize = 0x8A;

        /// <summary>
        /// GetItemBoardOverNum before the board is expanded: the cells after the board for the items over.
        /// </summary>
        public const int OverflowSize = 12;

        /// <summary>
        /// The characters with active items (Max, Monica) and their slots.
        /// </summary>
        public const int ActiveCharacterCount = 2;
        public const int ActiveItemCount = 3;

        /// <summary>
        /// The townspeople's abilities in the dungeon (GetNowNPC): 2 drops the third item every time, 3 hits the user_mons_id 4 monsters 1.2
        /// times harder, 9 shows the floor's rooms and makes the gate key's carrier blink on the mini map, 10 gives back 5% of the life every
        /// 150 ticks for 2 of its points, 17 brings 30% more money, 19 hits the user_mons_id 9 monsters 1.2 times harder.
        /// </summary>
        public const int AllyThirdDrop = 2;
        public const int AllyFirstHunter = 3;
        public const int AllyGateKeySeeker = 9;
        public const int AllyHealer = 10;
        public const int AllyMoney = 17;
        public const int AllySecondHunter = 19;

        /// <summary>
        /// CMonsterBox's 64 records (GetMonsterBajjiData takes 1 to 63); CheckQuickChange counts the first 10. Badges 11 and 12 are kept for
        /// RefreshParamater: the 11th raises the form's attack and defence by a quarter, the 12th halves its WHP drain.
        /// </summary>
        public const int BadgeCount = 63;
        public const int QuickChangeBadgeCount = 10;
        public const int BadgeStrongerForm = 11;
        public const int BadgeSlowerDrain = 12;

        public readonly PartyBagSlot[] ArraySlot;
        public readonly PartyBagSlot[][] ArrayActiveItem;
        public readonly DarkCloud2PartyFishing Fishing;
        /// <summary>
        /// CMonsterBox's badges, by number less 1 (GetMonsterBajjiData takes 1 to 63).
        /// </summary>
        public readonly MonsterBadge[] ArrayBadge;

        /// <summary>
        /// CUserDataManager::monster_id: the form Monica takes, -1 before the first.
        /// </summary>
        public int MonsterFormNumber;
        public int Money;

        /// <summary>
        /// yarikomi_medal: the medals the floors' tasks gave, shown as the Medal Holder's count.
        /// </summary>
        public int Medals;

        /// <summary>
        /// now_npc: the townsperson with the party (0 for none) and the ability points it has left (PARTY_CHARA_INFO.point).
        /// </summary>
        public int AllyNumber;
        public int AllyPoints;

        /// <summary>
        /// The board cells the party's weapons in the bags take.
        /// </summary>
        public int WeaponCount;

        /// <summary>
        /// special_item_bought: how many Shield Kits Cedric sold, each making the next one dearer; and whether the ridepod has its voice (CheckVoiceUnit).
        /// </summary>
        public int ShieldKitsBought;
        public bool HasVoiceUnit;

        /// <summary>
        /// robo_data: the Shield Kits put on the core, whether the voice is on (voice_flag) and the ridepod's name.
        /// </summary>
        public int ShieldKitsFitted;
        public bool IsVoiceOn;
        public string RidepodName;

        /// <summary>
        /// The hats, clothes and shoes the bag has ever had (costume_bit), which a new game can start with once the seventh chapter was finished.
        /// </summary>
        public readonly List<int> ListFoundClothes;
        public const string DefaultRidepodName = "Ridepod";

        /// <summary>
        /// The Map and the Magic Crystal are not kept: picking them up shows the floor's rooms or symbols (battle_area.minimap_reveal).
        /// </summary>
        public bool IsMapRevealed;
        public bool IsSymbolRevealed;

        private readonly Random FishRandom;

        public PartyBag()
        {
            FishRandom = new Random();
            ArraySlot = new PartyBagSlot[BoardSize + OverflowSize];
            for (int S = 0; S < ArraySlot.Length; ++S)
            {
                ArraySlot[S] = new PartyBagSlot();
            }

            ArrayActiveItem = new PartyBagSlot[ActiveCharacterCount][];
            for (int C = 0; C < ActiveCharacterCount; ++C)
            {
                ArrayActiveItem[C] = new PartyBagSlot[ActiveItemCount];
                for (int S = 0; S < ActiveItemCount; ++S)
                {
                    ArrayActiveItem[C][S] = new PartyBagSlot();
                }
            }

            Fishing = new DarkCloud2PartyFishing();
            ArrayBadge = new MonsterBadge[BadgeCount];
            for (int B = 0; B < BadgeCount; ++B)
            {
                ArrayBadge[B] = new MonsterBadge(B + 1);
            }

            MonsterFormNumber = -1;
            Money = 0;
            Medals = 0;
            AllyNumber = 0;
            AllyPoints = 0;
            WeaponCount = 0;
            ShieldKitsBought = 0;
            HasVoiceUnit = false;
            ShieldKitsFitted = 0;
            IsVoiceOn = false;
            RidepodName = DefaultRidepodName;
            ListFoundClothes = new List<int>();
            IsMapRevealed = false;
            IsSymbolRevealed = false;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Money);
            BW.Write(Medals);
            BW.Write(AllyNumber);
            BW.Write(AllyPoints);
            BW.Write(MonsterFormNumber);
            BW.Write(ShieldKitsBought);
            BW.Write(HasVoiceUnit);
            BW.Write(ShieldKitsFitted);
            BW.Write(IsVoiceOn);
            BW.Write(RidepodName);
            BrightSky2SaveData.WriteNumbers(BW, ListFoundClothes);
            foreach (PartyBagSlot ActiveSlot in ArraySlot)
            {
                ActiveSlot.Save(BW);
            }

            foreach (PartyBagSlot[] ArrayCharacterItem in ArrayActiveItem)
            {
                foreach (PartyBagSlot ActiveSlot in ArrayCharacterItem)
                {
                    ActiveSlot.Save(BW);
                }
            }

            foreach (MonsterBadge ActiveBadge in ArrayBadge)
            {
                ActiveBadge.Save(BW);
            }

            Fishing.Save(BW);
        }

        public void Load(BinaryReader BR)
        {
            Money = BR.ReadInt32();
            Medals = BR.ReadInt32();
            AllyNumber = BR.ReadInt32();
            AllyPoints = BR.ReadInt32();
            MonsterFormNumber = BR.ReadInt32();
            ShieldKitsBought = BR.ReadInt32();
            HasVoiceUnit = BR.ReadBoolean();
            ShieldKitsFitted = BR.ReadInt32();
            IsVoiceOn = BR.ReadBoolean();
            RidepodName = BR.ReadString();
            BrightSky2SaveData.ReadNumbers(BR, ListFoundClothes);
            foreach (PartyBagSlot ActiveSlot in ArraySlot)
            {
                ActiveSlot.Load(BR);
            }

            foreach (PartyBagSlot[] ArrayCharacterItem in ArrayActiveItem)
            {
                foreach (PartyBagSlot ActiveSlot in ArrayCharacterItem)
                {
                    ActiveSlot.Load(BR);
                }
            }

            foreach (MonsterBadge ActiveBadge in ArrayBadge)
            {
                ActiveBadge.Load(BR);
            }

            Fishing.Load(BR);
        }

        /// <summary>
        /// CUserDataManager::AddMoney: kept between 0 and 999999.
        /// </summary>
        public void AddMoney(int Amount)
        {
            Money = Math.Min(Math.Max(Money + Amount, 0), MoneyLimit);
        }

        /// <summary>
        /// CUserDataManager::AddYarikomiMedal.
        /// </summary>
        public void AddMedal(int Amount)
        {
            Medals = Math.Min(Math.Max(Medals + Amount, 0), MedalLimit);
        }

        /// <summary>
        /// The active item slots of a character, or null for the ones that have none (the ridepod, the monster).
        /// </summary>
        public PartyBagSlot[] GetActiveItems(int CharacterNumber)
        {
            if (CharacterNumber >= 0 && CharacterNumber < ActiveCharacterCount)
            {
                return ArrayActiveItem[CharacterNumber];
            }

            return null;
        }

        /// <summary>
        /// GetNumSameItem: how many of the item the board, the cells over and the active slots hold.
        /// </summary>
        public int GetCount(int ItemNumber)
        {
            int Total = 0;
            for (int S = 0; S < ArraySlot.Length; ++S)
            {
                if (ArraySlot[S].ItemNumber == ItemNumber)
                {
                    Total += ArraySlot[S].Count;
                }
            }

            for (int C = 0; C < ActiveCharacterCount; ++C)
            {
                for (int S = 0; S < ActiveItemCount; ++S)
                {
                    if (ArrayActiveItem[C][S].ItemNumber == ItemNumber)
                    {
                        Total += ArrayActiveItem[C][S].Count;
                    }
                }
            }

            return Total;
        }

        /// <summary>
        /// CUserDataManager::DeleteItem: takes some of an item from the board, the cells over, then the active slots.
        /// </summary>
        public void RemoveItem(int ItemNumber, int Count)
        {
            int Left = Count;
            for (int S = 0; S < ArraySlot.Length; ++S)
            {
                Left -= RemoveFromSlot(ArraySlot[S], ItemNumber, Left);
            }

            for (int C = 0; C < ActiveCharacterCount; ++C)
            {
                for (int S = 0; S < ActiveItemCount; ++S)
                {
                    Left -= RemoveFromSlot(ArrayActiveItem[C][S], ItemNumber, Left);
                }
            }
        }

        private static int RemoveFromSlot(PartyBagSlot ActiveSlot, int ItemNumber, int Count)
        {
            if (ActiveSlot.ItemNumber != ItemNumber || Count <= 0)
            {
                return 0;
            }

            int Removed = Math.Min(Count, ActiveSlot.Count);
            ActiveSlot.Remove(Removed);
            return Removed;
        }

        /// <summary>
        /// LeaveMonicaItemCheck: a character who leaves puts the items of the quick-use slots back on the board, onto a pile of the same item or
        /// into an empty cell; without one the item stays in its slot.
        /// </summary>
        public void ReturnActiveItems(int CharacterNumber, DarkCloud2ItemTable ItemTable)
        {
            foreach (PartyBagSlot ActiveSlot in ArrayActiveItem[CharacterNumber])
            {
                if (ActiveSlot.IsEmpty)
                {
                    continue;
                }

                PartyBagSlot Target = null;
                for (int S = 0; S < BoardSize && Target == null; ++S)
                {
                    if (ArraySlot[S].ItemNumber == ActiveSlot.ItemNumber && ItemTable.GetInfo(ActiveSlot.ItemNumber).IsStackable)
                    {
                        Target = ArraySlot[S];
                    }
                }

                int Empty = GetEmptySlot();
                if (Target == null && Empty >= 0)
                {
                    Target = ArraySlot[Empty];
                    Target.ItemNumber = ActiveSlot.ItemNumber;
                    Target.Count = 0;
                }

                if (Target != null)
                {
                    Target.Count += ActiveSlot.Count;
                    ActiveSlot.Remove(ActiveSlot.Count);
                }
            }
        }

        /// <summary>
        /// The cells of the board that hold something, the weapons' cells with them.
        /// </summary>
        public int GetUsedSlotCount()
        {
            int Used = WeaponCount;
            for (int S = 0; S < BoardSize; ++S)
            {
                if (!ArraySlot[S].IsEmpty)
                {
                    ++Used;
                }
            }

            return Used;
        }

        /// <summary>
        /// SearchSpaceUsedData: the first empty cell, -1 when the board is full (its items and the weapons fill it).
        /// </summary>
        public int GetEmptySlot()
        {
            if (GetUsedSlotCount() >= BoardSize)
            {
                return -1;
            }

            for (int S = 0; S < BoardSize; ++S)
            {
                if (ArraySlot[S].IsEmpty)
                {
                    return S;
                }
            }

            return -1;
        }

        /// <summary>
        /// CheckGetItemLimmitOver: how many of Count the party can take, under the item's max_num and, for the items that pile up, the room its
        /// piles and the empty cells leave; anything else needs an empty cell. The Map and the Magic Crystal always fit.
        /// </summary>
        public int GetRoom(int ItemNumber, int Count, DarkCloud2ItemTable ItemTable)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            if (Info == null)
            {
                return 0;
            }

            int Held = GetCount(ItemNumber);
            int Take = Math.Min(Count, Info.Maximum - Held);
            if (ItemNumber == DarkCloud2ItemTable.ItemMagicCrystal || ItemNumber == DarkCloud2ItemTable.ItemMap)
            {
                return Count;
            }

            DarkCloud2ItemInfo.UsedTypes UsedType = Info.UsedType;
            bool IsPiled = UsedType == DarkCloud2ItemInfo.UsedTypes.Item || (UsedType == DarkCloud2ItemInfo.UsedTypes.Attachment
                && ItemNumber != DarkCloud2ItemTable.ItemSpectol && ItemNumber != DarkCloud2ItemTable.ItemMonsterDrop);
            if (IsPiled)
            {
                int BagRoom = Math.Min(GetStackingRoom(Info), Info.Maximum);
                Take = Math.Min(Take, BagRoom);
                if (Info.Maximum < Take + Held)
                {
                    Take = 0;
                }
            }
            else if (GetEmptySlot() < 0)
            {
                Take = 0;
            }

            return Take;
        }

        /// <summary>
        /// How many of the item the empty cells and its own piles on the board can take.
        /// </summary>
        public int GetStackingRoom(DarkCloud2ItemInfo Info)
        {
            int BagRoom = Math.Max(0, BoardSize - GetUsedSlotCount()) * Info.StackCount;
            for (int S = 0; S < BoardSize; ++S)
            {
                if (!ArraySlot[S].IsEmpty && ArraySlot[S].ItemNumber == Info.ItemNumber)
                {
                    BagRoom += GetStackRoom(ArraySlot[S], Info);
                }
            }

            return BagRoom;
        }

        /// <summary>
        /// CGameDataUsed::CheckStackRemain.
        /// </summary>
        private static int GetStackRoom(PartyBagSlot Slot, DarkCloud2ItemInfo Info)
        {
            if (!Info.IsStackable)
            {
                return 0;
            }

            return Info.StackCount - Slot.Count;
        }

        /// <summary>
        /// CUserDataManager::GetItem and GetItemNotOver: one at a time onto a pile of the item with room, else into the first empty cell,
        /// until the item's max_num; what does not fit goes to the cells over (GetOverItem), unless the item is unique and held enough. The
        /// Map and the Magic Crystal are not kept but show the floor. Returns how many fitted on the board.
        /// </summary>
        public int GetItem(int ItemNumber, int Count, DarkCloud2ItemTable ItemTable)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            if (Info == null)
            {
                return 0;
            }

            if (CostumePiece.IsWorn(Info.Type) && !ListFoundClothes.Contains(ItemNumber))
            {
                ListFoundClothes.Add(ItemNumber);
            }

            if (ItemNumber == DarkCloud2ItemTable.ItemMap)
            {
                IsMapRevealed = true;
                return 1;
            }

            if (ItemNumber == DarkCloud2ItemTable.ItemMagicCrystal)
            {
                IsSymbolRevealed = true;
                return 1;
            }

            if (ItemNumber == DarkCloud2ItemTable.ItemBadgeBox)
            {
                foreach (MonsterBadge ActiveBadge in ArrayBadge)
                {
                    ActiveBadge.Reset();
                }

                MonsterFormNumber = -1;
            }

            int Owned = GetCount(ItemNumber);
            int Added = 0;
            if (Owned >= Info.Maximum)
            {
                return 0;
            }

            for (int N = 0; N < Count; ++N)
            {
                PartyBagSlot Target = null;
                for (int S = 0; S < BoardSize && Target == null; ++S)
                {
                    if (ArraySlot[S].ItemNumber == ItemNumber && GetStackRoom(ArraySlot[S], Info) > 0)
                    {
                        Target = ArraySlot[S];
                    }
                }

                if (Target == null)
                {
                    int Empty = GetEmptySlot();
                    if (Empty >= 0)
                    {
                        Target = ArraySlot[Empty];
                        Target.ItemNumber = ItemNumber;
                        Target.Count = 0;
                        CreateFish(Target, Info);
                    }
                }

                if (Target == null)
                {
                    break;
                }

                ++Target.Count;
                ++Owned;
                ++Added;
                if (Owned >= Info.Maximum)
                {
                    break;
                }
            }

            if ((Info.Attribute & DarkCloud2ItemInfo.AttributeUnique) != 0 && GetCount(ItemNumber) >= Info.Maximum)
            {
                return Added;
            }

            GetOverItem(ItemNumber, Count - Added, Info);
            return Added;
        }

        /// <summary>
        /// CopyDataFish: a fish got as an item is one of its kind.
        /// </summary>
        private void CreateFish(PartyBagSlot Slot, DarkCloud2ItemInfo Info)
        {
            if (Info.Type == DarkCloud2ItemInfo.TypeFish)
            {
                Slot.Fish.Create(DarkCloud2FishTable.GetKindOfItem(Slot.ItemNumber), FishRandom);
            }
        }

        /// <summary>
        /// CUserDataManager::GetOverItem: one at a time onto a pile of the item with room among the cells over, else into the first empty one.
        /// </summary>
        private void GetOverItem(int ItemNumber, int Count, DarkCloud2ItemInfo Info)
        {
            for (int N = 0; N < Count; ++N)
            {
                PartyBagSlot Target = null;
                for (int S = BoardSize; S < ArraySlot.Length && Target == null; ++S)
                {
                    if (ArraySlot[S].ItemNumber == ItemNumber && GetStackRoom(ArraySlot[S], Info) > 0)
                    {
                        Target = ArraySlot[S];
                    }

                    if (ArraySlot[S].IsEmpty && Target == null)
                    {
                        Target = ArraySlot[S];
                        Target.ItemNumber = ItemNumber;
                        Target.Count = 0;
                        CreateFish(Target, Info);
                    }
                }

                if (Target == null)
                {
                    return;
                }

                ++Target.Count;
            }
        }

        /// <summary>
        /// GetFishInAquarium: a caught fish into the first empty cell, else into the aquarium the party has, else among the items over. True when it
        /// went over or was lost.
        /// </summary>
        public bool StoreFish(int ItemNumber, DarkCloud2Fish NewFish)
        {
            PartyBagSlot Place = null;
            int Empty = GetEmptySlot();
            if (Empty >= 0)
            {
                Place = ArraySlot[Empty];
            }
            else if (GetCount(DarkCloud2ItemTable.ItemAquarium) > 0)
            {
                Place = Fishing.GetEmptyPlace(DarkCloud2PartyFishing.TankFirst);
            }

            bool IsOver = Place == null;
            for (int S = BoardSize; S < ArraySlot.Length && Place == null; ++S)
            {
                if (ArraySlot[S].IsEmpty)
                {
                    Place = ArraySlot[S];
                }
            }

            if (Place != null)
            {
                Place.Clear();
                Place.ItemNumber = ItemNumber;
                Place.Count = 1;
                Place.Fish.Copy(NewFish);
            }

            return IsOver;
        }

        /// <summary>
        /// GetNumStackOverBoard: the cells over that hold something.
        /// </summary>
        public int GetOverflowCount()
        {
            int Used = 0;
            for (int S = BoardSize; S < ArraySlot.Length; ++S)
            {
                if (!ArraySlot[S].IsEmpty)
                {
                    ++Used;
                }
            }

            return Used;
        }

        /// <summary>
        /// The menu's moves of the items over onto the board: each pile of the cells over onto the board's piles of its item with room, then
        /// into its empty cells while there are some.
        /// </summary>
        public void PackOverflow(DarkCloud2ItemTable ItemTable)
        {
            for (int S = BoardSize; S < ArraySlot.Length; ++S)
            {
                PartyBagSlot Over = ArraySlot[S];
                if (Over.IsEmpty)
                {
                    continue;
                }

                DarkCloud2ItemInfo Info = ItemTable.GetInfo(Over.ItemNumber);
                for (int B = 0; B < BoardSize && Info != null && !Over.IsEmpty; ++B)
                {
                    if (ArraySlot[B].ItemNumber == Over.ItemNumber && !ArraySlot[B].IsEmpty && Over.GiftCount == 0)
                    {
                        int Moved = Math.Min(Over.Count, GetStackRoom(ArraySlot[B], Info));
                        ArraySlot[B].Count += Moved;
                        Over.Remove(Moved);
                    }
                }

                int Empty = GetEmptySlot();
                if (!Over.IsEmpty && Empty >= 0)
                {
                    ArraySlot[Empty].Swap(Over);
                }
            }
        }

        /// <summary>
        /// Moves the pile of a cell into a character's active slot (MenuItemCmd's active set): onto the same item while its stack has room,
        /// or in place of what the slot holds, which goes back to the cell.
        /// </summary>
        public void SetActiveItem(int CharacterNumber, int ActiveIndex, int SlotIndex, DarkCloud2ItemTable ItemTable)
        {
            PartyBagSlot[] ArrayActive = GetActiveItems(CharacterNumber);
            if (ArrayActive == null || SlotIndex < 0 || SlotIndex >= BoardSize || ActiveIndex < 0 || ActiveIndex >= ActiveItemCount)
            {
                return;
            }

            PartyBagSlot Source = ArraySlot[SlotIndex];
            PartyBagSlot Active = ArrayActive[ActiveIndex];
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(Source.ItemNumber);
            if (Info != null && Active.ItemNumber == Source.ItemNumber)
            {
                int Moved = Math.Min(Source.Count, GetStackRoom(Active, Info));
                Active.Count += Moved;
                Source.Remove(Moved);
                return;
            }

            Source.Swap(Active);
        }

        /// <summary>
        /// Puts an active slot's pile back onto the board, false when no cell takes it.
        /// </summary>
        public bool TakeBackActiveItem(int CharacterNumber, int ActiveIndex)
        {
            PartyBagSlot[] ArrayActive = GetActiveItems(CharacterNumber);
            if (ArrayActive == null || ActiveIndex < 0 || ActiveIndex >= ActiveItemCount || ArrayActive[ActiveIndex].IsEmpty)
            {
                return false;
            }

            int Empty = GetEmptySlot();
            if (Empty < 0)
            {
                return false;
            }

            ArraySlot[Empty].Swap(ArrayActive[ActiveIndex]);
            return true;
        }

        /// <summary>
        /// CMonsterBox::IsChange.
        /// </summary>
        public bool HasBadge(int BadgeNumber)
        {
            MonsterBadge ActiveBadge = GetBadge(BadgeNumber);
            return ActiveBadge != null && ActiveBadge.IsEnabled;
        }

        /// <summary>
        /// GetMonsterBajjiData: the badge of that number (1 to 63), or null.
        /// </summary>
        public MonsterBadge GetBadge(int BadgeNumber)
        {
            if (BadgeNumber <= 0 || BadgeNumber > BadgeCount)
            {
                return null;
            }

            return ArrayBadge[BadgeNumber - 1];
        }

        /// <summary>
        /// GetMonsterBajjiDataByMonsterID: the badge a form belongs to, or null.
        /// </summary>
        public MonsterBadge GetBadgeOfForm(int MonsterNumber)
        {
            return GetBadge(MonsterBadge.GetBadgeOfForm(MonsterNumber));
        }

        /// <summary>
        /// CheckQuickChange for USER_CHARA_MONSTER: the party has the monster with the Badge Box and a badge enabled; monster_id becomes the
        /// form of the first one when none was taken yet.
        /// </summary>
        public bool HasMonsterForms()
        {
            int Enabled = 0;
            foreach (MonsterBadge ActiveBadge in ArrayBadge)
            {
                if (ActiveBadge.IsEnabled && ActiveBadge.Number <= QuickChangeBadgeCount)
                {
                    ++Enabled;
                    if (MonsterFormNumber < 0)
                    {
                        MonsterFormNumber = ActiveBadge.MonsterNumber;
                    }
                }
            }

            return Enabled > 0 && GetCount(DarkCloud2ItemTable.ItemBadgeBox) > 0;
        }

        /// <summary>
        /// CMonsterBox::EnableChange.
        /// </summary>
        public void AddBadge(int BadgeNumber)
        {
            MonsterBadge ActiveBadge = GetBadge(BadgeNumber);
            if (ActiveBadge != null)
            {
                ActiveBadge.Enable();
            }
        }
    }
}
