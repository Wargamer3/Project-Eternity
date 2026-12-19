using System;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A value of CSpeedWind that follows its target at the wind's response (four floats at +0xCC, +0xDC, +0xEC and +0xFC of the wind object):
    /// the strength and each axis of the direction. The limiter bounds how fast the step itself may change from one update to the next.
    /// </summary>
    public sealed class SpeedTreeWindResponse
    {
        private const float LongestStep = 0.03f;

        public float Target;
        public float Current;
        public float LastChange;
        public float LastStep;

        /// <summary>
        /// Moves Current toward Target (828608D0). Steps longer than 0.03 s count as 0.03 s.
        /// </summary>
        public void Update(float Step, float Response, float ResponseLimiter)
        {
            if (Step > LongestStep)
            {
                Step = LongestStep;
            }

            float Change = (Target - Current) * (Step * Response);
            if (ResponseLimiter != 0f)
            {
                if (Math.Abs(Change) > Math.Abs(LastChange) && Step > 0f && LastStep > 0f)
                {
                    float Acceleration = Change / Step - LastChange / LastStep;
                    if (Acceleration < -ResponseLimiter)
                    {
                        Acceleration = -ResponseLimiter;
                    }

                    if (Acceleration > ResponseLimiter)
                    {
                        Acceleration = ResponseLimiter;
                    }

                    Change = Acceleration * Step + LastChange;
                }

                LastChange = Change;
                LastStep = Step;
            }

            Current = Current + Change;
        }
    }
}
