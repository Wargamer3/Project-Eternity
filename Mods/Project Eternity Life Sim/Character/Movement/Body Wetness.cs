using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The water on a body: where it last dipped, and under it what is left of an earlier bath or of the rain, which wets all of it.
    /// </summary>
    public sealed class BodyWetness
    {
        // How long a soaked body takes to dry, in seconds.
        public const float DrySeconds = 60f;
        // Higher than any body.
        private const float WholeBody = 100000f;
        // How much heavier the heaviest rain makes the clothes each second.
        private const float RainPace = 0.05f;
        // The least the rain still wets under thick leaves.
        private const float LeastRain = 0.4f;

        // How high the water came above the feet, in world units, and how much is left of it: 1 is soaked, 0 dry.
        public float Line { get; private set; }
        public float Amount { get; private set; }
        // The same for the earlier water.
        public float DampLine { get; private set; }
        public float Dampness { get; private set; }

        // How much water drips from the body.
        public float GetMost()
        {
            return Math.Max(Amount, Dampness);
        }

        // How high the body is wet enough to drip, in world units above the feet.
        public float GetDripLine()
        {
            if (Amount >= Dampness)
            {
                return Line;
            }

            return DampLine;
        }

        public void Dip(float SurfaceAboveFeet)
        {
            if (Amount < 1f && SurfaceAboveFeet < Line)
            {
                // Back in the water, not as deep: what is higher goes on drying.
                if (Amount > Dampness)
                {
                    DampLine = Line;
                    Dampness = Amount;
                }

                Line = SurfaceAboveFeet;
            }

            Line = Math.Max(Line, SurfaceAboveFeet);
            Amount = 1f;
        }

        // Rain: 1 for the heaviest. OpenShare: what the leaves above let through.
        public void TakeRain(float Rain, float OpenShare, float Seconds)
        {
            if (DampLine < WholeBody)
            {
                if (Dampness > Amount)
                {
                    Line = DampLine;
                    Amount = Dampness;
                }

                DampLine = WholeBody;
                Dampness = 0f;
            }

            float Most = LeastRain + (1f - LeastRain) * OpenShare;
            if (Dampness < Most)
            {
                Dampness = Math.Min(Most, Dampness + Seconds * Rain * RainPace * OpenShare);
            }
        }

        public void Dry(float Seconds)
        {
            Amount = Math.Max(0f, Amount - Seconds / DrySeconds);
            if (Amount <= 0f)
            {
                Line = 0f;
            }

            Dampness = Math.Max(0f, Dampness - Seconds / DrySeconds);
            if (Dampness <= 0f)
            {
                DampLine = 0f;
            }
        }
    }
}
