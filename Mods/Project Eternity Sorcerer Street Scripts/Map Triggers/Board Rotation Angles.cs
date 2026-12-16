using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The angles a turning part of the board goes through, one per Map Change Switch.
    /// A part at one of the angles moves to the next one, back to the first after the last, by the shortest way.
    /// A part at none of them moves to the first one.
    /// </summary>
    public static class BoardRotationAngles
    {
        /// <param name="StartYaw">The yaw of the part now, in radians.</param>
        /// <param name="ArrayAngle">The angles of the part in degrees, in the order the switch goes through them.</param>
        /// <returns>The yaw of the part after the turn, in radians.</returns>
        public static float GetEndYaw(float StartYaw, float[] ArrayAngle)
        {
            int NextAngleIndex = 0;
            for (int A = 0; A < ArrayAngle.Length; ++A)
            {
                if (Math.Abs(MathHelper.WrapAngle(MathHelper.ToRadians(ArrayAngle[A]) - StartYaw)) < 0.01f)
                {
                    NextAngleIndex = (A + 1) % ArrayAngle.Length;
                    break;
                }
            }

            float TurnAngle = MathHelper.WrapAngle(MathHelper.ToRadians(ArrayAngle[NextAngleIndex]) - StartYaw);

            return StartYaw + TurnAngle;
        }
    }
}
