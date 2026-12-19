namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A pilot's results in a series the player races, the cup part of the original's FIPlayerReplicationInfo: the points of the series so far
    /// (m_iCupTotalPoints), the points of the last event (m_iCupEventPoints), and the combat points of the series so far. A pilot is known by its name
    /// from event to event, as the maps name their bots the same. The pilot's craft is the one of its last event, which the podium shows.
    /// </summary>
    public class RacingCareerSeriesPilot
    {
        public readonly string Name;
        public readonly bool IsBot;
        public RacingCraft PilotCraft;
        public int SeriesPoints;
        public int EventPoints;
        public int SeriesCombatPoints;

        public RacingCareerSeriesPilot(string Name, bool IsBot, RacingCraft PilotCraft)
        {
            this.Name = Name;
            this.IsBot = IsBot;
            this.PilotCraft = PilotCraft;
            SeriesPoints = 0;
            EventPoints = 0;
            SeriesCombatPoints = 0;
        }

        public void AddEventResult(int PlacePoints, int CombatPoints)
        {
            EventPoints = PlacePoints;
            SeriesPoints += PlacePoints;
            SeriesCombatPoints += CombatPoints;
        }

        /// <summary>
        /// The series points before the last event, from which the series standings count up.
        /// </summary>
        public int GetPreviousSeriesPoints()
        {
            return SeriesPoints - EventPoints;
        }

        /// <summary>
        /// FIPlayerReplicationInfo.HasMorePointsThan: more series points, then on a tie more combat points, then a player before a bot,
        /// then more points before the last event.
        /// </summary>
        public bool HasMorePointsThan(RacingCareerSeriesPilot OtherPilot)
        {
            if (SeriesPoints != OtherPilot.SeriesPoints)
            {
                return SeriesPoints > OtherPilot.SeriesPoints;
            }

            if (SeriesCombatPoints != OtherPilot.SeriesCombatPoints)
            {
                return SeriesCombatPoints > OtherPilot.SeriesCombatPoints;
            }

            if (IsBot != OtherPilot.IsBot)
            {
                return !IsBot;
            }

            return GetPreviousSeriesPoints() > OtherPilot.GetPreviousSeriesPoints();
        }
    }
}
