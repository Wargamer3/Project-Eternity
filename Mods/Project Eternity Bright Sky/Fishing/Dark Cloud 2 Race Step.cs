namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where a fish is at a step of its race (grRACE_PROGRESS).
    /// </summary>
    public class DarkCloud2RaceStep
    {
        public enum States { None, Swim, Battle, Goal }

        /// <summary>
        /// The distance swum: 8 a lap.
        /// </summary>
        public float Position;

        /// <summary>
        /// Its lane from 0, between two of them while it changes.
        /// </summary>
        public float Lane;
        public States State;

        public DarkCloud2RaceStep()
        {
            Position = 0f;
            Lane = 0f;
            State = States.None;
        }
    }
}
