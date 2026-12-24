using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's items as it has them once their files are read (DarkCloud2ItemFiles).
    /// </summary>
    public class DarkCloud2ItemTable
    {
        /// <summary>
        /// The items the rules name (ITEM_ID).
        /// </summary>
        public const int ItemMonsterNotes = 0xAC;
        public const int ItemSpectol = 0xB9;
        public const int ItemFirstCore = 0xF6;
        public const int ItemDoublePudding = 0x10F;
        public const int ItemPlumRiceBall = 0x110;
        public const int ItemResurrectionPowder = 0x111;
        public const int ItemStaminaDrink = 0x112;
        public const int ItemMellowBanana = 0x124;
        public const int ItemMeleeRepair = 0x126;
        public const int ItemLevelUpPowder = 0x127;
        public const int ItemFruitOfEden = 0x128;
        public const int ItemGunRepair = 0x12A;
        public const int ItemLureRod = 0x12F;
        public const int ItemGiftCapsule = 0x130;
        public const int ItemMap = 0x131;
        public const int ItemMagicCrystal = 0x132;
        public const int ItemBadgeBox = 0x134;
        public const int ItemFishingRod = 0x12E;
        public const int ItemAquarium = 0x135;

        /// <summary>
        /// The Medal Holder, whose count is the number of medals.
        /// </summary>
        public const int ItemMedalHolder = 0x137;
        public const int ItemRope = 0x159;
        public const int ItemWhiteWindVase = 0x15B;
        public const int ItemTreasureChestKey = 0x129;
        public const int ItemMagicRepair = 0x160;
        public const int ItemScoopMemo = 0x163;
        public const int ItemPhotoAlbum = 0x165;
        public const int ItemCamera = 0x171;
        public const int ItemHelpReceiver = 0x167;
        public const int ItemCookingStove = 0x166;
        public const int ItemStarglass = 0x173;
        public const int ItemRidepodFuel = 0x17D;
        public const int ItemMonsterDrop = 0x17F;
        public const int ItemPotatoPie = 0x184;
        public const int ItemWitchParfait = 0x185;
        public const int ItemNameChangeTicket = 0x180;
        public const int ItemRoyalSword = 110;
        public const int ItemVoiceUnit = 0x1A6;
        public const int ItemShieldKit = 0x1A7;
        public const int ItemHimarraBadge = 0x1A8;
        public const int ItemStrongerFormBadge = 0x1AB;
        public const int ItemSlowerDrainBadge = 0x1AC;
        public const int ItemBoiledFish = 0x1AA;

        /// <summary>
        /// _DATACOM: a weapon's max_num over 100 is 0x90.
        /// </summary>
        private const int WeaponMaximumLimit = 0x64;
        private const int WeaponMaximum = 0x90;

        private readonly Dictionary<int, DarkCloud2ItemInfo> DicInfoByItem;

        /// <summary>
        /// What each attachment gives (CDataAttach), by the list number of its item.
        /// </summary>
        private readonly List<DarkCloud2Attachment> ListAttachment;

        public DarkCloud2ItemTable(List<string> ListLoadError)
        {
            DicInfoByItem = new Dictionary<int, DarkCloud2ItemInfo>();
            DarkCloud2ItemFiles Files = new DarkCloud2ItemFiles(ListLoadError);
            ListAttachment = Files.ListAttachment;
            foreach (DarkCloud2ItemInfo ActiveInfo in Files.ListInfo)
            {
                if (ActiveInfo.UsedType == DarkCloud2ItemInfo.UsedTypes.Weapon && ActiveInfo.Maximum > WeaponMaximumLimit)
                {
                    ActiveInfo.Maximum = WeaponMaximum;
                }

                // _DATAITEM: the cure-all becomes every cure.
                if ((ActiveInfo.UseFlags & DarkCloud2ItemInfo.UseCureAll) != 0)
                {
                    ActiveInfo.UseFlags = (ActiveInfo.UseFlags & ~DarkCloud2ItemInfo.UseCureAll) | DarkCloud2ItemInfo.UseCures;
                }

                DicInfoByItem.TryAdd(ActiveInfo.ItemNumber, ActiveInfo);
            }
        }

        /// <summary>
        /// What the attachment of a bag cell gives: its own values for the ones made in a menu, else its item's.
        /// </summary>
        public DarkCloud2Attachment GetAttachment(PartyBagSlot Slot)
        {
            DarkCloud2ItemInfo Info = GetInfo(Slot.ItemNumber);
            if (Slot.ItemNumber == ItemSpectol || Slot.ItemNumber == ItemMonsterDrop || Info.ListNumber < 0 || Info.ListNumber >= ListAttachment.Count)
            {
                return Slot.Attach;
            }

            return ListAttachment[Info.ListNumber];
        }

        /// <summary>
        /// GetCommonItemData: the item's lines, or null when the tables do not have it.
        /// </summary>
        public DarkCloud2ItemInfo GetInfo(int ItemNumber)
        {
            DarkCloud2ItemInfo Info;
            if (DicInfoByItem.TryGetValue(ItemNumber, out Info))
            {
                return Info;
            }

            return null;
        }

        public List<DarkCloud2ItemInfo> GetInfos()
        {
            return new List<DarkCloud2ItemInfo>(DicInfoByItem.Values);
        }

        /// <summary>
        /// The first item of a type family (a weapon, a ridepod part) named Name, or null.
        /// </summary>
        public DarkCloud2ItemInfo FindByName(string Name, DarkCloud2ItemInfo.UsedTypes UsedType)
        {
            DarkCloud2ItemInfo Found = null;
            foreach (DarkCloud2ItemInfo Info in DicInfoByItem.Values)
            {
                if (Info.Name == Name && Info.UsedType == UsedType && (Found == null || Info.ItemNumber < Found.ItemNumber))
                {
                    Found = Info;
                }
            }

            return Found;
        }

        /// <summary>
        /// The first item of a type family (a weapon, a ridepod part) whose weapon file has that name, or null.
        /// </summary>
        public DarkCloud2ItemInfo FindByWeaponFile(string WeaponFileName, DarkCloud2ItemInfo.UsedTypes UsedType)
        {
            DarkCloud2ItemInfo Found = null;
            foreach (DarkCloud2ItemInfo Info in DicInfoByItem.Values)
            {
                if (Info.UsedType == UsedType && BrightSky2Content.GetWeaponFileName(Info) == WeaponFileName && (Found == null || Info.ItemNumber < Found.ItemNumber))
                {
                    Found = Info;
                }
            }

            return Found;
        }

        /// <summary>
        /// GetItemMessage: the item's name, or its number when the table has none.
        /// </summary>
        public string GetName(int ItemNumber)
        {
            DarkCloud2ItemInfo Info = GetInfo(ItemNumber);
            if (Info != null && Info.Name.Length > 0)
            {
                return Info.Name;
            }

            return "Item " + ItemNumber;
        }

        /// <summary>
        /// max_num: how many of the item the party can hold.
        /// </summary>
        public int GetMaximum(int ItemNumber)
        {
            DarkCloud2ItemInfo Info = GetInfo(ItemNumber);
            if (Info == null)
            {
                return 0;
            }

            return Info.Maximum;
        }

        /// <summary>
        /// icon_no: the item's cell of the icon sheet, -1 for none.
        /// </summary>
        public int GetIcon(int ItemNumber)
        {
            DarkCloud2ItemInfo Info = GetInfo(ItemNumber);
            if (Info == null)
            {
                return -1;
            }

            return Info.IconNumber;
        }
    }
}
