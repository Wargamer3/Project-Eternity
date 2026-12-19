using System;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The random numbers SpeedTreeRT draws while it grows a tree: Newran's minimal standard generator (16807 modulo 2^31 - 1,
    /// kept as a double) behind a shuffle table of 128 values. The game keeps a single one for every tree and reseeds it per tree.
    /// </summary>
    public sealed class SpeedTreeRandom
    {
        private const int ShuffleSize = 128;
        private const int Multiplier = 16807;
        private const int Modulus = 2147483647;
        private const int SchrageQuotient = 127773;
        private const float RawScale = 4.656613e-10f;
        private const double FractionScale = 2147483648.0;
        private const int DefaultSeed = 12345;

        private readonly float[] ArrayShuffle;
        private double Seed;
        private bool IsSeeded;

        public SpeedTreeRandom()
        {
            ArrayShuffle = new float[ShuffleSize];
            Reseed(-1);
        }

        /// <summary>
        /// Seeds as the game's tree generator does: a seed above 1 is used as is and 1 or below becomes 1.
        /// With -1 it seeds from 1 / 12345 the first time, then from 1 / a number drawn from its own sequence
        /// (the game's generator fails if that number is 1 or below).
        /// </summary>
        public void Reseed(int NewSeed)
        {
            if (NewSeed != -1)
            {
                if (NewSeed <= 1)
                {
                    NewSeed = 1;
                }

                SetIntegerSeed(NewSeed);
                IsSeeded = true;
                return;
            }

            int DrawnSeed = DefaultSeed;
            if (IsSeeded)
            {
                float DrawnValue = GetUniform(0f, 2147483648f);
                DrawnSeed = int.MaxValue;
                if (DrawnValue < 2147483648f)
                {
                    DrawnSeed = Convert.ToInt32(Math.Truncate(DrawnValue));
                }
            }

            SetFractionSeed(1.0 / DrawnSeed);
            IsSeeded = true;
        }

        /// <summary>
        /// A number between Minimum and Maximum, in single precision as the game computes it.
        /// </summary>
        public float GetUniform(float Minimum, float Maximum)
        {
            float Range = Maximum - Minimum;
            float Scaled = GetNext() * Range;
            return Scaled + Minimum;
        }

        /// <summary>
        /// The next number in [0, 1): a raw draw picks a slot of the shuffle table, whose value is returned and replaced by another raw draw.
        /// </summary>
        public float GetNext()
        {
            float SlotDraw = GetRaw() * ShuffleSize;
            int Slot = Convert.ToInt32(Math.Truncate(SlotDraw));
            float Result = ArrayShuffle[Slot];
            ArrayShuffle[Slot] = GetRaw();
            return Result;
        }

        private void SetIntegerSeed(int NewSeed)
        {
            Seed = NewSeed;
            FillShuffle();
        }

        private void SetFractionSeed(double Fraction)
        {
            Seed = Convert.ToInt32(Math.Truncate(Fraction * FractionScale));
            FillShuffle();
        }

        private void FillShuffle()
        {
            for (int S = 0; S < ShuffleSize; ++S)
            {
                ArrayShuffle[S] = GetRaw();
            }
        }

        /// <summary>
        /// One step of the minimal standard generator by Schrage's method, the new seed scaled to [0, 1) in single precision.
        /// </summary>
        private float GetRaw()
        {
            int CurrentSeed = Convert.ToInt32(Math.Truncate(Seed));
            int High = CurrentSeed / SchrageQuotient;
            long NextSeed = Convert.ToInt64(CurrentSeed) * Multiplier - Convert.ToInt64(High) * Modulus;
            if (NextSeed <= 0)
            {
                NextSeed += Modulus;
            }

            Seed = Convert.ToInt32(NextSeed);
            float SingleSeed = Convert.ToSingle(Seed);
            return SingleSeed * RawScale;
        }
    }
}
