namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Lap and race times, from the native vehicle's checkpoint pass. Once the race starts, each ship still racing counts its lap time and race time.
    /// A completed lap records its time, up to the moment within the frame the ship passed the first checkpoint, and the final lap finishes the ship.
    /// Vampires count no laps.
    /// </summary>
    public class RaceLaps
    {
        private readonly RaceStandings Standings;
        private readonly RaceEnd End;
        /// <summary>
        /// Combat points a ship earns for each lap it completes.
        /// </summary>
        private readonly int LapCombatPoints;

        public RaceLaps(RaceStandings Standings, RaceEnd End, int LapCombatPoints)
        {
            this.Standings = Standings;
            this.End = End;
            this.LapCombatPoints = LapCombatPoints;
        }

        /// <summary>
        /// Call after the standings' update.
        /// </summary>
        public void Update(float DeltaTime)
        {
            if (!Standings.Countdown.IsRacing())
            {
                return;
            }

            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                if (ActiveRaceProgress.IsFinished)
                {
                    continue;
                }

                if (!ActiveRaceProgress.Ship.IsVampire && ActiveRaceProgress.LapsCompleted > ActiveRaceProgress.ListLapTime.Count)
                {
                    CompleteLap(ActiveRaceProgress, DeltaTime);
                }

                if (!ActiveRaceProgress.IsFinished)
                {
                    ActiveRaceProgress.CurrentLapTime += DeltaTime;
                    ActiveRaceProgress.TotalRaceTime += DeltaTime;
                }
            }
        }

        /// <summary>
        /// The next lap starts with the part of the frame spent past the line already taken away, since the whole frame is added after.
        /// </summary>
        private void CompleteLap(RaceProgress LappingProgress, float DeltaTime)
        {
            float TimeBeforeLine = LappingProgress.CheckpointCrossingShare * DeltaTime;

            LappingProgress.ListLapTime.Add(LappingProgress.CurrentLapTime + TimeBeforeLine);
            LappingProgress.AddCombatPoints(LapCombatPoints);
            LappingProgress.CurrentLapTime = -TimeBeforeLine;

            if (LappingProgress.ListLapTime.Count == Standings.NumberOfLaps)
            {
                LappingProgress.TotalRaceTime += TimeBeforeLine;
                End.FinishShip(LappingProgress);
            }
        }
    }
}
