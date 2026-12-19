namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A little free flight: for a few seconds the character steers in the air, rises while its controller holds the jump and
    // sinks slowly otherwise.
    public sealed class FlightMotion
    {
        public bool Active { get; private set; }
        public float RemainingSeconds { get; private set; }
        public float RiseUnitsPerSecond { get; private set; }
        public float SinkUnitsPerSecond { get; private set; }
        // Set each frame by whoever controls the character.
        public bool Rising;

        public void Begin(float Seconds, float RiseUnitsPerSecond, float SinkUnitsPerSecond)
        {
            Active = true;
            RemainingSeconds = Seconds;
            this.RiseUnitsPerSecond = RiseUnitsPerSecond;
            this.SinkUnitsPerSecond = SinkUnitsPerSecond;
            Rising = false;
        }

        // The vertical speed the flight holds the character at this step.
        public float GetVerticalSpeed()
        {
            if (Rising)
            {
                return RiseUnitsPerSecond;
            }

            return -SinkUnitsPerSecond;
        }

        public void Advance(float Seconds)
        {
            RemainingSeconds -= Seconds;
            if (RemainingSeconds <= 0f)
            {
                Reset();
            }
        }

        public void Reset()
        {
            Active = false;
            RemainingSeconds = 0f;
            Rising = false;
        }
    }
}
