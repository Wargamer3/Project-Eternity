namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A tutorial tip during a race: how many of its events came, and once the occurrence it waits for came, the delay left before it shows.
    /// A tip shows once.
    /// </summary>
    public class RaceTutorialTip
    {
        public readonly RacingTutorialAction Action;
        public int TriggerCount;
        public bool IsWaitingForDelay;
        public float DelayLeft;
        public bool HasShown;

        public RaceTutorialTip(RacingTutorialAction Action)
        {
            this.Action = Action;
            TriggerCount = 0;
            IsWaitingForDelay = false;
            DelayLeft = 0f;
            HasShown = false;
        }
    }
}
