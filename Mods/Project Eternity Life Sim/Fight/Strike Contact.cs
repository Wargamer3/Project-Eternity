namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the swing of a Strike reaches its target or a spell leaves the hands of its user, counted down by the encounter from the start of the motion:
    // the Strike deals its damage or the spell takes effect then.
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
