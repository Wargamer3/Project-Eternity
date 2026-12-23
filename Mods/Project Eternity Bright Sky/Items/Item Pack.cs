using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the player carries in the dungeon (ITEM_PACK and the attachment list of CDngStatusData).
    /// The pack holds one copy per cell, 50 cells at first and up to 100 with Pockets. Copies in the three quick-use slots count
    /// against its size. Attachments wait in a list of their own, 40 at most, until they are put in a weapon.
    /// </summary>
    public class ItemPack
    {
        public const int StartingSize = 50;
        public const int MaximumSize = 100;
        public const int QuickSlotCount = 3;
        public const int QuickSlotStackLimit = 9;
        public const int AttachmentCapacity = 40;

        /// <summary>
        /// A Pocket only adds cells while the pack is smaller than this.
        /// </summary>
        public const int PocketLimit = 96;

        public readonly OwnedItem[] ArrayItem;
        public readonly QuickSlot[] ArrayQuickSlot;
        public readonly Attachment[] ArrayAttachment;
        public int Size;

        /// <summary>
        /// Copies carried: those in the pack's cells and those in the quick-use slots.
        /// </summary>
        public int HeldCount
        {
            get
            {
                int Count = GetQuickSlotCopyCount();
                for (int C = 0; C < Size; ++C)
                {
                    if (ArrayItem[C] != null)
                    {
                        ++Count;
                    }
                }

                return Count;
            }
        }

        public int AttachmentCount
        {
            get
            {
                int Count = 0;
                foreach (Attachment ActiveAttachment in ArrayAttachment)
                {
                    if (ActiveAttachment != null)
                    {
                        ++Count;
                    }
                }

                return Count;
            }
        }

        public ItemPack()
        {
            ArrayItem = new OwnedItem[MaximumSize];
            ArrayQuickSlot = new QuickSlot[QuickSlotCount];
            ArrayAttachment = new Attachment[AttachmentCapacity];
            Size = StartingSize;

            for (int S = 0; S < QuickSlotCount; ++S)
            {
                ArrayQuickSlot[S] = new QuickSlot();
            }
        }

        /// <summary>
        /// The copies sitting in the quick-use slots. The menu marks as many of the pack's last empty cells as unusable.
        /// </summary>
        public int GetQuickSlotCopyCount()
        {
            int Count = 0;
            foreach (QuickSlot ActiveSlot in ArrayQuickSlot)
            {
                if (!ActiveSlot.IsEmpty)
                {
                    Count += ActiveSlot.Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// CheckItemGet: a full pack refuses an item, which stays where it lies.
        /// </summary>
        public bool CanTakeItem()
        {
            return HeldCount < Size;
        }

        public bool CanTakeAttachment()
        {
            return AttachmentCount < AttachmentCapacity;
        }

        /// <summary>
        /// GetItem: the copy goes into the first empty cell. Returns false when the pack is full.
        /// </summary>
        public bool AddItem(OwnedItem Copy)
        {
            if (!CanTakeItem())
            {
                return false;
            }

            int Cell = GetFirstEmptyCell();
            if (Cell < 0)
            {
                return false;
            }

            ArrayItem[Cell] = Copy;
            return true;
        }

        public bool AddAttachment(Attachment NewAttachment)
        {
            for (int A = 0; A < AttachmentCapacity; ++A)
            {
                if (ArrayAttachment[A] == null)
                {
                    ArrayAttachment[A] = NewAttachment;
                    return true;
                }
            }

            return false;
        }

        public int GetFirstEmptyCell()
        {
            for (int C = 0; C < Size; ++C)
            {
                if (ArrayItem[C] == null)
                {
                    return C;
                }
            }

            return -1;
        }

        /// <summary>
        /// GetNowItemNum: the copies of an item in the pack and in the quick-use slots.
        /// </summary>
        public int CountItem(Item Definition)
        {
            int Count = 0;
            for (int C = 0; C < Size; ++C)
            {
                if (ArrayItem[C] != null && ArrayItem[C].Definition.IsSameItem(Definition))
                {
                    ++Count;
                }
            }

            foreach (QuickSlot ActiveSlot in ArrayQuickSlot)
            {
                if (!ActiveSlot.IsEmpty && ActiveSlot.Definition.IsSameItem(Definition))
                {
                    Count += ActiveSlot.Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// The first quick-use slot holding an item with this special effect, or -1.
        /// </summary>
        public int FindQuickSlot(Item.SpecialEffects SpecialEffect)
        {
            for (int S = 0; S < QuickSlotCount; ++S)
            {
                if (!ArrayQuickSlot[S].IsEmpty && ArrayQuickSlot[S].Definition.SpecialEffect == SpecialEffect)
                {
                    return S;
                }
            }

            return -1;
        }

        /// <summary>
        /// SpendActiveItem: using or throwing an item from a quick-use slot spends one copy.
        /// </summary>
        public void SpendQuickSlot(int Slot)
        {
            QuickSlot ActiveSlot = ArrayQuickSlot[Slot];
            --ActiveSlot.Count;
            if (ActiveSlot.Count <= 0)
            {
                ActiveSlot.Clear();
            }
        }

        /// <summary>
        /// SpendQuickItem: an amulet that wards off an ailment loses one use of its volume. Returns true when that was its last, which empties the slot.
        /// </summary>
        public bool WearQuickSlot(int Slot)
        {
            QuickSlot ActiveSlot = ArrayQuickSlot[Slot];
            --ActiveSlot.Volume;
            if (ActiveSlot.Volume > 0)
            {
                return false;
            }

            ActiveSlot.Clear();
            return true;
        }

        /// <summary>
        /// Triangle on a pack cell: the copy goes to the first slot that holds the same stacking item with room, or is empty.
        /// An item that sits alone only goes to an empty slot; one that never goes in a slot stays.
        /// </summary>
        public bool SendToQuickSlot(int Cell)
        {
            OwnedItem Copy = ArrayItem[Cell];
            if (Copy == null || Copy.Definition.QuickSlotRule == Item.QuickSlotRules.Never)
            {
                return false;
            }

            for (int S = 0; S < QuickSlotCount; ++S)
            {
                QuickSlot ActiveSlot = ArrayQuickSlot[S];
                if (ActiveSlot.IsEmpty)
                {
                    ActiveSlot.Set(Copy);
                    ArrayItem[Cell] = null;
                    return true;
                }

                if (Copy.Definition.QuickSlotRule == Item.QuickSlotRules.Stacks && ActiveSlot.Definition.IsSameItem(Copy.Definition) && ActiveSlot.Count < QuickSlotStackLimit)
                {
                    ++ActiveSlot.Count;
                    ArrayItem[Cell] = null;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Triangle on a quick-use slot: one more copy of its stacking item comes from the pack.
        /// </summary>
        public bool PullToQuickSlot(int Slot)
        {
            QuickSlot ActiveSlot = ArrayQuickSlot[Slot];
            if (ActiveSlot.IsEmpty || ActiveSlot.Definition.QuickSlotRule != Item.QuickSlotRules.Stacks || ActiveSlot.Count >= QuickSlotStackLimit)
            {
                return false;
            }

            for (int C = 0; C < Size; ++C)
            {
                if (ArrayItem[C] != null && ArrayItem[C].Definition.IsSameItem(ActiveSlot.Definition))
                {
                    ArrayItem[C] = null;
                    ++ActiveSlot.Count;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Square on a quick-use slot: every copy goes back to empty cells of the pack, with the slot's volume.
        /// </summary>
        public void ReturnQuickSlot(int Slot)
        {
            QuickSlot ActiveSlot = ArrayQuickSlot[Slot];
            while (!ActiveSlot.IsEmpty)
            {
                int Cell = GetFirstEmptyCell();
                if (Cell < 0)
                {
                    return;
                }

                ArrayItem[Cell] = new OwnedItem(ActiveSlot.Definition, ActiveSlot.Volume);
                SpendQuickSlot(Slot);
            }
        }

        /// <summary>
        /// Cross with nothing held on a quick-use slot: one copy is picked up.
        /// </summary>
        public OwnedItem TakeFromQuickSlot(int Slot)
        {
            QuickSlot ActiveSlot = ArrayQuickSlot[Slot];
            if (ActiveSlot.IsEmpty)
            {
                return null;
            }

            OwnedItem Copy = new OwnedItem(ActiveSlot.Definition, ActiveSlot.Volume);
            SpendQuickSlot(Slot);
            return Copy;
        }

        /// <summary>
        /// A held copy dropped on a quick-use slot. An item that never goes in a slot is refused. A copy of the slot's own stacking item
        /// joins it, up to 9. Otherwise the copy takes the slot when it is empty, or swaps with an occupant that sits alone or is a single
        /// copy; a slot holding two or more copies of another item refuses it. Swapped is the copy now held, or null.
        /// </summary>
        public bool PlaceInQuickSlot(OwnedItem Held, int Slot, out OwnedItem Swapped)
        {
            Swapped = null;
            QuickSlot ActiveSlot = ArrayQuickSlot[Slot];
            Item.QuickSlotRules HeldRule = Held.Definition.QuickSlotRule;

            if (HeldRule == Item.QuickSlotRules.Never)
            {
                return false;
            }

            if (ActiveSlot.IsEmpty)
            {
                ActiveSlot.Set(Held);
                return true;
            }

            Item.QuickSlotRules OccupantRule = ActiveSlot.Definition.QuickSlotRule;
            if (HeldRule == Item.QuickSlotRules.Stacks && ActiveSlot.Definition.IsSameItem(Held.Definition))
            {
                if (ActiveSlot.Count >= QuickSlotStackLimit)
                {
                    return false;
                }

                ++ActiveSlot.Count;
                return true;
            }

            if (OccupantRule == Item.QuickSlotRules.Stacks && ActiveSlot.Count >= 2)
            {
                return false;
            }

            Swapped = new OwnedItem(ActiveSlot.Definition, ActiveSlot.Volume);
            ActiveSlot.Set(Held);
            return true;
        }

        /// <summary>
        /// Removes the first copy of an item, from the pack first and then from the quick-use slots (DeleteItemAfterUseItem).
        /// </summary>
        public bool RemoveItem(Item Definition)
        {
            for (int C = 0; C < Size; ++C)
            {
                if (ArrayItem[C] != null && ArrayItem[C].Definition.IsSameItem(Definition))
                {
                    ArrayItem[C] = null;
                    return true;
                }
            }

            for (int S = 0; S < QuickSlotCount; ++S)
            {
                if (!ArrayQuickSlot[S].IsEmpty && ArrayQuickSlot[S].Definition.IsSameItem(Definition))
                {
                    SpendQuickSlot(S);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The cell holding this very copy is emptied (EventItemSelectKey's item[pack_index] = 0). False when no cell holds it.
        /// </summary>
        public bool RemoveCopy(OwnedItem Copy)
        {
            for (int C = 0; C < Size; ++C)
            {
                if (ArrayItem[C] == Copy)
                {
                    ArrayItem[C] = null;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// LostItem: removes the first copy of an item from the pack's cells only, never from a quick-use slot. False when no cell holds one.
        /// </summary>
        public bool LoseItem(Item Definition)
        {
            for (int C = 0; C < Size; ++C)
            {
                if (ArrayItem[C] != null && ArrayItem[C].Definition.IsSameItem(Definition))
                {
                    ArrayItem[C] = null;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A Pocket: the pack grows by Amount cells while it is smaller than 96, up to 100.
        /// </summary>
        public bool AddCells(int Amount)
        {
            if (Size >= PocketLimit)
            {
                return false;
            }

            Size = System.Math.Min(MaximumSize, Size + Amount);
            return true;
        }

        /// <summary>
        /// SeitonItemBoard: copies are packed at the start of the pack, grouped by category from FirstCategory on, then in the game's
        /// item order, which the icon sheet follows.
        /// </summary>
        public void SortItems(Item.ItemCategories FirstCategory)
        {
            List<OwnedItem> ListCopy = new List<OwnedItem>();
            for (int C = 0; C < Size; ++C)
            {
                if (ArrayItem[C] != null)
                {
                    ListCopy.Add(ArrayItem[C]);
                    ArrayItem[C] = null;
                }
            }

            int CategoryCount = (int)Item.ItemCategories.Rotten + 1;
            int Cell = 0;
            for (int K = 0; K < CategoryCount; ++K)
            {
                Item.ItemCategories ActiveCategory = (Item.ItemCategories)(((int)FirstCategory + K) % CategoryCount);
                List<OwnedItem> ListCategoryCopy = new List<OwnedItem>();
                foreach (OwnedItem Copy in ListCopy)
                {
                    if (Copy.Definition.Category == ActiveCategory)
                    {
                        ListCategoryCopy.Add(Copy);
                    }
                }

                ListCategoryCopy.Sort(CompareIcons);
                foreach (OwnedItem Copy in ListCategoryCopy)
                {
                    ArrayItem[Cell] = Copy;
                    ++Cell;
                }
            }
        }

        /// <summary>
        /// SetMenuTrushMark: while copies sit in the quick-use slots, as many of the pack's last empty cells cannot take an item.
        /// </summary>
        public bool IsMarkedCell(int Cell)
        {
            if (ArrayItem[Cell] != null)
            {
                return false;
            }

            int MarkCount = GetQuickSlotCopyCount();
            for (int C = Size - 1; C >= 0 && MarkCount > 0; --C)
            {
                if (ArrayItem[C] != null)
                {
                    continue;
                }

                if (C == Cell)
                {
                    return true;
                }

                --MarkCount;
            }

            return false;
        }

        /// <summary>
        /// SeitonAttachBoard: attachments are packed at the start of the list in the game's order, which the icon sheet follows.
        /// </summary>
        public void SortAttachments()
        {
            List<Attachment> ListHeldAttachment = new List<Attachment>();
            for (int A = 0; A < AttachmentCapacity; ++A)
            {
                if (ArrayAttachment[A] != null)
                {
                    ListHeldAttachment.Add(ArrayAttachment[A]);
                    ArrayAttachment[A] = null;
                }
            }

            ListHeldAttachment.Sort(CompareAttachmentIcons);
            for (int A = 0; A < ListHeldAttachment.Count; ++A)
            {
                ArrayAttachment[A] = ListHeldAttachment[A];
            }
        }

        private static int CompareAttachmentIcons(Attachment First, Attachment Second)
        {
            return First.IconIndex.CompareTo(Second.IconIndex);
        }

        private static int CompareIcons(OwnedItem First, OwnedItem Second)
        {
            return First.Definition.IconIndex.CompareTo(Second.Definition.IconIndex);
        }
    }
}
