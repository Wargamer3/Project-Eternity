using System;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The C runtime's rand(), which SpeedTreeRT uses beside its own generator.
    /// The tree seeds it with srand() before growing, from a value of the SPT.
    /// </summary>
    public sealed class SpeedTreeCrtRandom
    {
        private const int Multiplier = 214013;
        private const int Increment = 2531011;
        private const float MaximumValue = 32767f;

        private int HeldValue;

        public SpeedTreeCrtRandom()
        {
            HeldValue = 1;
        }

        public void Seed(int NewSeed)
        {
            HeldValue = NewSeed;
        }

        public int GetNext()
        {
            HeldValue = unchecked(HeldValue * Multiplier + Increment);
            return (HeldValue >> 16) & 0x7fff;
        }

        /// <summary>
        /// A number between Minimum and Maximum from rand() / 32767, in single precision as the game computes it.
        /// </summary>
        public float GetUniform(float Minimum, float Maximum)
        {
            float Range = Maximum - Minimum;
            float Fraction = Convert.ToSingle(GetNext()) / MaximumValue;
            float Scaled = Fraction * Range;
            return Scaled + Minimum;
        }
    }
}
