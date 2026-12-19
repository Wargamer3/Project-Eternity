namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The start of a race, from the native race game info. The countdown runs for CountdownDelay seconds, then the race starts.
    /// Before the start, ships only hover and may charge their brake boost; a charge released before the start is lost.
    /// StartCountdownHud shows the countdown.
    /// </summary>
    public class RaceCountdown
    {
        public enum RaceStates { PreRaceBoost, Racing }

        /// <summary>
        /// Seconds from the start of the countdown to the start of the race.
        /// </summary>
        public const float CountdownDelay = 3.5f;

        private readonly RaceStandings Standings;
        public RaceStates RaceState { get; private set; }
        /// <summary>
        /// Seconds since the countdown started.
        /// </summary>
        public float CountdownTime { get; private set; }

        public RaceCountdown(RaceStandings Standings)
        {
            this.Standings = Standings;

            RaceState = RaceStates.PreRaceBoost;
            CountdownTime = 0f;
        }

        public void Update(float DeltaTime)
        {
            CountdownTime += DeltaTime;
            if (RaceState == RaceStates.PreRaceBoost && CountdownTime >= CountdownDelay)
            {
                StartRace();
            }
        }

        public bool IsRacing()
        {
            return RaceState == RaceStates.Racing;
        }

        private void StartRace()
        {
            RaceState = RaceStates.Racing;
            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                ActiveRaceProgress.Ship.Simulation.HasRaceStarted = true;
            }
        }
    }
}
