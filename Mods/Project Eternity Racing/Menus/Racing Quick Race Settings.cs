namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The quick race's choices, kept from one quick race to the next while the single player menu is open, as the original's FIQuickRaceSettings.
    /// The location, course and condition are their places in the quick race's lists.
    /// </summary>
    public class RacingQuickRaceSettings
    {
        public BotDifficultyConstants.Difficulties Difficulty;
        public RacingMap.RaceModes RaceMode;
        public int LocationIndex;
        public int CourseIndex;
        public int ConditionIndex;

        public RacingQuickRaceSettings()
        {
            Difficulty = BotDifficultyConstants.Difficulties.Standard;
            RaceMode = RacingMap.RaceModes.Race;
            LocationIndex = 0;
            CourseIndex = 0;
            ConditionIndex = 0;
        }
    }
}
