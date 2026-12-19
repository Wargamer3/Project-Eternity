using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The player's career, the career part of the original's player profile (FIPlayerProfile), saved in the player's profiles folder like the
    /// options: whether the intro was seen (SeenIntro), the best results of each finished series (CupRank, CupPoints, CupCP, CupCPComplete),
    /// and what the career opened (m_iUnLocked*). A profile without a saved career starts with the career file's starting unlocks, as the original's new profile (0x82cc92d0
    /// in default.xex). A series or a league opens with a rank at or under its required rank in its required series (0x82ce4120).
    /// </summary>
    public class RacingCareerProgress
    {
        private const string ProgressFolder = "User data/Profiles/Racing/";
        private const string ProgressFileName = "Racing Career.bin";

        public bool HasSeenIntro;
        private readonly Dictionary<string, RacingCareerSeriesRecord> DicRecordBySeries;
        private readonly Dictionary<string, List<int>> DicListUnlockedIndexByCategory;

        public RacingCareerProgress()
        {
            HasSeenIntro = false;
            DicRecordBySeries = new Dictionary<string, RacingCareerSeriesRecord>();
            DicListUnlockedIndexByCategory = new Dictionary<string, List<int>>();
        }

        public void LoadProgress(RacingCareerCatalog Catalog)
        {
            string ProgressPath = ContentPaths.GetUserPath(ProgressFolder + ProgressFileName);
            if (!File.Exists(ProgressPath))
            {
                foreach (RacingCareerUnlock StartingUnlock in Catalog.ListStartingUnlock)
                {
                    AddUnlock(StartingUnlock);
                }

                return;
            }

            FileStream FS = new FileStream(ProgressPath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            HasSeenIntro = BR.ReadBoolean();
            int SeriesCount = BR.ReadInt32();
            for (int S = 0; S < SeriesCount; ++S)
            {
                string SeriesKey = BR.ReadString();
                int BestRank = BR.ReadInt32();
                int BestPoints = BR.ReadInt32();
                int BestCombatPoints = BR.ReadInt32();
                bool WasCombatChampion = BR.ReadBoolean();
                DicRecordBySeries.Add(SeriesKey, new RacingCareerSeriesRecord(BestRank, BestPoints, BestCombatPoints, WasCombatChampion));
            }

            int CategoryCount = BR.ReadInt32();
            for (int C = 0; C < CategoryCount; ++C)
            {
                string Category = BR.ReadString();
                int IndexCount = BR.ReadInt32();
                List<int> ListUnlockedIndex = new List<int>();
                for (int I = 0; I < IndexCount; ++I)
                {
                    ListUnlockedIndex.Add(BR.ReadInt32());
                }

                DicListUnlockedIndexByCategory.Add(Category, ListUnlockedIndex);
            }

            BR.Close();
            FS.Close();
        }

        public void SaveProgress()
        {
            Directory.CreateDirectory(ContentPaths.GetUserPath(ProgressFolder));
            FileStream FS = new FileStream(ContentPaths.GetUserPath(ProgressFolder + ProgressFileName), FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            BW.Write(HasSeenIntro);
            BW.Write(DicRecordBySeries.Count);
            foreach (KeyValuePair<string, RacingCareerSeriesRecord> FinishedSeries in DicRecordBySeries)
            {
                BW.Write(FinishedSeries.Key);
                BW.Write(FinishedSeries.Value.BestRank);
                BW.Write(FinishedSeries.Value.BestPoints);
                BW.Write(FinishedSeries.Value.BestCombatPoints);
                BW.Write(FinishedSeries.Value.WasCombatChampion);
            }

            BW.Write(DicListUnlockedIndexByCategory.Count);
            foreach (KeyValuePair<string, List<int>> UnlockedCategory in DicListUnlockedIndexByCategory)
            {
                BW.Write(UnlockedCategory.Key);
                BW.Write(UnlockedCategory.Value.Count);
                foreach (int UnlockedIndex in UnlockedCategory.Value)
                {
                    BW.Write(UnlockedIndex);
                }
            }

            BW.Close();
            FS.Close();
        }

        /// <summary>
        /// The best final rank of the series, from 1, or 0 when the player never finished it.
        /// </summary>
        public int GetSeriesRank(string SeriesKey)
        {
            if (DicRecordBySeries.ContainsKey(SeriesKey))
            {
                return DicRecordBySeries[SeriesKey].BestRank;
            }

            return 0;
        }

        public bool HasSeriesRecord(string SeriesKey)
        {
            return DicRecordBySeries.ContainsKey(SeriesKey);
        }

        public RacingCareerSeriesRecord GetSeriesRecord(string SeriesKey)
        {
            return DicRecordBySeries[SeriesKey];
        }

        /// <summary>
        /// Keeps each result of a finished series that beats the player's best one, or all of them when the player never finished the series.
        /// </summary>
        public void AddSeriesResult(string SeriesKey, int Rank, int Points, int CombatPoints, bool IsCombatChampion)
        {
            if (!DicRecordBySeries.ContainsKey(SeriesKey))
            {
                DicRecordBySeries.Add(SeriesKey, new RacingCareerSeriesRecord(Rank, Points, CombatPoints, IsCombatChampion));
                return;
            }

            RacingCareerSeriesRecord BestRecord = DicRecordBySeries[SeriesKey];
            if (Rank < BestRecord.BestRank)
            {
                BestRecord.BestRank = Rank;
            }

            if (Points > BestRecord.BestPoints)
            {
                BestRecord.BestPoints = Points;
            }

            if (CombatPoints > BestRecord.BestCombatPoints)
            {
                BestRecord.BestCombatPoints = CombatPoints;
            }

            if (IsCombatChampion)
            {
                BestRecord.WasCombatChampion = true;
            }
        }

        public bool IsSeriesOpen(RacingCareerSeries Series)
        {
            return HasRequiredRank(Series.RequiredSeriesKey, Series.RequiredRank);
        }

        /// <summary>
        /// A series of the split screen series' lists, opened by the first player's results: the second player has no profile here.
        /// </summary>
        public bool IsSplitScreenSeriesOpen(RacingCareerSeries Series)
        {
            return HasRequiredRank(Series.SplitScreenRequiredSeriesKey, Series.SplitScreenRequiredRank);
        }

        public bool IsLeagueOpen(RacingCareerLeague League)
        {
            return HasRequiredRank(League.RequiredSeriesKey, League.RequiredRank);
        }

        public bool IsUnlocked(string Category, int Index)
        {
            return DicListUnlockedIndexByCategory.ContainsKey(Category) && DicListUnlockedIndexByCategory[Category].Contains(Index);
        }

        /// <summary>
        /// Opens the unlock's place and tells whether it was closed before, as SetUnlocks returns it.
        /// </summary>
        public bool AddUnlock(RacingCareerUnlock NewUnlock)
        {
            if (IsUnlocked(NewUnlock.Category, NewUnlock.Index))
            {
                return false;
            }

            if (!DicListUnlockedIndexByCategory.ContainsKey(NewUnlock.Category))
            {
                DicListUnlockedIndexByCategory.Add(NewUnlock.Category, new List<int>());
            }

            DicListUnlockedIndexByCategory[NewUnlock.Category].Add(NewUnlock.Index);
            return true;
        }

        private bool HasRequiredRank(string RequiredSeriesKey, int RequiredRank)
        {
            if (RequiredSeriesKey == string.Empty)
            {
                return true;
            }

            int Rank = GetSeriesRank(RequiredSeriesKey);
            return Rank != 0 && Rank <= RequiredRank;
        }
    }
}
