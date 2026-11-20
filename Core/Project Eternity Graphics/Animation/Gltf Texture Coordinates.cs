using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    public static class GltfTextureCoordinates
    {
        public static Vector2 Wrap(Vector2 Value)
        {
            return new Vector2(Value.X - MathF.Floor(Value.X), Value.Y - MathF.Floor(Value.Y));
        }

        public static Vector2 Transform(Vector2 Uv, Vector2 Scale, float Rotation, Vector2 Offset)
        {
            Vector2 Scaled = Uv * Scale;
            float Cos = MathF.Cos(Rotation);
            float Sin = MathF.Sin(Rotation);
            return new Vector2(Cos * Scaled.X + Sin * Scaled.Y + Offset.X, -Sin * Scaled.X + Cos * Scaled.Y + Offset.Y);
        }

        public static double GetLoopTime(double Time, float Duration, out double Loops)
        {
            Loops = 0;
            if (Duration > 0)
            {
                Loops = Math.Floor(Time / Duration);
                return Time - Loops * Duration;
            }
            return 0;
        }

        // An explicit loop delta adds displacement for continuous animations; ordinary repeating tracks use zero.
        // Wrapped offsets stay in [0, 1).
        public static Vector2 GetLoopOffset(Vector2 Value, Vector2 LoopDelta, double Loops)
        {
            double X = Value.X + Loops * LoopDelta.X;
            double Y = Value.Y + Loops * LoopDelta.Y;
            return new Vector2(Convert.ToSingle(X - Math.Floor(X)), Convert.ToSingle(Y - Math.Floor(Y)));
        }
    }
}
