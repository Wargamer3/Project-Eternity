using System;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// How far the tree's wind object tilts a leaf card or mesh about its X axis when the game fetches the leaves (82877C00, 82877E18).
    /// Compute sets the amplitude from the SPT's wind settings (82877BA0); the game turns on the object's timed rocking (828639F0) and fetches the leaves
    /// once when it builds the tree, while SpeedTreeRT's clock is still zero, so each card keeps the tilt of its phase at that time.
    /// </summary>
    public sealed class SpeedTreeLeafRocking
    {
        private const float AmplitudeScale = 180f;
        private const float SineOffset = 1f;
        private const float SineBlend = 0.5f;

        public readonly float Amplitude;

        public SpeedTreeLeafRocking(SpeedTreeWindSettings Wind)
        {
            Amplitude = Wind.LeafRockingScale * AmplitudeScale * Wind.LeafRockingAmplitude;
        }

        /// <summary>
        /// The tilt in degrees for a phase: the sine of the phase moved into [0, 1], then spread between minus and plus the amplitude.
        /// </summary>
        public float GetAngle(float Phase)
        {
            float Blend = (Convert.ToSingle(Math.Sin(Phase)) + SineOffset) * SineBlend;
            float Lowest = -Amplitude;
            return (Amplitude - Lowest) * Blend + Lowest;
        }
    }
}
