namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the swing of a Strike reaches its target, counted down by the encounter from the start of the swing: the Strike deals its damage then.
    public sealed class StrikeContact
    {
        public double SecondsLeft;

        public StrikeContact(double SecondsLeft)
        {
            this.SecondsLeft = SecondsLeft;
        }

        public bool IsReached()
        {
            return SecondsLeft <= 0d;
        }
    }
}
