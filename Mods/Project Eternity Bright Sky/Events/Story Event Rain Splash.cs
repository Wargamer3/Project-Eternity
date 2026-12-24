using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A point of water that jumps from where the rain falls (CParticle), until it is back at the height it left.
    /// </summary>
    public class StoryEventRainSplash
    {
        private const float FallAcceleration = -0.5f;

        public Vector3 Position;
        public bool IsActive;
        private Vector3 Speed;
        private float StartHeight;

        public StoryEventRainSplash()
        {
            Position = Vector3.Zero;
            IsActive = false;
            Speed = Vector3.Zero;
            StartHeight = 0f;
        }

        public void Start(Vector3 NewPosition, Vector3 NewSpeed)
        {
            IsActive = true;
            Position = NewPosition;
            Speed = NewSpeed;
            StartHeight = NewPosition.Y;
        }

        /// <summary>
        /// True on the tick it ends.
        /// </summary>
        public bool Step()
        {
            if (!IsActive)
            {
                return false;
            }

            if (Position.Y < StartHeight)
            {
                IsActive = false;
                return true;
            }

            Speed.Y += FallAcceleration;
            Position += Speed;
            return false;
        }
    }
}
