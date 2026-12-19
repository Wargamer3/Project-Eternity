using System;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// SpeedTreeRT's 3x3 rotation, rows stored first. Every product sums its three terms as (x + y) + z in single precision,
    /// the order the game's code uses, so the generated trees keep the game's exact values.
    /// </summary>
    public struct SpeedTreeMatrix3
    {
        private const float DegreesPerRadian = 57.29578f;

        public float M11;
        public float M12;
        public float M13;
        public float M21;
        public float M22;
        public float M23;
        public float M31;
        public float M32;
        public float M33;

        public static SpeedTreeMatrix3 Identity
        {
            get
            {
                SpeedTreeMatrix3 Result = new SpeedTreeMatrix3();
                Result.M11 = 1f;
                Result.M22 = 1f;
                Result.M33 = 1f;
                return Result;
            }
        }

        /// <summary>
        /// Left * Right.
        /// </summary>
        public static SpeedTreeMatrix3 Multiply(SpeedTreeMatrix3 Left, SpeedTreeMatrix3 Right)
        {
            SpeedTreeMatrix3 Result = new SpeedTreeMatrix3();
            Result.M11 = SumProducts(Left.M11, Right.M11, Left.M12, Right.M21, Left.M13, Right.M31);
            Result.M12 = SumProducts(Left.M11, Right.M12, Left.M12, Right.M22, Left.M13, Right.M32);
            Result.M13 = SumProducts(Left.M11, Right.M13, Left.M12, Right.M23, Left.M13, Right.M33);
            Result.M21 = SumProducts(Left.M21, Right.M11, Left.M22, Right.M21, Left.M23, Right.M31);
            Result.M22 = SumProducts(Left.M21, Right.M12, Left.M22, Right.M22, Left.M23, Right.M32);
            Result.M23 = SumProducts(Left.M21, Right.M13, Left.M22, Right.M23, Left.M23, Right.M33);
            Result.M31 = SumProducts(Left.M31, Right.M11, Left.M32, Right.M21, Left.M33, Right.M31);
            Result.M32 = SumProducts(Left.M31, Right.M12, Left.M32, Right.M22, Left.M33, Right.M32);
            Result.M33 = SumProducts(Left.M31, Right.M13, Left.M32, Right.M23, Left.M33, Right.M33);
            return Result;
        }

        /// <summary>
        /// The row vector Value times this matrix: Value.X * row 1 + Value.Y * row 2 + Value.Z * row 3.
        /// </summary>
        public Vector3 TransformRow(Vector3 Value)
        {
            float X = SumProducts(M11, Value.X, M21, Value.Y, M31, Value.Z);
            float Y = SumProducts(M12, Value.X, M22, Value.Y, M32, Value.Z);
            float Z = SumProducts(M13, Value.X, M23, Value.Y, M33, Value.Z);
            return new Vector3(X, Y, Z);
        }

        /// <summary>
        /// This matrix times the column vector Value: each row dotted with Value.
        /// </summary>
        public Vector3 TransformColumn(Vector3 Value)
        {
            float X = SumProducts(M11, Value.X, M12, Value.Y, M13, Value.Z);
            float Y = SumProducts(M21, Value.X, M22, Value.Y, M23, Value.Z);
            float Z = SumProducts(M31, Value.X, M32, Value.Y, M33, Value.Z);
            return new Vector3(X, Y, Z);
        }

        /// <summary>
        /// The rotation of AngleDegrees about Axis, which must be a unit vector.
        /// </summary>
        public static SpeedTreeMatrix3 CreateAxisRotation(float AngleDegrees, Vector3 Axis)
        {
            float Radians = AngleDegrees / DegreesPerRadian;
            float Sine = Convert.ToSingle(Math.Sin(Radians));
            float Cosine = Convert.ToSingle(Math.Cos(Radians));
            float OneMinusCosine = 1f - Cosine;
            float TX = Axis.X * OneMinusCosine;
            float TY = Axis.Y * OneMinusCosine;
            float TZ = Axis.Z * OneMinusCosine;
            float SineX = Axis.X * Sine;
            float SineY = Axis.Y * Sine;
            float SineZ = Axis.Z * Sine;
            float TXY = TX * Axis.Y;
            float TXZ = TX * Axis.Z;
            float TYZ = TY * Axis.Z;
            SpeedTreeMatrix3 Result = new SpeedTreeMatrix3();
            Result.M11 = TX * Axis.X + Cosine;
            Result.M12 = SineZ + TXY;
            Result.M13 = TXZ - SineY;
            Result.M21 = TXY - SineZ;
            Result.M22 = TY * Axis.Y + Cosine;
            Result.M23 = SineX + TYZ;
            Result.M31 = SineY + TXZ;
            Result.M32 = TYZ - SineX;
            Result.M33 = TZ * Axis.Z + Cosine;
            return Result;
        }

        /// <summary>
        /// The game's rotation by Pitch then Yaw, in degrees, that turns a branch's X axis toward its direction.
        /// </summary>
        public static SpeedTreeMatrix3 CreatePitchYawRotation(float PitchDegrees, float YawDegrees)
        {
            float PitchRadians = PitchDegrees / DegreesPerRadian;
            float PitchCosine = Convert.ToSingle(Math.Cos(PitchRadians));
            float PitchSine = Convert.ToSingle(Math.Sin(PitchRadians));
            float YawRadians = YawDegrees / DegreesPerRadian;
            float YawCosine = Convert.ToSingle(Math.Cos(YawRadians));
            float YawSine = Convert.ToSingle(Math.Sin(YawRadians));
            SpeedTreeMatrix3 Result = new SpeedTreeMatrix3();
            Result.M11 = YawCosine * PitchCosine;
            Result.M12 = YawSine * PitchCosine;
            Result.M13 = -PitchSine;
            Result.M21 = -YawSine;
            Result.M22 = YawCosine;
            Result.M23 = 0f;
            Result.M31 = YawCosine * PitchSine;
            Result.M32 = YawSine * PitchSine;
            Result.M33 = PitchCosine;
            return Result;
        }

        /// <summary>
        /// The rotation of AngleDegrees about the X axis, as SpeedTreeRT turns a frond section's frame by the frond's angle (82877AF0, applied as X * M).
        /// </summary>
        public static SpeedTreeMatrix3 CreateXRotation(float AngleDegrees)
        {
            float Radians = AngleDegrees / DegreesPerRadian;
            float Cosine = Convert.ToSingle(Math.Cos(Radians));
            float Sine = Convert.ToSingle(Math.Sin(Radians));
            SpeedTreeMatrix3 Result = new SpeedTreeMatrix3();
            Result.M11 = 1f;
            Result.M22 = Cosine;
            Result.M23 = Sine;
            Result.M32 = -Sine;
            Result.M33 = Cosine;
            return Result;
        }

        /// <summary>
        /// The rotation of AngleDegrees about the Y axis (8286f708, applied as Y * M).
        /// </summary>
        public static SpeedTreeMatrix3 CreateYRotation(float AngleDegrees)
        {
            float Radians = AngleDegrees / DegreesPerRadian;
            float Cosine = Convert.ToSingle(Math.Cos(Radians));
            float Sine = Convert.ToSingle(Math.Sin(Radians));
            SpeedTreeMatrix3 Result = new SpeedTreeMatrix3();
            Result.M11 = Cosine;
            Result.M13 = -Sine;
            Result.M22 = 1f;
            Result.M31 = Sine;
            Result.M33 = Cosine;
            return Result;
        }

        /// <summary>
        /// The rotation of AngleDegrees about the Z axis.
        /// </summary>
        public static SpeedTreeMatrix3 CreateZRotation(float AngleDegrees)
        {
            float Radians = AngleDegrees / DegreesPerRadian;
            float Cosine = Convert.ToSingle(Math.Cos(Radians));
            float Sine = Convert.ToSingle(Math.Sin(Radians));
            SpeedTreeMatrix3 Result = new SpeedTreeMatrix3();
            Result.M11 = Cosine;
            Result.M12 = Sine;
            Result.M21 = -Sine;
            Result.M22 = Cosine;
            Result.M33 = 1f;
            return Result;
        }

        private static float SumProducts(float A1, float B1, float A2, float B2, float A3, float B3)
        {
            float First = A1 * B1;
            float Second = A2 * B2;
            float Third = A3 * B3;
            float Sum = First + Second;
            return Sum + Third;
        }
    }
}
