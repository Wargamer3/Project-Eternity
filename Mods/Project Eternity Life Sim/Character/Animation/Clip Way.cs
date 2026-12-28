using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far a clip carries the body it is authored on, and how much of that way is done at each moment of it, as its script in Tools/Blender prints it.
    public sealed class ClipWay
    {
        // The body the clips are authored on measures this much in its model.
        public const float BodyUnitsPerMeter = 20.88f;

        private readonly float Meters;
        private readonly float StepSeconds;
        // The share of the way done after each step.
        private readonly List<float> ListShare;

        public ClipWay(float Meters, float StepSeconds, List<float> ListShare)
        {
            this.Meters = Meters;
            this.StepSeconds = StepSeconds;
            this.ListShare = ListShare;
        }

        public float GetUnits(float BodyScale)
        {
            return Meters * BodyUnitsPerMeter * BodyScale;
        }

        // The moment of the clip at which this share of the way is done.
        public float GetSeconds(float Share)
        {
            for (int S = 1; S < ListShare.Count; S++)
            {
                if (ListShare[S] >= Share && ListShare[S] > ListShare[S - 1])
                {
                    float StepShare = (Share - ListShare[S - 1]) / (ListShare[S] - ListShare[S - 1]);
                    return (S - 1 + Math.Clamp(StepShare, 0f, 1f)) * StepSeconds;
                }
            }

            return (ListShare.Count - 1) * StepSeconds;
        }

        public float GetShare(float Seconds)
        {
            float Steps = Math.Clamp(Seconds / StepSeconds, 0f, ListShare.Count - 1f);
            int Step = Math.Min(ListShare.Count - 2, Convert.ToInt32(MathF.Floor(Steps)));
            return ListShare[Step] + (ListShare[Step + 1] - ListShare[Step]) * (Steps - Step);
        }

        // How fast the clip carries the body at that moment, in units per second.
        public float GetSpeed(float Seconds, float BodyScale)
        {
            float HalfStep = StepSeconds * .5f;
            return (GetShare(Seconds + HalfStep) - GetShare(Seconds - HalfStep)) / StepSeconds * GetUnits(BodyScale);
        }
    }
}
