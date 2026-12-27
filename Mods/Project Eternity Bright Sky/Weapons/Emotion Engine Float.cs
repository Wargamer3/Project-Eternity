using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Float operations as the PS2's Emotion Engine FPU does them: add.s, sub.s and mul.s round toward zero instead of to the nearest
    /// value (PCSX2's default EE rounding, chop), div.s rounds to the nearest. The damage chain of CheckDmg relies on it: 15 / 100 x 100
    /// gives 15.000001 on a PC, which rounds up to 16, and 15 on the PS2.
    /// The exact result is taken in double first: products and the sums of damage values fit in it, so only its rounding to float is
    /// changed.
    /// </summary>
    public static class EmotionEngineFloat
    {
        public static float Add(float A, float B)
        {
            return RoundTowardZero((double)A + B);
        }

        public static float Subtract(float A, float B)
        {
            return RoundTowardZero((double)A - B);
        }

        public static float Multiply(float A, float B)
        {
            return RoundTowardZero((double)A * B);
        }

        public static float Divide(float A, float B)
        {
            return A / B;
        }

        private static float RoundTowardZero(double Exact)
        {
            float Rounded = (float)Exact;

            if (Rounded > 0f && Rounded > Exact)
            {
                return GetNearerZero(Rounded);
            }

            if (Rounded < 0f && Rounded < Exact)
            {
                return GetNearerZero(Rounded);
            }

            return Rounded;
        }

        /// <summary>
        /// The float just before a value that is not zero, on the way to zero: its bits less one, whatever its sign.
        /// </summary>
        private static float GetNearerZero(float Value)
        {
            return BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(Value) - 1);
        }
    }
}
