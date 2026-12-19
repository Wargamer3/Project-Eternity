namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The first ship to make one checkpoint crossing of the race, as the native split time tracker: each later ship compares its time with it.
    /// </summary>
    public class RaceSplitCrossing
    {
        public RaceProgress FirstProgress;
        public float FirstCrossingTime;
        /// <summary>
        /// Ships that made the crossing, counted up to 2: the first ship only learns its lead when the second one crosses.
        /// </summary>
        public int CrossingCount;

        public RaceSplitCrossing()
        {
            FirstProgress = null;
            FirstCrossingTime = 0f;
            CrossingCount = 0;
        }
    }
}
