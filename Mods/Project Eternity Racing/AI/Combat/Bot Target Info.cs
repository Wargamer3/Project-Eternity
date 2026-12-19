namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a bot knows of another ship it may shoot: whether it last saw it, and when it looks again.
    /// </summary>
    public class BotTargetInfo
    {
        public readonly RaceProgress TargetProgress;
        public bool IsVisible = false;
        /// <summary>
        /// Combat time, in seconds, at which the bot checks again whether it sees the target.
        /// </summary>
        public float NextVisibilityCheckTime = 0f;

        public BotTargetInfo(RaceProgress TargetProgress)
        {
            this.TargetProgress = TargetProgress;
        }
    }
}
