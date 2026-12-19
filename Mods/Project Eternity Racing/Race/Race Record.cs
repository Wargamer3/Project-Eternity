using System.IO;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The player's best race and best lap on one map in one race mode, as the original's profile keeps them for each track and game type.
    /// In time attack, the race time at each checkpoint crossing of that race is kept too, to compare the next races with.
    /// </summary>
    public class RaceRecord
    {
        /// <summary>
        /// The original's profile holds this many split times per track.
        /// </summary>
        public const int MaxSplitTimeCount = 36;

        public readonly string MapPath;
        public readonly RacingMap.RaceModes RaceMode;
        /// <summary>
        /// Seconds of the best finished race, 0 before the first one.
        /// </summary>
        public float BestRaceTime;
        /// <summary>
        /// Seconds of the fastest lap of the finished races, 0 before the first one.
        /// </summary>
        public float BestLapTime;
        /// <summary>
        /// The most combat points of the finished races, 0 before the first one.
        /// </summary>
        public int BestCombatPoints;
        /// <summary>
        /// Race time at each checkpoint crossing of the best race, first one first. Only kept in time attack.
        /// </summary>
        public readonly List<float> ListBestRaceSplitTime;

        public RaceRecord(string MapPath, RacingMap.RaceModes RaceMode)
        {
            this.MapPath = MapPath;
            this.RaceMode = RaceMode;

            ListBestRaceSplitTime = new List<float>();
            BestRaceTime = 0f;
            BestLapTime = 0f;
            BestCombatPoints = 0;
        }

        public RaceRecord(BinaryReader BR)
        {
            MapPath = BR.ReadString();
            RaceMode = (RacingMap.RaceModes)BR.ReadByte();
            BestRaceTime = BR.ReadSingle();
            BestLapTime = BR.ReadSingle();
            BestCombatPoints = BR.ReadInt32();

            int SplitTimeCount = BR.ReadInt32();
            ListBestRaceSplitTime = new List<float>(SplitTimeCount);
            for (int S = 0; S < SplitTimeCount; ++S)
            {
                ListBestRaceSplitTime.Add(BR.ReadSingle());
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(MapPath);
            BW.Write((byte)RaceMode);
            BW.Write(BestRaceTime);
            BW.Write(BestLapTime);
            BW.Write(BestCombatPoints);

            BW.Write(ListBestRaceSplitTime.Count);
            foreach (float BestRaceSplitTime in ListBestRaceSplitTime)
            {
                BW.Write(BestRaceSplitTime);
            }
        }

        /// <summary>
        /// The race beats the best race time, or is the first one, as the original's GetTrackStats checks a zero time.
        /// </summary>
        public bool IsNewBestRaceTime(RaceProgress FinishedProgress)
        {
            return BestRaceTime == 0f || FinishedProgress.TotalRaceTime < BestRaceTime;
        }

        public bool IsNewBestCombatPoints(RaceProgress FinishedProgress)
        {
            return FinishedProgress.CombatPoints > BestCombatPoints;
        }

        /// <summary>
        /// A finished race replaces the best race when there was none or it is faster. In time attack, its split times replace the record's then.
        /// Its fastest lap replaces the best lap the same way, whether or not the race was faster, and its combat points the best ones when they are more.
        /// Returns whether the record changed.
        /// </summary>
        public bool RecordFinishedRace(RaceProgress FinishedProgress)
        {
            bool HasRecordChanged = false;

            if (BestRaceTime == 0f || FinishedProgress.TotalRaceTime < BestRaceTime)
            {
                RecordBestRace(FinishedProgress);
                HasRecordChanged = true;
            }

            float FastestLapTime = GetFastestLapTime(FinishedProgress);
            if (BestLapTime == 0f || FastestLapTime < BestLapTime)
            {
                BestLapTime = FastestLapTime;
                HasRecordChanged = true;
            }

            if (FinishedProgress.CombatPoints > BestCombatPoints)
            {
                BestCombatPoints = FinishedProgress.CombatPoints;
                HasRecordChanged = true;
            }

            return HasRecordChanged;
        }

        private void RecordBestRace(RaceProgress FinishedProgress)
        {
            BestRaceTime = FinishedProgress.TotalRaceTime;
            if (RaceMode != RacingMap.RaceModes.TimeAttack)
            {
                return;
            }

            ListBestRaceSplitTime.Clear();
            for (int S = 0; S < FinishedProgress.ListCheckpointCrossingTime.Count && S < MaxSplitTimeCount; ++S)
            {
                ListBestRaceSplitTime.Add(FinishedProgress.ListCheckpointCrossingTime[S]);
            }
        }

        /// <summary>
        /// The shortest of the race's lap times, as the native finish takes it.
        /// </summary>
        private static float GetFastestLapTime(RaceProgress FinishedProgress)
        {
            float FastestLapTime = 0f;
            foreach (float CompletedLapTime in FinishedProgress.ListLapTime)
            {
                if (FastestLapTime == 0f || CompletedLapTime < FastestLapTime)
                {
                    FastestLapTime = CompletedLapTime;
                }
            }

            return FastestLapTime;
        }
    }
}
