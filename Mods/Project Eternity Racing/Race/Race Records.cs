using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The player's best races, saved in the player's profiles folder like the other games' profiles.
    /// </summary>
    public class RaceRecords
    {
        private const string RecordsFolder = "User data/Profiles/Racing/";
        private const string RecordsFileName = "Race Records.bin";

        private readonly List<RaceRecord> ListRaceRecord;

        public RaceRecords()
        {
            ListRaceRecord = new List<RaceRecord>();
        }

        public void LoadRecords()
        {
            ListRaceRecord.Clear();

            string RecordsPath = ContentPaths.GetUserPath(RecordsFolder + RecordsFileName);
            if (!File.Exists(RecordsPath))
            {
                return;
            }

            FileStream FS = new FileStream(RecordsPath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            int RecordCount = BR.ReadInt32();
            for (int R = 0; R < RecordCount; ++R)
            {
                ListRaceRecord.Add(new RaceRecord(BR));
            }

            BR.Close();
            FS.Close();
        }

        public void SaveRecords()
        {
            Directory.CreateDirectory(ContentPaths.GetUserPath(RecordsFolder));
            FileStream FS = new FileStream(ContentPaths.GetUserPath(RecordsFolder + RecordsFileName), FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            BW.Write(ListRaceRecord.Count);
            foreach (RaceRecord SavedRaceRecord in ListRaceRecord)
            {
                SavedRaceRecord.Write(BW);
            }

            BW.Close();
            FS.Close();
        }

        /// <summary>
        /// The record of the map in the race mode, a new empty one when the player has none yet.
        /// </summary>
        public RaceRecord GetRaceRecord(string MapPath, RacingMap.RaceModes RaceMode)
        {
            foreach (RaceRecord ExistingRaceRecord in ListRaceRecord)
            {
                if (ExistingRaceRecord.MapPath == MapPath && ExistingRaceRecord.RaceMode == RaceMode)
                {
                    return ExistingRaceRecord;
                }
            }

            RaceRecord NewRaceRecord = new RaceRecord(MapPath, RaceMode);
            ListRaceRecord.Add(NewRaceRecord);

            return NewRaceRecord;
        }
    }
}
