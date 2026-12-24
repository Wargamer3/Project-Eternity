using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A ring that opens on the ground where a drop fell (CRipple).
    /// </summary>
    public class StoryEventRainRipple
    {
        private const float GroundHeight = 5f;
        private const float MinimumSize = 8f;
        private const float MaximumSize = 12f;
        private const int MinimumLife = 20;
        private const int MaximumLife = 40;
        private const float StartAlpha = 40f;

        public Vector3 Position;
        private float FullSize;
        private int Life;
        private int Age;

        public StoryEventRainRipple()
        {
            Position = Vector3.Zero;
            FullSize = 0f;
            Life = 1;
            Age = 0;
        }

        /// <summary>
        /// How wide the ring is, and its alpha over 128.
        /// </summary>
        public float Size
        {
            get
            {
                return FullSize * Age / Life;
            }
        }

        public float Alpha
        {
            get
            {
                return (Life - Age) * StartAlpha / Life;
            }
        }

        public void Start(Vector3 NewPosition, Random Random)
        {
            Position = new Vector3(NewPosition.X, GroundHeight, NewPosition.Z);
            FullSize = MinimumSize + (float)Random.NextDouble() * (MaximumSize - MinimumSize);
            Life = Random.Next(MinimumLife, MaximumLife);
            Age = 0;
        }

        /// <summary>
        /// True on the tick it ends.
        /// </summary>
        public bool Step()
        {
            ++Age;
            return Age >= Life;
        }
    }
}
