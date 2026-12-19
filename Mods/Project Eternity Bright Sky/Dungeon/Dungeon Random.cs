namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The linear congruential generator Dark Cloud builds its floors with, so a seed gives the same floor.
    /// </summary>
    public class DungeonRandom
    {
        private uint State;

        public DungeonRandom(int Seed)
        {
            State = (uint)Seed;
        }

        public int Next()
        {
            State = State * 1103515245u + 12345u;
            return (int)(State & 0x7FFFFFFFu);
        }

        /// <summary>
        /// A number from 0 to Count - 1, drawn the way the game scales its random numbers.
        /// </summary>
        public int GetRange(int Count)
        {
            return (int)(Count * (float)Next() / 2147483648f);
        }

        /// <summary>
        /// True with the given chance, in percent, the way the game rolls its chances.
        /// </summary>
        public bool Roll(float Chance)
        {
            return 100f * Next() / 2147483648f <= Chance;
        }

        /// <summary>
        /// ScaledRand of a number already drawn: Range x Draw / 2^31 in single precision, multiplied first as the game does.
        /// </summary>
        public static float Scale(float Range, int Draw)
        {
            return Range * (float)Draw / 2147483648f;
        }

        /// <summary>
        /// A float from 0 to 1.
        /// </summary>
        public float GetUnit()
        {
            return Next() / 2147483648f;
        }
    }
}
