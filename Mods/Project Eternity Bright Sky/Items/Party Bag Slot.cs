using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A cell of the bag or an active item slot (CGameDataUsed of an item): which item and how many of it, up to its stack_num. A Gift
    /// Capsule keeps the three items put into it (data.gift, 0 for an empty place); an attachment made in a menu (a Spectrumized item, the
    /// Monster Drop of a class change) keeps its own values (data.attach), and a fish is one of its own (data.fish).
    /// </summary>
    public class PartyBagSlot
    {
        public const int GiftItemCount = 3;

        public readonly int[] ArrayGiftItem;
        public readonly DarkCloud2Attachment Attach;
        public readonly DarkCloud2Fish Fish;
        public int ItemNumber;
        public int Count;

        public PartyBagSlot()
        {
            ArrayGiftItem = new int[GiftItemCount];
            Attach = new DarkCloud2Attachment();
            Fish = new DarkCloud2Fish();
            Clear();
        }

        public bool IsEmpty
        {
            get
            {
                return ItemNumber <= 0 || Count <= 0;
            }
        }

        public void Clear()
        {
            ItemNumber = 0;
            Count = 0;
            Attach.Clear();
            Fish.Clear();
            for (int G = 0; G < GiftItemCount; ++G)
            {
                ArrayGiftItem[G] = 0;
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(ItemNumber);
            BW.Write(Count);
            foreach (int ActiveGift in ArrayGiftItem)
            {
                BW.Write(ActiveGift);
            }

            Attach.Save(BW);
            Fish.Save(BW);
        }

        public void Load(BinaryReader BR)
        {
            ItemNumber = BR.ReadInt32();
            Count = BR.ReadInt32();
            for (int G = 0; G < GiftItemCount; ++G)
            {
                ArrayGiftItem[G] = BR.ReadInt32();
            }

            Attach.Load(BR);
            Fish.Load(BR);
        }

        /// <summary>
        /// How many items the Gift Capsule holds.
        /// </summary>
        public int GiftCount
        {
            get
            {
                int Total = 0;
                for (int G = 0; G < GiftItemCount; ++G)
                {
                    if (ArrayGiftItem[G] > 0)
                    {
                        ++Total;
                    }
                }

                return Total;
            }
        }

        /// <summary>
        /// GetGiftBoxSameItemNum: how many of the item the Gift Capsule holds.
        /// </summary>
        public int GetGiftCount(int GiftNumber)
        {
            int Total = 0;
            foreach (int GiftItem in ArrayGiftItem)
            {
                if (GiftItem == GiftNumber)
                {
                    ++Total;
                }
            }

            return Total;
        }

        /// <summary>
        /// CGameDataUsed::DeleteNum: the cell empties with its last item.
        /// </summary>
        public void Remove(int Amount)
        {
            Count -= Amount;
            if (Count <= 0)
            {
                Clear();
            }
        }

        /// <summary>
        /// Swaps what two cells hold.
        /// </summary>
        public void Swap(PartyBagSlot Other)
        {
            int OtherItem = Other.ItemNumber;
            int OtherCount = Other.Count;
            Other.ItemNumber = ItemNumber;
            Other.Count = Count;
            ItemNumber = OtherItem;
            Count = OtherCount;
            for (int G = 0; G < GiftItemCount; ++G)
            {
                int OtherGift = Other.ArrayGiftItem[G];
                Other.ArrayGiftItem[G] = ArrayGiftItem[G];
                ArrayGiftItem[G] = OtherGift;
            }

            DarkCloud2Fish OtherFish = new DarkCloud2Fish();
            OtherFish.Copy(Other.Fish);
            Other.Fish.Copy(Fish);
            Fish.Copy(OtherFish);
            DarkCloud2Attachment OtherAttach = new DarkCloud2Attachment();
            OtherAttach.Copy(Other.Attach);
            Other.Attach.Copy(Attach);
            Attach.Copy(OtherAttach);
        }
    }
}
