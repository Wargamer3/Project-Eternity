using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The movement from one key to the next, as the smooth movements beside it see it. A position or a scale uses the three numbers of a speed,
    /// a rotation its turn around each axis in degrees, a single number only X. Speeds are per frame.
    /// </summary>
    public readonly struct SceneKeyMovement
    {
        // A key passed by two smooth movements is never faster than this many times the slower one, so neither goes past its keys.
        private const float LargestSpeedRatio = 3;
        // 0 when nothing moves to the key: it is the first one, or a cut.
        public readonly int FrameCount;
        private readonly Vector3 AverageSpeed;
        private readonly SceneKeyEasing.Easings Easing;

        public SceneKeyMovement(Vector3 Change, int FrameCount, SceneKeyEasing.Easings Easing)
        {
            this.FrameCount = FrameCount;
            this.Easing = Easing;
            AverageSpeed = Change / FrameCount;
        }

        /// <summary>
        /// The speed on the key between two movements, at least one of them smooth. Two smooth movements share a speed between theirs, slower the more
        /// the second one turns back. A smooth movement takes the speed of another kind beside it, and stops where nothing follows it.
        /// </summary>
        public static Vector3 GetPassingSpeed(SceneKeyMovement MovementBefore, SceneKeyMovement MovementAfter)
        {
            if (MovementBefore.FrameCount == 0 || MovementAfter.FrameCount == 0)
            {
                return Vector3.Zero;
            }

            if (MovementBefore.Easing != SceneKeyEasing.Easings.Smooth)
            {
                return MovementBefore.AverageSpeed * SceneKeyEasing.GetEndSpeed(MovementBefore.Easing);
            }

            if (MovementAfter.Easing != SceneKeyEasing.Easings.Smooth)
            {
                return MovementAfter.AverageSpeed * SceneKeyEasing.GetStartSpeed(MovementAfter.Easing);
            }

            float SpeedBefore = MovementBefore.AverageSpeed.Length();
            float SpeedAfter = MovementAfter.AverageSpeed.Length();
            if (SpeedBefore == 0 || SpeedAfter == 0)
            {
                return Vector3.Zero;
            }

            // The shorter movement weighs more: its speed is the closest to the one on the key.
            Vector3 PassingSpeed = Vector3.Lerp(MovementBefore.AverageSpeed, MovementAfter.AverageSpeed, MovementBefore.FrameCount / Convert.ToSingle(MovementBefore.FrameCount + MovementAfter.FrameCount));
            float LargestSpeed = LargestSpeedRatio * Math.Min(SpeedBefore, SpeedAfter);
            float SpeedOnKey = PassingSpeed.Length();
            if (SpeedOnKey > LargestSpeed)
            {
                PassingSpeed *= LargestSpeed / SpeedOnKey;
            }

            float SameDirection = Vector3.Dot(MovementBefore.AverageSpeed, MovementAfter.AverageSpeed) / (SpeedBefore * SpeedAfter);
            return PassingSpeed * Math.Clamp(1 + SameDirection, 0, 1);
        }
    }
}
