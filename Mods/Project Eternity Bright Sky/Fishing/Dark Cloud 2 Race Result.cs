namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish's place in the last race (GYORACE_RESULT). RivalNumber is its line among the rivals of its class, NoRival for the player's.
    /// </summary>
    public class DarkCloud2RaceResult
    {
        public const int NoRival = -1;

        public readonly string Name;

        /// <summary>
        /// In 60ths of a second.
        /// </summary>
        public readonly float Time;
        public readonly int RivalNumber;
        public readonly int RaceClass;

        public DarkCloud2RaceResult(string Name, float Time, int RivalNumber, int RaceClass)
        {
            this.Name = Name;
            this.Time = Time;
            this.RivalNumber = RivalNumber;
            this.RaceClass = RaceClass;
        }
    }
}
