using System;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// SpeedTreeRT's vector operations in its own order of single precision operations.
    /// </summary>
    public static class SpeedTreeVector
    {
        private const float NormalizeMinimumSquaredLength = 1.1920929e-05f;
        private const float NormalizeFallbackLength = 0.01f;
        private const int ApproximateSquareRootBias = 0x1fc00000;

        public static float Dot(Vector3 Left, Vector3 Right)
        {
            float X = Left.X * Right.X;
            float Y = Left.Y * Right.Y;
            float Z = Left.Z * Right.Z;
            float Sum = X + Y;
            return Sum + Z;
        }

        /// <summary>
        /// The vector with each component's sign flipped (8286F448). Vector3's own negation subtracts from zero, which turns a zero into +0 where the game keeps -0.
        /// </summary>
        public static Vector3 Negate(Vector3 Value)
        {
            return new Vector3(-Value.X, -Value.Y, -Value.Z);
        }

        public static Vector3 Cross(Vector3 Left, Vector3 Right)
        {
            float X = Left.Y * Right.Z - Left.Z * Right.Y;
            float Y = Right.X * Left.Z - Left.X * Right.Z;
            float Z = Left.X * Right.Y - Right.X * Left.Y;
            return new Vector3(X, Y, Z);
        }

        /// <summary>
        /// Value scaled to unit length; a vector shorter than about 0.0035 is divided by 0.01 instead.
        /// </summary>
        public static Vector3 Normalize(Vector3 Value)
        {
            float SquaredLength = Dot(Value, Value);
            float Length = NormalizeFallbackLength;
            if (SquaredLength > NormalizeMinimumSquaredLength)
            {
                Length = MathF.Sqrt(SquaredLength);
            }

            float InverseLength = 1f / Length;
            return new Vector3(Value.X * InverseLength, Value.Y * InverseLength, Value.Z * InverseLength);
        }

        /// <summary>
        /// The angle in radians between two unit vectors, their dot product clamped to [-1, 1] first.
        /// </summary>
        public static float GetAngle(Vector3 Left, Vector3 Right)
        {
            float Cosine = Dot(Left, Right);
            if (!(Cosine >= -1f))
            {
                Cosine = -1f;
            }

            if (Cosine > 1f)
            {
                Cosine = 1f;
            }

            return Convert.ToSingle(Math.Acos(Cosine));
        }

        /// <summary>
        /// The game's fast square root, which halves the float's bits and adds a bias instead of calling sqrt.
        /// </summary>
        public static float GetApproximateSquareRoot(float Value)
        {
            int Bits = BitConverter.SingleToInt32Bits(Value);
            int RootBits = (Bits >> 1) + ApproximateSquareRootBias;
            return BitConverter.Int32BitsToSingle(RootBits);
        }

        /// <summary>
        /// The game's fast distance between two points, summing the squared differences as X, then Y, then Z.
        /// </summary>
        public static float GetApproximateDistance(Vector3 From, Vector3 To)
        {
            float DX = To.X - From.X;
            float DY = To.Y - From.Y;
            float DZ = To.Z - From.Z;
            float Sum = DX * DX + DY * DY;
            Sum = Sum + DZ * DZ;
            return GetApproximateSquareRoot(Sum);
        }
    }
}
