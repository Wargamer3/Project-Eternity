namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A character a test run sent somewhere: where they stood and the errand to take back.
    public sealed class LogicErrand
    {
        public readonly PlayerCharacter Walker;
        public readonly PlaytestReturn Return;
        public readonly AIObjective Errand;

        public LogicErrand(PlayerCharacter Walker, AIObjective Errand)
        {
            this.Walker = Walker;
            this.Errand = Errand;
            Return = new PlaytestReturn(Walker);
        }
    }
}
