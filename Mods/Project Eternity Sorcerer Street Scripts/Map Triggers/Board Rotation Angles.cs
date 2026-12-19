using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BoardRotationAngles
    {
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
