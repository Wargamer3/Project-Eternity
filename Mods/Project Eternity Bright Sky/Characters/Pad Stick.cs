using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A pad's sticks, the first one's unless another is named, for what the arrow keys can only do all the way: walking slowly or in any direction, and turning the camera.
    /// </summary>
    public static class PadStick
    {
        /// <summary>
        /// The left stick, right and up, no longer than 1, or zero at rest or without a pad.
        /// </summary>
        public static Vector2 GetMove()
        {
            return GetMove(PlayerIndex.One);
        }

        public static Vector2 GetMove(PlayerIndex PadIndex)
        {
            return Limit(GamePad.GetState(PadIndex).ThumbSticks.Left);
        }

        /// <summary>
        /// The right stick, right and up, no longer than 1.
        /// </summary>
        public static Vector2 GetLook()
        {
            return GetLook(PlayerIndex.One);
        }

        public static Vector2 GetLook(PlayerIndex PadIndex)
        {
            return Limit(GamePad.GetState(PadIndex).ThumbSticks.Right);
        }

        private static Vector2 Limit(Vector2 Stick)
        {
            if (Stick.LengthSquared() > 1f)
            {
                Stick.Normalize();
            }

            return Stick;
        }
    }
}
