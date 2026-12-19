using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Where the sounds are heard from, usually the camera: its position and velocity, in the units of the sounds' radii, and the direction of its right side.
    /// A mono sound file placed around the listener is panned by the side it comes from, at constant power; its distance only matters to the cue's attenuation.
    /// </summary>
    public class SoundCueListener
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 Right;

        public SoundCueListener()
        {
            Position = Vector3.Zero;
            Velocity = Vector3.Zero;
            Right = Vector3.UnitX;
        }

        public float GetDistance(Vector3 Location)
        {
            return Vector3.Distance(Position, Location);
        }

        /// <summary>
        /// How far to the right of the listener a sound at Location is heard, from -1, fully left, to 1, fully right.
        /// </summary>
        public float GetPan(Vector3 Location)
        {
            Vector3 SoundDirection = Location - Position;
            float SoundDistance = SoundDirection.Length();
            if (SoundDistance <= 0f)
            {
                return 0f;
            }

            return Math.Min(Math.Max(Vector3.Dot(SoundDirection / SoundDistance, Right), -1f), 1f);
        }
    }
}
