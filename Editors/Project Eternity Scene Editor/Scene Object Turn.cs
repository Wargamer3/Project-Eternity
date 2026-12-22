using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Turns an object of the scene with the mouse: its front goes the way the mouse goes.
    /// </summary>
    public sealed class SceneObjectTurn
    {
        private const float DegreesPerPixel = 0.5f;
        private const float StepDegrees = 15;
        private readonly int StartMouseX;
        private readonly float StartYaw;
        public readonly float Pitch;
        public readonly float Roll;
        public float Yaw;

        public SceneObjectTurn(SceneRotation RotationKey, int MouseX)
        {
            StartMouseX = MouseX;
            StartYaw = RotationKey.Yaw;
            Pitch = RotationKey.Pitch;
            Roll = RotationKey.Roll;
            Yaw = StartYaw;
        }

        public SceneObjectTurn(Quaternion Rotation, int MouseX)
        {
            StartMouseX = MouseX;
            Matrix Orientation = Matrix.CreateFromQuaternion(Rotation);
            Pitch = RoundAngle(Math.Asin(Math.Clamp(Orientation.Forward.Y, -1, 1)));
            StartYaw = RoundAngle(Math.Atan2(-Orientation.Forward.X, -Orientation.Forward.Z));
            Roll = RoundAngle(Math.Atan2(Orientation.Right.Y, Orientation.Up.Y));
            Yaw = StartYaw;
        }

        private static float RoundAngle(double Angle)
        {
            return Convert.ToSingle(Math.Round(Angle * 180 / Math.PI, 2) + 0.0);
        }

        public void MoveTo(int MouseX, bool TurnsByStep)
        {
            Yaw = StartYaw + (MouseX - StartMouseX) * DegreesPerPixel;
            if (TurnsByStep)
            {
                Yaw = Convert.ToSingle(Math.Round(Yaw / StepDegrees)) * StepDegrees;
            }
        }
    }
}
