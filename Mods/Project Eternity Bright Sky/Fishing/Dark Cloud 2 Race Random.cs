namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The numbers of a fish race (gyoracesim.cpp's irn55, init_rnd and what draws from them): a subtractive generator, so the same entrants always swim the
    /// same race.
    /// </summary>
    public class DarkCloud2RaceRandom
    {
        private const int Modulus = 1000000000;
        private const int StateCount = 56;
        private const int LastState = 55;
        private const int FirstLag = 24;
        private const int NormalSamples = 12;

        private readonly int[] ArrayState;
        private int NextState;

        /// <summary>
        /// init_rnd. The seed is kept below the generator's modulus, where every number it gives stays.
        /// </summary>
        public DarkCloud2RaceRandom(uint Seed)
        {
            ArrayState = new int[StateCount];
            int Value = (int)(Seed % Modulus);
            int Next = 1;
            ArrayState[LastState] = Value;
            for (int S = 1; S < LastState; ++S)
            {
                int Place = 21 * S % LastState;
                ArrayState[Place] = Next;
                Next = Value - Next;
                if (Next < 0)
                {
                    Next += Modulus;
                }

                Value = ArrayState[Place];
            }

            Refill();
            Refill();
            Refill();
            NextState = LastState;
        }

        /// <summary>
        /// irn55.
        /// </summary>
        private void Refill()
        {
            for (int S = 1; S <= LastState; ++S)
            {
                int Other = S - FirstLag;
                if (S <= FirstLag)
                {
                    Other = S + LastState - FirstLag;
                }

                int Value = ArrayState[S] - ArrayState[Other];
                if (Value < 0)
                {
                    Value += Modulus;
                }

                ArrayState[S] = Value;
            }
        }

        /// <summary>
        /// irnd.
        /// </summary>
        public int GetNumber()
        {
            ++NextState;
            if (NextState > LastState)
            {
                Refill();
                NextState = 1;
            }

            return ArrayState[NextState];
        }

        /// <summary>
        /// nrnd: near 0 most of the time, from -6 to 6.
        /// </summary>
        public float GetNormal()
        {
            float Total = 0f;
            for (int S = 0; S < NormalSamples; ++S)
            {
                Total += GetNumber() / (float)Modulus;
            }

            return Total - NormalSamples / 2;
        }

        /// <summary>
        /// GetRandomNumber: around Mean, seldom farther from it than Range.
        /// </summary>
        public float GetAround(float Mean, float Range)
        {
            return Mean + GetNormal() * (Range / 3f);
        }

        /// <summary>
        /// rand_prob.
        /// </summary>
        public bool IsChanceMet(int Percent)
        {
            return (GetNumber() >> 12) % 100 < Percent;
        }
    }
}
