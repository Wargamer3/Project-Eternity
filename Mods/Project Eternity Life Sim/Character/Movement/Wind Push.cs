using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How fast the wind slides a standing body. The wind pushes with its drag, ½ × air density × drag coefficient × front area × speed²,
    /// and the feet hold with their grip, friction × mass × gravity. Below the wind speed where the two are equal, nothing moves.
    /// Above it, the body slides until the wind relative to it no longer beats the grip, at the wind speed less that threshold.
    /// </summary>
    public static class WindPush
    {
        // Air at sea level, in kg/m³.
        const float AirDensity = 1.2f;
        const float DragCoefficient = 1f;
        // The front of a standing adult, in m².
        const float BodyFrontArea = 0.7f;
        // An adult, in kg.
        const float BodyMass = 60f;
        // Shoes on ground.
        const float GroundFriction = 0.6f;
        const float Gravity = 9.81f;

        // The wind speed, in meters per second, whose drag equals the grip of the feet: about 29 m/s, 105 km/h.
        static readonly float GripWindSpeed = MathF.Sqrt(2f * GroundFriction * BodyMass * Gravity / (AirDensity * DragCoefficient * BodyFrontArea));

        // The sliding speed, in units per second, a wind in meters per second gives a standing body. Zero below the grip of the feet.
        public static Vector2 GetSlideVelocity(Vector2 Wind)
        {
            float WindSpeed = Wind.Length();
            if (WindSpeed <= GripWindSpeed)
            {
                return Vector2.Zero;
            }

            return Wind / WindSpeed * (WindSpeed - GripWindSpeed) * PracticeMath.UnitsPerMeter;
        }
    }
}
