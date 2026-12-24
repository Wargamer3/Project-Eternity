using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's item tables as the import copied them into Data/menu: the COM lines of comdat.cfg (CDataCommon), the English names of
    /// comdatmes1.cfg (MES_SYS) and the ITEM lines of itemdat.cfg (CDataItem, what using an item does).
    /// </summary>
    public class DarkCloud2ItemTable
    {
        public const string ItemTableFile = "comdat.cfg";
        public const string ItemNameFile = "comdatmes1.cfg";
        public const string ItemUseFile = "itemdat.cfg";
        public const string AttachmentFile = "atdat.cfg";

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
        /// _DATACOM's arguments: item_no, type, list_no, active_set, stack_num, max_num, icon_texture_no, icon_no, message_no, file_name,
        /// attribute.
        /// </summary>
        private const int ComItemArgument = 0;
        private const int ComTypeArgument = 1;
        private const int ComListArgument = 2;
        private const int ComActiveSetArgument = 3;
        private const int ComStackArgument = 4;
        private const int ComMaximumArgument = 5;
        private const int ComIconTextureArgument = 6;
        private const int ComIconArgument = 7;
        private const int ComMessageArgument = 8;
        private const int ComFileArgument = 9;
        private const int ComAttributeArgument = 10;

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
            ListAttachment = new List<DarkCloud2Attachment>();

            string MenuPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder;
            string TablePath = MenuPath + ItemTableFile;
            string NamePath = MenuPath + ItemNameFile;
            string UsePath = MenuPath + ItemUseFile;
            if (!File.Exists(TablePath) || !File.Exists(NamePath))
            {
                ListLoadError.Add("Missing " + TablePath + " or " + NamePath);
                return;
            }

            Encoding ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(932);
            Dictionary<int, string> DicNameByMessage = new Dictionary<int, string>();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(NamePath))))
            {
                if (ActiveStatement.Tag == "MES_SYS" && ActiveStatement.ListArgument.Count >= 2 && !DicNameByMessage.ContainsKey(ActiveStatement.GetInteger(0)))
                {
                    DicNameByMessage.Add(ActiveStatement.GetInteger(0), ActiveStatement.GetText(1));
                }
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(TablePath))))
            {
                if (ActiveStatement.Tag != "COM" || ActiveStatement.ListArgument.Count <= ComMessageArgument)
                {
                    continue;
                }

                DarkCloud2ItemInfo NewInfo = new DarkCloud2ItemInfo();
                NewInfo.ItemNumber = ActiveStatement.GetInteger(ComItemArgument);
                if (DicInfoByItem.ContainsKey(NewInfo.ItemNumber))
                {
                    continue;
                }

                NewInfo.Type = ActiveStatement.GetInteger(ComTypeArgument);
                NewInfo.ListNumber = ActiveStatement.GetInteger(ComListArgument);
                NewInfo.ActiveSet = ActiveStatement.GetInteger(ComActiveSetArgument);
                NewInfo.StackCount = ActiveStatement.GetInteger(ComStackArgument);
                NewInfo.Maximum = ActiveStatement.GetInteger(ComMaximumArgument);
                if (NewInfo.UsedType == DarkCloud2ItemInfo.UsedTypes.Weapon && NewInfo.Maximum > WeaponMaximumLimit)
                {
                    NewInfo.Maximum = WeaponMaximum;
                }

                NewInfo.IconTexture = ActiveStatement.GetInteger(ComIconTextureArgument);
                NewInfo.IconNumber = ActiveStatement.GetInteger(ComIconArgument);
                NewInfo.MessageNumber = ActiveStatement.GetInteger(ComMessageArgument);
                if (ActiveStatement.ListArgument.Count > ComFileArgument)
                {
                    NewInfo.FileName = ActiveStatement.GetText(ComFileArgument);
                }

                if (ActiveStatement.ListArgument.Count > ComAttributeArgument)
                {
                    NewInfo.Attribute = ActiveStatement.GetInteger(ComAttributeArgument);
                }

                string Name;
                if (DicNameByMessage.TryGetValue(NewInfo.MessageNumber, out Name))
                {
                    NewInfo.Name = Name;
                }

                DicInfoByItem.Add(NewInfo.ItemNumber, NewInfo);
            }

            if (!File.Exists(UsePath))
            {
                ListLoadError.Add("Missing " + UsePath);
                return;
            }

            LoadAttachments(MenuPath + AttachmentFile, ShiftJis, ListLoadError);
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(UsePath))))
            {
                DarkCloud2ItemInfo UsedInfo;
                if (ActiveStatement.Tag != "ITEM" || ActiveStatement.ListArgument.Count < 7
                    || !DicInfoByItem.TryGetValue(ActiveStatement.GetInteger(0), out UsedInfo))
                {
                    continue;
                }

                // _DATAITEM: the cure-all becomes every cure.
                int Flags = ActiveStatement.GetInteger(1);
                if ((Flags & DarkCloud2ItemInfo.UseCureAll) != 0)
                {
                    Flags = (Flags & ~DarkCloud2ItemInfo.UseCureAll) | DarkCloud2ItemInfo.UseCures;
                }

                UsedInfo.HasUse = true;
                UsedInfo.UseFlags = Flags;
                UsedInfo.ActionFlags = ActiveStatement.GetInteger(2);
                UsedInfo.TargetFlags = ActiveStatement.GetInteger(3);
                for (int V = 0; V < UsedInfo.ArrayValue.Length; ++V)
                {
                    UsedInfo.ArrayValue[V] = ActiveStatement.GetInteger(4 + V);
                }
            }
        }

        /// <summary>
        /// atdat.cfg: each attachment's AT_ST (attack, durability), AT_ST2 (the 8 elements) and AT_ST_SP (special bits), which ends it.
        /// </summary>
        private void LoadAttachments(string AttachmentPath, Encoding ShiftJis, List<string> ListLoadError)
        {
            if (!File.Exists(AttachmentPath))
            {
                ListLoadError.Add("Missing " + AttachmentPath);
                return;
            }

            DarkCloud2Attachment NewAttachment = new DarkCloud2Attachment();
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(AttachmentPath))))
            {
                if (ActiveStatement.Tag == "AT_ST")
                {
                    NewAttachment.ArrayStatus[DarkCloud2Attachment.StatusAttack] = ActiveStatement.GetInteger(0);
                    NewAttachment.ArrayStatus[DarkCloud2Attachment.StatusEndurance] = ActiveStatement.GetInteger(1);
                }
                else if (ActiveStatement.Tag == "AT_ST2")
                {
                    for (int E = 0; E < ActionHit.ElementCount && E < ActiveStatement.ListArgument.Count; ++E)
                    {
                        NewAttachment.ArrayStatus[DarkCloud2Attachment.StatusFirstElement + E] = ActiveStatement.GetInteger(E);
                    }
                }
                else if (ActiveStatement.Tag == "AT_ST_SP")
                {
                    NewAttachment.Special = ActiveStatement.GetInteger(0);
                    ListAttachment.Add(NewAttachment);
                    NewAttachment = new DarkCloud2Attachment();
                }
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
        /// The first item of a type family (a weapon, a ridepod part) named Name, or null: the weapon files keep their item's name.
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
