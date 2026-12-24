using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// The files of the five villages of Dark Cloud 2, and what the editor shows of them.
    /// </summary>
    public class DarkCloud2VillageFiles
    {
        private readonly string MessagePath;
        private readonly MenuMessageFile Messages;
        private readonly List<VillagePartFile> ListPartFile;

        public readonly VillageConditionFile Conditions;

        /// <summary>
        /// The first parts of each village.
        /// </summary>
        public readonly List<VillageStartFile> ListStartFile;

        /// <summary>
        /// Each part once, in the order the villages have them.
        /// </summary>
        public readonly List<VillagePartEntry> ListPart;

        /// <summary>
        /// The parts several villages have, then those of each village alone.
        /// </summary>
        public readonly List<VillagePartEntry> ListSharedPart;
        public readonly List<List<VillagePartEntry>> ListOwnPart;
        public readonly List<VillageResidentEntry> ListResident;
        public readonly VillageNames Names;

        public DarkCloud2VillageFiles(List<string> ListLoadError)
        {
            Conditions = new VillageConditionFile(BrightSky2Content.DataPath + BrightSky2Content.VillageConditionPath, ListLoadError);
            ListPartFile = new List<VillagePartFile>();
            ListStartFile = new List<VillageStartFile>();
            ListPart = new List<VillagePartEntry>();
            ListSharedPart = new List<VillagePartEntry>();
            ListOwnPart = new List<List<VillagePartEntry>>();
            for (int V = 0; V < VillageNames.ArrayVillageName.Length; ++V)
            {
                ListPartFile.Add(new VillagePartFile(BrightSky2Content.DataPath + BrightSky2Content.ArrayVillagePartPath[V], ListLoadError));
                ListStartFile.Add(new VillageStartFile(BrightSky2Content.DataPath + BrightSky2Content.ArrayVillageLayoutPath[V], ListLoadError));
            }

            ReadParts();
            MessagePath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.EventMessageName;
            Messages = DarkCloud2MessageFiles.Load(MessagePath, ListLoadError);
            MessageGlyphTable Glyphs = new MessageGlyphTable(ListLoadError);
            DarkCloud2Townspeople Townspeople = new DarkCloud2Townspeople(ListLoadError);
            ListResident = new List<VillageResidentEntry>();
            foreach (VillageResident ActiveResident in Conditions.ListResident)
            {
                ListResident.Add(new VillageResidentEntry(ActiveResident, Townspeople.GetName(ActiveResident.Number), Messages, Glyphs));
            }

            Names = new VillageNames(ListPart, Townspeople, Conditions.ListResident);
        }

        private void ReadParts()
        {
            Dictionary<int, VillagePartEntry> DicPartByNumber = new Dictionary<int, VillagePartEntry>();
            List<List<VillagePartEntry>> ListFirstSeen = new List<List<VillagePartEntry>>();
            foreach (VillagePartFile ActiveFile in ListPartFile)
            {
                List<VillagePartEntry> ListNewPart = new List<VillagePartEntry>();
                foreach (VillagePart ActivePart in ActiveFile.ListPart)
                {
                    VillagePartEntry Entry;
                    if (DicPartByNumber.TryGetValue(ActivePart.Number, out Entry))
                    {
                        Entry.AddCopy(ActivePart);
                        continue;
                    }

                    Entry = new VillagePartEntry(ActivePart);
                    DicPartByNumber.Add(ActivePart.Number, Entry);
                    ListPart.Add(Entry);
                    ListNewPart.Add(Entry);
                }

                ListFirstSeen.Add(ListNewPart);
            }

            foreach (List<VillagePartEntry> ListNewPart in ListFirstSeen)
            {
                List<VillagePartEntry> ListAlonePart = new List<VillagePartEntry>();
                foreach (VillagePartEntry ActiveEntry in ListNewPart)
                {
                    if (ActiveEntry.CopyCount > 1)
                    {
                        ListSharedPart.Add(ActiveEntry);
                    }
                    else
                    {
                        ListAlonePart.Add(ActiveEntry);
                    }
                }

                ListOwnPart.Add(ListAlonePart);
            }
        }

        public bool HasPart(int VillageNumber, int PartNumber)
        {
            return ListPartFile[VillageNumber].GetPart(PartNumber) != null;
        }

        public void Save()
        {
            foreach (VillagePartEntry ActivePart in ListPart)
            {
                ActivePart.ShareMaterials();
            }

            Conditions.Save();
            foreach (VillagePartFile ActiveFile in ListPartFile)
            {
                ActiveFile.Save();
            }

            foreach (VillageStartFile ActiveFile in ListStartFile)
            {
                ActiveFile.Save();
            }

            Messages.Save(MessagePath);
        }
    }
}
