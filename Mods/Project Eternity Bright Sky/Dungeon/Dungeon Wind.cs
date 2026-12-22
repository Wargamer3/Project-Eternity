using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CWind: the wind the characters' cloths sway in. It blows along one direction at a speed its gust changes each tick: a random walk of at
    /// most a tenth of the speed, held between none and all of it.
    /// </summary>
    public class DungeonWind
    {
        private const float GustRange = 0.2f;
        private const float GustCenter = 0.5f;

        private readonly Random Randomizer;
        private Vector3 Direction;
        private float Velocity;
        private float Gust;

        public DungeonWind(Random Randomizer)
        {
            this.Randomizer = Randomizer;
            Direction = Vector3.Zero;
            Velocity = 0f;
            Gust = (float)Randomizer.NextDouble();
        }

        /// <summary>
        /// GetWindNoise: the wind as it blows this tick.
        /// </summary>
        public Vector3 Force
        {
            get
            {
                return Direction * (Velocity * Gust);
            }
        }

        /// <summary>
        /// SetDir and SetVelocity: the direction needs no unit length.
        /// </summary>
        public void Set(Vector3 NewDirection, float NewVelocity)
        {
            Direction = NewDirection;
            if (Direction.LengthSquared() > 0f)
            {
                Direction.Normalize();
            }

            Velocity = NewVelocity;
        }

        public void Step()
        {
            Gust = MathHelper.Clamp(Gust + GustRange * ((float)Randomizer.NextDouble() - GustCenter), 0f, 1f);
        }
    }
}
