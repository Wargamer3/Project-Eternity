using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Split times, from the native vehicle's checkpoint pass. Each checkpoint a ship passes records its race time, up to the moment within the frame it passed.
    /// In time attack, a player's time is compared with the same crossing of the player's best race, once there is one.
    /// In the other modes, the first ship to make a crossing keeps it: the second ship to make it shows both their gaps, and each later one shows its gap to the first.
    /// Only players are shown their gap, for SplitTimeShowTime seconds. Vampires pass no checkpoints that count.
    /// </summary>
    public class RaceSplitTimes
    {
        /// <summary>
        /// The native clock widget's flash time.
        /// </summary>
        private const float SplitTimeShowTime = 2f;

        private readonly RaceStandings Standings;
        /// <summary>
        /// The player's record on this map in this mode, whose split times a time attack compares with.
        /// </summary>
        private readonly RaceRecord PlayerRaceRecord;
        private readonly List<RaceSplitCrossing> ListSplitCrossing;

        public RaceSplitTimes(RaceStandings Standings, RaceRecord PlayerRaceRecord)
        {
            this.Standings = Standings;
            this.PlayerRaceRecord = PlayerRaceRecord;

            ListSplitCrossing = new List<RaceSplitCrossing>();
        }

        /// <summary>
        /// Call after the standings' update and before the laps' update, so that the race time is still the one at the start of the frame.
        /// </summary>
        public void Update(float DeltaTime)
        {
            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                ActiveRaceProgress.SplitTimeShowTimeLeft -= DeltaTime;
            }

            if (!Standings.Countdown.IsRacing())
            {
                return;
            }

            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                if (ActiveRaceProgress.IsFinished || ActiveRaceProgress.Ship.IsVampire)
                {
                    continue;
                }

                if (ActiveRaceProgress.CheckpointCrossingCount > ActiveRaceProgress.ListCheckpointCrossingTime.Count)
                {
                    RecordCheckpointCrossing(ActiveRaceProgress, DeltaTime);
                }
            }
        }

        private void RecordCheckpointCrossing(RaceProgress CrossingProgress, float DeltaTime)
        {
            float CrossingTime = CrossingProgress.TotalRaceTime + CrossingProgress.CheckpointCrossingShare * DeltaTime;
            int CrossingIndex = CrossingProgress.ListCheckpointCrossingTime.Count;
            CrossingProgress.ListCheckpointCrossingTime.Add(CrossingTime);

            if (Standings.RaceMode == RacingMap.RaceModes.TimeAttack)
            {
                CompareWithRecord(CrossingProgress, CrossingIndex, CrossingTime);
            }
            else
            {
                CompareWithFirstCrossing(CrossingProgress, CrossingIndex, CrossingTime);
            }
        }

        /// <summary>
        /// A crossing the best race did not make, or recorded as 0, shows nothing.
        /// </summary>
        private void CompareWithRecord(RaceProgress CrossingProgress, int CrossingIndex, float CrossingTime)
        {
            if (CrossingIndex >= PlayerRaceRecord.ListBestRaceSplitTime.Count || PlayerRaceRecord.ListBestRaceSplitTime[CrossingIndex] == 0f)
            {
                return;
            }

            ShowSplitTime(CrossingProgress, CrossingTime, PlayerRaceRecord.ListBestRaceSplitTime[CrossingIndex]);
        }

        private void CompareWithFirstCrossing(RaceProgress CrossingProgress, int CrossingIndex, float CrossingTime)
        {
            while (ListSplitCrossing.Count <= CrossingIndex)
            {
                ListSplitCrossing.Add(new RaceSplitCrossing());
            }

            RaceSplitCrossing ActiveSplitCrossing = ListSplitCrossing[CrossingIndex];
            if (ActiveSplitCrossing.CrossingCount == 0)
            {
                ActiveSplitCrossing.FirstProgress = CrossingProgress;
                ActiveSplitCrossing.FirstCrossingTime = CrossingTime;
                ActiveSplitCrossing.CrossingCount = 1;
                return;
            }

            if (ActiveSplitCrossing.CrossingCount == 1)
            {
                ActiveSplitCrossing.CrossingCount = 2;
                ShowSplitTime(ActiveSplitCrossing.FirstProgress, ActiveSplitCrossing.FirstCrossingTime, CrossingTime);
            }

            ShowSplitTime(CrossingProgress, CrossingTime, ActiveSplitCrossing.FirstCrossingTime);
        }

        private static void ShowSplitTime(RaceProgress ShownProgress, float OwnCrossingTime, float ComparedCrossingTime)
        {
            if (ShownProgress.IsBot)
            {
                return;
            }

            ShownProgress.SplitTimeGap = OwnCrossingTime - ComparedCrossingTime;
            ShownProgress.SplitTimeShowTimeLeft = SplitTimeShowTime;
        }
    }
}
