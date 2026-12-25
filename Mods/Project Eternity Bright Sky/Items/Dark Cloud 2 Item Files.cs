using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The game's item tables as the import copied them into Data/menu, read and written: the COM lines of comdat.cfg (CDataCommon), the English names of
    /// comdatmes1.cfg (MES_SYS), the ITEM lines of itemdat.cfg (CDataItem, what using an item does) and the attachments of atdat.cfg (CDataAttach). The
    /// values are those of the files, before what the game makes of them as it reads them.
    /// </summary>
    public class DarkCloud2ItemFiles
    {
        public const string ItemTableFile = "comdat.cfg";
        public const string ItemNameFile = "comdatmes1.cfg";
        public const string ItemUseFile = "itemdat.cfg";
        public const string AttachmentFile = "atdat.cfg";

        private const string ItemTag = "COM";
        private const string NameTag = "MES_SYS";
        private const string UseTag = "ITEM";
        private const string AttachmentStatusTag = "AT_ST";
        private const string AttachmentElementTag = "AT_ST2";
        public const string AttachmentSpecialTag = "AT_ST_SP";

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
        /// _DATAITEM's arguments: item_no, use_flags, action_flags, target_flags, then the three values.
        /// </summary>
        private const int UseItemArgument = 0;
        private const int UseFlagsArgument = 1;
        private const int UseActionArgument = 2;
        private const int UseTargetArgument = 3;
        private const int UseValueArgument = 4;

        private readonly DarkCloud2TableText ItemTable;
        private readonly DarkCloud2TableText NameTable;
        private readonly DarkCloud2TableText UseTable;
        private readonly DarkCloud2TableText AttachmentTable;

        /// <summary>
        /// The items in the order of their table.
        /// </summary>
        public readonly List<DarkCloud2ItemInfo> ListInfo;

        /// <summary>
        /// What each attachment gives, by the list number of its item.
        /// </summary>
        public readonly List<DarkCloud2Attachment> ListAttachment;

        public DarkCloud2ItemFiles(List<string> ListLoadError)
        {
            ListInfo = new List<DarkCloud2ItemInfo>();
            ListAttachment = new List<DarkCloud2Attachment>();
            string MenuPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder;
            ItemTable = new DarkCloud2TableText(MenuPath + ItemTableFile, ListLoadError);
            NameTable = new DarkCloud2TableText(MenuPath + ItemNameFile, ListLoadError);
            UseTable = new DarkCloud2TableText(MenuPath + ItemUseFile, ListLoadError);
            AttachmentTable = new DarkCloud2TableText(MenuPath + AttachmentFile, ListLoadError);
            ReadItems();
            ReadUses();
            ReadAttachments();
        }

        private void ReadItems()
        {
            Dictionary<int, string> DicNameByMessage = new Dictionary<int, string>();
            for (int L = 0; L < NameTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = NameTable.GetStatement(L);
                if (ActiveStatement != null && ActiveStatement.Tag == NameTag)
                {
                    DicNameByMessage.TryAdd(ActiveStatement.GetInteger(0), ActiveStatement.GetText(1));
                }
            }

            for (int L = 0; L < ItemTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = ItemTable.GetStatement(L);
                if (ActiveStatement == null || ActiveStatement.Tag != ItemTag)
                {
                    continue;
                }

                DarkCloud2ItemInfo NewInfo = new DarkCloud2ItemInfo();
                NewInfo.ItemNumber = ActiveStatement.GetInteger(ComItemArgument);
                NewInfo.Type = ActiveStatement.GetInteger(ComTypeArgument);
                NewInfo.ListNumber = ActiveStatement.GetInteger(ComListArgument);
                NewInfo.ActiveSet = ActiveStatement.GetInteger(ComActiveSetArgument);
                NewInfo.StackCount = ActiveStatement.GetInteger(ComStackArgument);
                NewInfo.Maximum = ActiveStatement.GetInteger(ComMaximumArgument);
                NewInfo.IconTexture = ActiveStatement.GetInteger(ComIconTextureArgument);
                NewInfo.IconNumber = ActiveStatement.GetInteger(ComIconArgument);
                NewInfo.MessageNumber = ActiveStatement.GetInteger(ComMessageArgument);
                NewInfo.FileName = ActiveStatement.GetText(ComFileArgument);
                NewInfo.Attribute = ActiveStatement.GetInteger(ComAttributeArgument);
                string Name;
                if (DicNameByMessage.TryGetValue(NewInfo.MessageNumber, out Name))
                {
                    NewInfo.Name = Name;
                }

                ListInfo.Add(NewInfo);
            }
        }

        private void ReadUses()
        {
            Dictionary<int, DarkCloud2ItemInfo> DicInfoByItem = GetInfosByItem();
            for (int L = 0; L < UseTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = UseTable.GetStatement(L);
                DarkCloud2ItemInfo UsedInfo;
                if (ActiveStatement == null || ActiveStatement.Tag != UseTag || !DicInfoByItem.TryGetValue(ActiveStatement.GetInteger(UseItemArgument), out UsedInfo))
                {
                    continue;
                }

                UsedInfo.HasUse = true;
                UsedInfo.UseFlags = ActiveStatement.GetInteger(UseFlagsArgument);
                UsedInfo.ActionFlags = ActiveStatement.GetInteger(UseActionArgument);
                UsedInfo.TargetFlags = ActiveStatement.GetInteger(UseTargetArgument);
                for (int V = 0; V < UsedInfo.ArrayValue.Length; ++V)
                {
                    UsedInfo.ArrayValue[V] = ActiveStatement.GetInteger(UseValueArgument + V);
                }
            }
        }

        /// <summary>
        /// Each attachment's AT_ST (attack, durability), AT_ST2 (the 8 elements) and AT_ST_SP (the names of its special powers), which ends it.
        /// </summary>
        private void ReadAttachments()
        {
            DarkCloud2Attachment NewAttachment = new DarkCloud2Attachment();
            for (int L = 0; L < AttachmentTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = AttachmentTable.GetStatement(L);
                if (ActiveStatement == null)
                {
                    continue;
                }

                if (ActiveStatement.Tag == AttachmentStatusTag)
                {
                    NewAttachment.ArrayStatus[DarkCloud2Attachment.StatusAttack] = ActiveStatement.GetInteger(0);
                    NewAttachment.ArrayStatus[DarkCloud2Attachment.StatusEndurance] = ActiveStatement.GetInteger(1);
                }
                else if (ActiveStatement.Tag == AttachmentElementTag)
                {
                    for (int E = 0; E < ActionHit.ElementCount; ++E)
                    {
                        NewAttachment.ArrayStatus[DarkCloud2Attachment.StatusFirstElement + E] = ActiveStatement.GetInteger(E);
                    }
                }
                else if (ActiveStatement.Tag == AttachmentSpecialTag)
                {
                    for (int E = 0; E < ActiveStatement.ListArgument.Count; ++E)
                    {
                        NewAttachment.ListEffectName.Add(ActiveStatement.GetText(E));
                    }

                    ListAttachment.Add(NewAttachment);
                    NewAttachment = new DarkCloud2Attachment();
                }
            }
        }

        private Dictionary<int, DarkCloud2ItemInfo> GetInfosByItem()
        {
            Dictionary<int, DarkCloud2ItemInfo> DicInfoByItem = new Dictionary<int, DarkCloud2ItemInfo>();
            foreach (DarkCloud2ItemInfo ActiveInfo in ListInfo)
            {
                DicInfoByItem.TryAdd(ActiveInfo.ItemNumber, ActiveInfo);
            }

            return DicInfoByItem;
        }

        /// <summary>
        /// Writes the four tables again.
        /// </summary>
        public void Save()
        {
            WriteItems();
            WriteNames();
            WriteUses();
            WriteAttachments();
            ItemTable.Save();
            NameTable.Save();
            UseTable.Save();
            AttachmentTable.Save();
        }

        private void WriteItems()
        {
            int InfoIndex = 0;
            for (int L = 0; L < ItemTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = ItemTable.GetStatement(L);
                if (ActiveStatement == null || ActiveStatement.Tag != ItemTag)
                {
                    continue;
                }

                DarkCloud2ItemInfo ActiveInfo = ListInfo[InfoIndex];
                ++InfoIndex;
                List<string> ListArgument = new List<string>();
                ListArgument.Add(ActiveInfo.ItemNumber.ToString());
                ListArgument.Add(ActiveInfo.Type.ToString());
                ListArgument.Add(ActiveInfo.ListNumber.ToString());
                ListArgument.Add(ActiveInfo.ActiveSet.ToString());
                ListArgument.Add(ActiveInfo.StackCount.ToString());
                ListArgument.Add(ActiveInfo.Maximum.ToString());
                ListArgument.Add(ActiveInfo.IconTexture.ToString());
                ListArgument.Add(ActiveInfo.IconNumber.ToString());
                ListArgument.Add(ActiveInfo.MessageNumber.ToString());
                ListArgument.Add(DarkCloud2TableText.Quote(ActiveInfo.FileName));
                ListArgument.Add(ActiveInfo.Attribute.ToString());
                ItemTable.SetLine(L, ItemTag, ListArgument);
            }
        }

        /// <summary>
        /// Only the names that changed: the game's own texts hold quotation marks that reading them loses. A name without a line gets one before the last.
        /// </summary>
        private void WriteNames()
        {
            Dictionary<int, int> DicLineByMessage = new Dictionary<int, int>();
            for (int L = 0; L < NameTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = NameTable.GetStatement(L);
                if (ActiveStatement != null && ActiveStatement.Tag == NameTag)
                {
                    DicLineByMessage.TryAdd(ActiveStatement.GetInteger(0), L);
                }
            }

            foreach (DarkCloud2ItemInfo ActiveInfo in ListInfo)
            {
                List<string> ListArgument = new List<string> { ActiveInfo.MessageNumber.ToString(), DarkCloud2TableText.Quote(ActiveInfo.Name) };
                int NameLine;
                if (!DicLineByMessage.TryGetValue(ActiveInfo.MessageNumber, out NameLine))
                {
                    if (ActiveInfo.Name.Length > 0)
                    {
                        NameTable.InsertLine(NameTable.LineCount - 1, 0, NameTag, ListArgument);
                    }
                }
                else if (NameTable.GetStatement(NameLine).GetText(1) != ActiveInfo.Name)
                {
                    NameTable.SetLine(NameLine, NameTag, ListArgument);
                }
            }
        }

        private void WriteUses()
        {
            Dictionary<int, DarkCloud2ItemInfo> DicInfoByItem = GetInfosByItem();
            for (int L = 0; L < UseTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = UseTable.GetStatement(L);
                DarkCloud2ItemInfo UsedInfo;
                if (ActiveStatement == null || ActiveStatement.Tag != UseTag || !DicInfoByItem.TryGetValue(ActiveStatement.GetInteger(UseItemArgument), out UsedInfo))
                {
                    continue;
                }

                List<string> ListArgument = new List<string>();
                ListArgument.Add(UsedInfo.ItemNumber.ToString());
                ListArgument.Add(UsedInfo.UseFlags.ToString());
                ListArgument.Add(UsedInfo.ActionFlags.ToString());
                ListArgument.Add(UsedInfo.TargetFlags.ToString());
                foreach (int ActiveValue in UsedInfo.ArrayValue)
                {
                    ListArgument.Add(ActiveValue.ToString());
                }

                UseTable.SetLine(L, UseTag, ListArgument);
            }
        }

        private void WriteAttachments()
        {
            int AttachmentIndex = 0;
            for (int L = 0; L < AttachmentTable.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = AttachmentTable.GetStatement(L);
                if (ActiveStatement == null || AttachmentIndex == ListAttachment.Count)
                {
                    continue;
                }

                DarkCloud2Attachment ActiveAttachment = ListAttachment[AttachmentIndex];
                List<string> ListArgument = new List<string>();
                if (ActiveStatement.Tag == AttachmentStatusTag)
                {
                    ListArgument.Add(ActiveAttachment.ArrayStatus[DarkCloud2Attachment.StatusAttack].ToString());
                    ListArgument.Add(ActiveAttachment.ArrayStatus[DarkCloud2Attachment.StatusEndurance].ToString());
                    AttachmentTable.SetLine(L, AttachmentStatusTag, ListArgument);
                }
                else if (ActiveStatement.Tag == AttachmentElementTag)
                {
                    for (int E = 0; E < ActionHit.ElementCount; ++E)
                    {
                        ListArgument.Add(ActiveAttachment.ArrayStatus[DarkCloud2Attachment.StatusFirstElement + E].ToString());
                    }

                    AttachmentTable.SetLine(L, AttachmentElementTag, ListArgument);
                }
                else if (ActiveStatement.Tag == AttachmentSpecialTag)
                {
                    foreach (string EffectName in ActiveAttachment.ListEffectName)
                    {
                        ListArgument.Add(DarkCloud2TableText.Quote(EffectName));
                    }

                    AttachmentTable.SetLine(L, AttachmentSpecialTag, ListArgument);
                    ++AttachmentIndex;
                }
            }
        }
    }
}
