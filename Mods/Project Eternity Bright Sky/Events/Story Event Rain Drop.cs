using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A drop of an event's rain (CRainDrop): it falls with the places it was at on the last ticks behind it.
    /// </summary>
    public class StoryEventRainDrop
    {
        public const int TrailCount = 8;

        private const float FallSpeed = -15f;
        private const float DriftSpeed = 2f;
        private const float RestartHeight = -100f;

        public readonly Vector3[] ArrayPosition;
        private readonly bool IsFar;
        private Vector3 Speed;

        public StoryEventRainDrop(bool IsFar)
        {
            this.IsFar = IsFar;
            ArrayPosition = new Vector3[TrailCount];
            Speed = Vector3.Zero;
        }

        public void Start(Vector3 Position, Random Random)
        {
            for (int P = 0; P < TrailCount; ++P)
            {
                ArrayPosition[P] = Position;
            }

            Speed = new Vector3(((float)Random.NextDouble() * 2f - 1f) * DriftSpeed, FallSpeed, ((float)Random.NextDouble() * 2f - 1f) * DriftSpeed);
        }

        /// <summary>
        /// Moves the drop; true once it is to fall again from the sky: a far one as it lands, a near one well under the ground.
        /// </summary>
        public bool Step()
        {
            Move();
            if (IsFar)
            {
                return ArrayPosition[0].Y < 0f;
            }

            // CRain::Step moves the near drops twice as long as they are over the ground.
            if (ArrayPosition[0].Y >= 0f || ArrayPosition[0].Y < RestartHeight)
            {
                Move();
            }

            return ArrayPosition[0].Y < RestartHeight;
        }

        private void Move()
        {
            for (int P = TrailCount - 1; P > 0; --P)
            {
                ArrayPosition[P] = ArrayPosition[P - 1];
            }

            ArrayPosition[0] += Speed;
        }
    }
}
