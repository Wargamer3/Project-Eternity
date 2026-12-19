using System;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A bulge around the base of a branch, like a root flare: centered at Angle around the branch (radians),
    /// spreading RadialInfluence radians to each side and Length along the branch, pushing the surface out by up to Distance.
    /// </summary>
    public sealed class SpeedTreeFlare
    {
        private const float Pi = 3.1415927f;
        private const float TwoPi = 6.2831855f;

        public float Angle;
        public float RadialInfluence;
        public float RadialExponent;
        public float Length;
        public float LengthExponent;
        public float Distance;

        /// <summary>
        /// How far the flare pushes a ring vertex out (8286FBE0), as a share of the section's radius: none outside its angle or past its length,
        /// otherwise Distance faded by the angle from its center and by the distance along the branch, each raised to its exponent.
        /// </summary>
        public float GetPush(float AroundAngle, float SectionPosition)
        {
            float VertexAngle = AroundAngle;
            float FlareAngle = Angle;
            float AngleDistance = Math.Abs(VertexAngle - FlareAngle);
            if (!(AngleDistance <= Pi))
            {
                if (VertexAngle >= FlareAngle)
                {
                    FlareAngle = TwoPi + FlareAngle;
                }
                else
                {
                    VertexAngle = TwoPi + VertexAngle;
                }
            }

            AngleDistance = Math.Abs(VertexAngle - FlareAngle);
            if (!(AngleDistance < RadialInfluence))
            {
                return 0f;
            }

            float RemainingLength = Length - SectionPosition;
            if (!(RemainingLength > 0f))
            {
                return 0f;
            }

            float RadialFade = Convert.ToSingle(Math.Pow(1f - AngleDistance / RadialInfluence, RadialExponent));
            float LengthFade = Convert.ToSingle(Math.Pow(RemainingLength / Length, LengthExponent));
            return (Distance * RadialFade) * LengthFade;
        }
    }
}
