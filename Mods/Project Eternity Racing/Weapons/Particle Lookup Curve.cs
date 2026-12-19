using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A particle curve sampled into a table, as the original game's particle modules keep them. The table's samples are evenly spaced
    /// from its start time, at the time scale samples per unit of a particle's relative time. Values between samples are interpolated,
    /// and times outside the table keep its first or last sample.
    /// </summary>
    public class ParticleLookupCurve
    {
        private readonly Vector3[] ArraySample;
        private readonly float TimeScale;
        private readonly float StartTime;

        public ParticleLookupCurve(Vector3[] ArraySample, float TimeScale, float StartTime)
        {
            this.ArraySample = ArraySample;
            this.TimeScale = TimeScale;
            this.StartTime = StartTime;
        }

        public Vector3 GetValue(float RelativeTime)
        {
            float SamplePosition = (RelativeTime - StartTime) * TimeScale;
            int LastSampleIndex = ArraySample.Length - 1;
            if (SamplePosition <= 0f)
            {
                return ArraySample[0];
            }

            if (SamplePosition >= LastSampleIndex)
            {
                return ArraySample[LastSampleIndex];
            }

            int SampleIndex = (int)SamplePosition;

            return Vector3.Lerp(ArraySample[SampleIndex], ArraySample[SampleIndex + 1], SamplePosition - SampleIndex);
        }
    }
}
