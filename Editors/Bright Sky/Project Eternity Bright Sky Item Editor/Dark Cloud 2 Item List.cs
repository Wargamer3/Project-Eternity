using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// Every item of Dark Cloud 2 as the editor shows them, in groups of their kinds, and the files they are kept in.
    /// </summary>
    public class DarkCloud2ItemList
    {
        private static readonly string[] ArrayGroupName =
        {
            "Weapons", "Clothes", "Ridepod", "Attachments", "Food and remedies", "Thrown items", "Powders", "Amulets", "Georama materials", "Fish and lures",
            "Keys and story items", "Others"
        };

        private const int OtherGroup = 11;

        /// <summary>
        /// The group of each item type (DarkCloud2ItemInfo.Type), by its number.
        /// </summary>
        private static readonly int[] ArrayGroupByType =
        {
            OtherGroup, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 3, 3, 3, 3, 8, 10, 4, 5, 6, 7, 10, 10, 10, 10, 9, OtherGroup, 9, OtherGroup, 3, 9
        };

        private readonly DarkCloud2ItemFiles Files;
        private readonly string MessagePath;
        private readonly MenuMessageFile Messages;
        private readonly MessageGlyphTable Glyphs;
        private readonly List<List<DarkCloud2ItemEntry>> ListGroup;

        public DarkCloud2ItemList(List<string> ListLoadError)
        {
            Files = new DarkCloud2ItemFiles(ListLoadError);
            MessagePath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName;
            Messages = DarkCloud2MessageFiles.Load(MessagePath, ListLoadError);
            Glyphs = new MessageGlyphTable(ListLoadError);
            ListGroup = new List<List<DarkCloud2ItemEntry>>();
            for (int G = 0; G < ArrayGroupName.Length; ++G)
            {
                ListGroup.Add(new List<DarkCloud2ItemEntry>());
            }

            foreach (DarkCloud2ItemInfo ActiveInfo in Files.ListInfo)
            {
                int GroupIndex = OtherGroup;
                if (ActiveInfo.Type < ArrayGroupByType.Length)
                {
                    GroupIndex = ArrayGroupByType[ActiveInfo.Type];
                }

                ListGroup[GroupIndex].Add(CreateEntry(ActiveInfo));
            }
        }

        /// <summary>
        /// A Spectrumized item and a Monster Drop get their values as they are made: they have none of their own.
        /// </summary>
        private DarkCloud2ItemEntry CreateEntry(DarkCloud2ItemInfo ShownInfo)
        {
            if (ShownInfo.UsedType == DarkCloud2ItemInfo.UsedTypes.Attachment && ShownInfo.ItemNumber != DarkCloud2ItemTable.ItemSpectol
                && ShownInfo.ItemNumber != DarkCloud2ItemTable.ItemMonsterDrop && ShownInfo.ListNumber < Files.ListAttachment.Count)
            {
                return new DarkCloud2AttachmentEntry(ShownInfo, Messages, Glyphs, Files.ListAttachment[ShownInfo.ListNumber]);
            }

            if (ShownInfo.HasUse)
            {
                return new DarkCloud2UsedItemEntry(ShownInfo, Messages, Glyphs);
            }

            return new DarkCloud2ItemEntry(ShownInfo, Messages, Glyphs);
        }

        public int GroupCount
        {
            get
            {
                return ListGroup.Count;
            }
        }

        public static string GetGroupName(int GroupIndex)
        {
            return ArrayGroupName[GroupIndex];
        }

        public List<DarkCloud2ItemEntry> GetGroup(int GroupIndex)
        {
            return ListGroup[GroupIndex];
        }

        public void Save()
        {
            Files.Save();
            Messages.Save(MessagePath);
        }
    }
}
