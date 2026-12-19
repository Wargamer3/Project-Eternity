using System;
using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One of CSpeedWind's four oscillators (0x24 bytes at +4, +0x28, +0x4C and +0x70 of the wind object): an angle range and a speed range the wind's
    /// strength picks between, a phase the speed advances, and one swing per matrix or leaf angle, each offset by its index along the sine.
    /// </summary>
    public sealed class SpeedTreeWindOscillator
    {
        private const float DefaultLowAngle = 10f;
        private const float DefaultHighAngle = 4f;
        private const float DefaultLowSpeed = 0.01f;
        private const float DefaultHighSpeed = 0.3f;

        public float LowAngle;
        public float HighAngle;
        public float LowSpeed;
        public float HighSpeed;
        public float Phase;
        public readonly List<float> ListAngle;

        public SpeedTreeWindOscillator()
        {
            LowAngle = DefaultLowAngle;
            HighAngle = DefaultHighAngle;
            LowSpeed = DefaultLowSpeed;
            HighSpeed = DefaultHighSpeed;
            ListAngle = new List<float>();
        }

        /// <summary>
        /// One swing per matrix or leaf angle, all at zero (82862E10 from SetQuantities).
        /// </summary>
        public void SetCount(int Count)
        {
            ListAngle.Clear();
            for (int A = 0; A < Count; ++A)
            {
                ListAngle.Add(0f);
            }
        }

        public void SetRanges(float NewLowAngle, float NewHighAngle, float NewLowSpeed, float NewHighSpeed)
        {
            LowAngle = NewLowAngle;
            HighAngle = NewHighAngle;
            LowSpeed = NewLowSpeed;
            HighSpeed = NewHighSpeed;
        }

        /// <summary>
        /// Advances the phase by the speed the strength picks, then sets each swing to the sine of its index plus the phase times the picked angle (82860DB0).
        /// </summary>
        public void Update(float Step, float Strength)
        {
            float Speed = (HighSpeed - LowSpeed) * Strength + LowSpeed;
            float Amplitude = (HighAngle - LowAngle) * Strength + LowAngle;
            Phase = Speed * Step + Phase;
            for (int A = 0; A < ListAngle.Count; ++A)
            {
                float Swing = Convert.ToSingle(Math.Sin(Convert.ToSingle(A) + Phase));
                ListAngle[A] = Swing * Amplitude;
            }
        }
    }
}
