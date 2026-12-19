using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the player keeps at the towns' storage shops (CStockItem, SaveData's stock_item): 60 items, 30 weapons of any character and
    /// 30 attachments (ChargeShopMax). The same store serves every storage shop.
    /// </summary>
    public class ItemStorage
    {
        public const int ItemCapacity = 60;
        public const int WeaponCapacity = 30;
        public const int AttachmentCapacity = 30;
        public const int NoCell = -1;

        public readonly OwnedItem[] ArrayItem;
        public readonly OwnedWeapon[] ArrayWeapon;
        public readonly Attachment[] ArrayAttachment;
        private Item.ItemCategories NextSortCategory;

        public ItemStorage()
        {
            ArrayItem = new OwnedItem[ItemCapacity];
            ArrayWeapon = new OwnedWeapon[WeaponCapacity];
            ArrayAttachment = new Attachment[AttachmentCapacity];
            NextSortCategory = Item.ItemCategories.Food;
        }

        /// <summary>
        /// ChargeShopMax: a page's cells, items 60, weapons and attachments 30.
        /// </summary>
        public static int GetCapacity(int Page)
        {
            if (Page == ShopBoardMenu.PageItems)
            {
                return ItemCapacity;
            }

            if (Page == ShopBoardMenu.PageWeapons)
            {
                return WeaponCapacity;
            }

            return AttachmentCapacity;
        }

        /// <summary>
        /// What a cell of a page holds, as goods; null when empty.
        /// </summary>
        public ShopGoods GetCell(int Page, int Cell)
        {
            if (Cell < 0 || Cell >= GetCapacity(Page))
            {
                return null;
            }

            if (Page == ShopBoardMenu.PageItems)
            {
                if (ArrayItem[Cell] == null)
                {
                    return null;
                }

                return new ShopGoods(ArrayItem[Cell]);
            }

            if (Page == ShopBoardMenu.PageWeapons)
            {
                if (ArrayWeapon[Cell] == null)
                {
                    return null;
                }

                return new ShopGoods(ArrayWeapon[Cell]);
            }

            if (ArrayAttachment[Cell] == null)
            {
                return null;
            }

            return new ShopGoods(ArrayAttachment[Cell]);
        }

        /// <summary>
        /// Set*ToPos: goods (or nothing) into a cell of their page.
        /// </summary>
        public void SetCell(int Page, int Cell, ShopGoods Goods)
        {
            if (Page == ShopBoardMenu.PageItems)
            {
                OwnedItem NewItem = null;
                if (Goods != null)
                {
                    NewItem = Goods.Item;
                }

                ArrayItem[Cell] = NewItem;
            }
            else if (Page == ShopBoardMenu.PageWeapons)
            {
                OwnedWeapon NewWeapon = null;
                if (Goods != null)
                {
                    NewWeapon = Goods.Weapon;
                }

                ArrayWeapon[Cell] = NewWeapon;
            }
            else
            {
                Attachment NewAttachment = null;
                if (Goods != null)
                {
                    NewAttachment = Goods.Attachment;
                }

                ArrayAttachment[Cell] = NewAttachment;
            }
        }

        /// <summary>
        /// GetNowModeSpace: the first empty cell of a page, -1 when full; Skipped is a cell taken already (a flying icon's).
        /// </summary>
        public int GetFirstSpace(int Page, int Skipped)
        {
            int Capacity = GetCapacity(Page);
            for (int C = 0; C < Capacity; ++C)
            {
                if (C != Skipped && GetCell(Page, C) == null)
                {
                    return C;
                }
            }

            return NoCell;
        }

        /// <summary>
        /// The things stored on a page.
        /// </summary>
        public int GetCount(int Page)
        {
            int Count = 0;
            int Capacity = GetCapacity(Page);
            for (int C = 0; C < Capacity; ++C)
            {
                if (GetCell(Page, C) != null)
                {
                    ++Count;
                }
            }

            return Count;
        }

        /// <summary>
        /// SeitonItem and SeitonAttach: the items gathered by category from the next one on (each press starts one category further), the
        /// attachments by their icon, the empty cells last.
        /// </summary>
        public void Sort(int Page)
        {
            if (Page == ShopBoardMenu.PageItems)
            {
                List<OwnedItem> ListSorted = new List<OwnedItem>();
                int CategoryCount = (int)Item.ItemCategories.Rotten + 1;
                for (int K = 0; K < CategoryCount; ++K)
                {
                    Item.ItemCategories ActiveCategory = (Item.ItemCategories)(((int)NextSortCategory + K) % CategoryCount);
                    List<OwnedItem> ListCategory = new List<OwnedItem>();
                    foreach (OwnedItem Stored in ArrayItem)
                    {
                        if (Stored != null && Stored.Definition.Category == ActiveCategory)
                        {
                            ListCategory.Add(Stored);
                        }
                    }

                    ListCategory.Sort(CompareItems);
                    ListSorted.AddRange(ListCategory);
                }

                Array.Clear(ArrayItem, 0, ArrayItem.Length);
                for (int I = 0; I < ListSorted.Count; ++I)
                {
                    ArrayItem[I] = ListSorted[I];
                }

                NextSortCategory = (Item.ItemCategories)(((int)NextSortCategory + 1) % CategoryCount);
            }
            else if (Page == ShopBoardMenu.PageAttachments)
            {
                List<Attachment> ListSorted = new List<Attachment>();
                foreach (Attachment Stored in ArrayAttachment)
                {
                    if (Stored != null)
                    {
                        ListSorted.Add(Stored);
                    }
                }

                ListSorted.Sort(CompareAttachments);
                Array.Clear(ArrayAttachment, 0, ArrayAttachment.Length);
                for (int A = 0; A < ListSorted.Count; ++A)
                {
                    ArrayAttachment[A] = ListSorted[A];
                }
            }
        }

        private static int CompareItems(OwnedItem First, OwnedItem Second)
        {
            return First.Definition.IconIndex.CompareTo(Second.Definition.IconIndex);
        }

        private static int CompareAttachments(Attachment First, Attachment Second)
        {
            return First.IconIndex.CompareTo(Second.IconIndex);
        }
    }
}
