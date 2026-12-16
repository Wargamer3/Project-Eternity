using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BoardRumble
    {
        public const int EndStep = 4;

        public static int GetStep(double Seconds)
        {
            // Each motor value lasts for ten frames at 60 frames per second.
            return Math.Min(EndStep, Convert.ToInt32(Math.Floor(Seconds * 6)));
        }

        public static Vector2 GetMotorSpeeds(int Step)
        {
            if (Step >= EndStep)
            {
                return Vector2.Zero;
            }

            float LeftMotor = 0x6000 / 65535f;
            float RightMotor = LeftMotor;
            if (Step % 2 == 1)
            {
                RightMotor = 0x8000 / 65535f;
            }
            return new Vector2(LeftMotor, RightMotor);
        }

        public static void SetController(int ControllerIndex, int Step)
        {
            Vector2 Motors = GetMotorSpeeds(Step);
            GamePad.SetVibration(ControllerIndex, Motors.X, Motors.Y);
        }
    }
}
