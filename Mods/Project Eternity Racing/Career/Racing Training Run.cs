namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The training the player chose in a series' menu: Play All races the series' events in order, any other entry its one event.
    /// The original's cup goes through its events with FICupModeInfo.NextEvent; how its menu tells Play All from one event was not found
    /// in default.xex, so one event ends with its race.
    /// </summary>
    public class RacingTrainingRun
    {
        public readonly RacingTrainingCatalog Catalog;
        public readonly RacingTrainingSeries Series;
        public readonly bool IsPlayingAll;
        public int EventIndex;

        public RacingTrainingRun(RacingTrainingCatalog Catalog, RacingTrainingSeries Series, int EventIndex, bool IsPlayingAll)
        {
            this.Catalog = Catalog;
            this.Series = Series;
            this.EventIndex = EventIndex;
            this.IsPlayingAll = IsPlayingAll;
        }

        public RacingCareerEvent GetCurrentEvent()
        {
            return Series.ListEvent[EventIndex];
        }

        public RacingTutorial GetCurrentTutorial()
        {
            return Catalog.DicTutorialByKey[GetCurrentEvent().TutorialKey];
        }

        public RacingTrainingLoadingScene GetCurrentLoadingScene()
        {
            return Catalog.DicLoadingSceneByKey[GetCurrentTutorial().LoadingSceneKey];
        }

        public BotDifficultyConstants.Difficulties GetEventDifficulty()
        {
            return GetCurrentEvent().GetDifficulty(Series.Difficulty);
        }

        public float GetEventDifficultyBlending()
        {
            return GetCurrentEvent().GetDifficultyBlending(Series.Difficulty);
        }

        public bool HasNextEvent()
        {
            return IsPlayingAll && EventIndex < Series.ListEvent.Count - 1;
        }

        public void StartNextEvent()
        {
            ++EventIndex;
        }
    }
}
