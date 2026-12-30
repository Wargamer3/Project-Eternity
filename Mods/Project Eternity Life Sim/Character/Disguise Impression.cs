namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What someone who looked at a disguise closely makes of it.
    public sealed class DisguiseImpression
    {
        public bool IsRecognized;
        // What they think of the stranger they believe to see.
        public Attitudes Attitude;

        public DisguiseImpression(Attitudes Attitude)
        {
            this.Attitude = Attitude;
        }
    }
}
