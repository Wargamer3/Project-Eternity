using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The wind object of SpeedTreeRT (CSpeedWind, 0x148 bytes, constructor 82863288) as UE3 drives it: a base strength and direction the wind follows
    /// at its response, random gusts added to the strength, a bend toward the direction, and four oscillators. The branch oscillators swing the wind matrices
    /// the vertex shaders blend (WindMatrices); the leaf rocking oscillator gives the leaf angles they rock and rustle the leaves by.
    /// Gusts draw from the C runtime's rand(), which the game shares with everything else; this wind keeps its own, starting where the runtime starts.
    /// UE3 never asks for the leaf angle matrices (Advance's last flag is 0), so they are not built here.
    /// </summary>
    public sealed class SpeedTreeWind
    {
        private const float RandomMaximum = 32767f;
        private const float DegreesPerRadian = 57.29578f;

        public readonly SpeedTreeWindOscillator BranchHorizontal;
        public readonly SpeedTreeWindOscillator BranchVertical;
        public readonly SpeedTreeWindOscillator LeafRocking;
        public readonly SpeedTreeWindOscillator LeafRustling;
        public float MaxBendAngle;
        public float Response;
        public float ResponseLimiter;
        public float GustMinimumStrength;
        public float GustMaximumStrength;
        public float GustFrequency;
        public float GustMinimumDuration;
        public float GustMaximumDuration;
        public float BranchExponent;
        public float LeafExponent;
        public float LastTime;
        public float Strength;
        public float GustStrength;
        public float GustEndTime;
        public readonly SpeedTreeWindResponse StrengthResponse;
        public readonly SpeedTreeWindResponse DirectionXResponse;
        public readonly SpeedTreeWindResponse DirectionYResponse;
        public readonly SpeedTreeWindResponse DirectionZResponse;
        public float BendAngle;
        public readonly List<Matrix4x4> ListWindMatrix;
        private readonly SpeedTreeCrtRandom Random;

        public SpeedTreeWind()
        {
            BranchHorizontal = new SpeedTreeWindOscillator();
            BranchVertical = new SpeedTreeWindOscillator();
            LeafRocking = new SpeedTreeWindOscillator();
            LeafRustling = new SpeedTreeWindOscillator();
            StrengthResponse = new SpeedTreeWindResponse();
            DirectionXResponse = new SpeedTreeWindResponse();
            DirectionYResponse = new SpeedTreeWindResponse();
            DirectionZResponse = new SpeedTreeWindResponse();
            ListWindMatrix = new List<Matrix4x4>();
            Random = new SpeedTreeCrtRandom();
            Response = 1f;
            BranchExponent = 1f;
            LeafExponent = 1f;
            SetQuantities(1, 1);
        }

        /// <summary>
        /// How many wind matrices and leaf angles the wind swings, at least one each (82863190); the matrices start as the identity.
        /// </summary>
        public void SetQuantities(int WindMatrixCount, int LeafAngleCount)
        {
            if (WindMatrixCount < 1)
            {
                WindMatrixCount = 1;
            }

            if (LeafAngleCount < 1)
            {
                LeafAngleCount = 1;
            }

            ListWindMatrix.Clear();
            for (int M = 0; M < WindMatrixCount; ++M)
            {
                ListWindMatrix.Add(Matrix4x4.Identity);
            }

            BranchHorizontal.SetCount(WindMatrixCount);
            BranchVertical.SetCount(WindMatrixCount);
            LeafRocking.SetCount(LeafAngleCount);
            LeafRustling.SetCount(LeafAngleCount);
        }

        /// <summary>
        /// The base strength, clamped between 0 and 1, and the direction the wind turns toward, normalized unless it is zero (82860EA0).
        /// </summary>
        public void SetStrengthAndDirection(float NewStrength, Vector3 Direction)
        {
            float ClampedStrength = 1f;
            if (NewStrength < ClampedStrength)
            {
                ClampedStrength = NewStrength;
            }

            if (ClampedStrength <= 0f)
            {
                ClampedStrength = 0f;
            }

            Strength = ClampedStrength;
            float LengthSquared = Direction.X * Direction.X + Direction.Y * Direction.Y + Direction.Z * Direction.Z;
            float DirectionX = Direction.X;
            float DirectionY = Direction.Y;
            float DirectionZ = Direction.Z;
            if (LengthSquared != 0f)
            {
                float Length = MathF.Sqrt(LengthSquared);
                DirectionX = DirectionX / Length;
                DirectionY = DirectionY / Length;
                DirectionZ = DirectionZ / Length;
            }

            DirectionXResponse.Target = DirectionX;
            DirectionYResponse.Target = DirectionY;
            DirectionZResponse.Target = DirectionZ;
        }

        /// <summary>
        /// Moves the wind to Time (82861820): ends or starts a gust, follows the strength and direction, bends toward the direction, swings the oscillators
        /// and, when asked, rebuilds the wind matrices.
        /// </summary>
        public void Advance(float Time, bool UpdateWindMatrices)
        {
            float Step = Time - LastTime;
            LastTime = Time;
            if (Time > GustEndTime)
            {
                UpdateGust(Time, Step);
            }

            StrengthResponse.Target = ClampToUnit(GustStrength + Strength);
            StrengthResponse.Update(Step, Response, ResponseLimiter);
            StrengthResponse.Current = ClampToUnit(StrengthResponse.Current);
            DirectionXResponse.Update(Step, Response, ResponseLimiter);
            DirectionYResponse.Update(Step, Response, ResponseLimiter);
            DirectionZResponse.Update(Step, Response, ResponseLimiter);

            float BranchStrength = Convert.ToSingle(Math.Pow(StrengthResponse.Current, BranchExponent));
            float LeafStrength = Convert.ToSingle(Math.Pow(StrengthResponse.Current, LeafExponent));
            float CurrentX = DirectionXResponse.Current;
            float CurrentY = DirectionYResponse.Current;
            float CurrentZ = DirectionZResponse.Current;
            float DirectionLength = MathF.Sqrt(CurrentX * CurrentX + CurrentY * CurrentY + CurrentZ * CurrentZ);
            BendAngle = MaxBendAngle * BranchStrength * DirectionLength;

            BranchHorizontal.Update(Step, BranchStrength);
            BranchVertical.Update(Step, BranchStrength);
            LeafRocking.Update(Step, LeafStrength);
            LeafRustling.Update(Step, LeafStrength);
            if (UpdateWindMatrices)
            {
                ComputeWindMatrices();
            }
        }

        /// <summary>
        /// Once the last gust is over: none, unless a draw falls under the frequency times the step; then a strength and an end time drawn in their ranges.
        /// </summary>
        private void UpdateGust(float Time, float Step)
        {
            GustStrength = 0f;
            float Chance = GustFrequency * Step;
            if (Chance > Convert.ToSingle(Random.GetNext()) / RandomMaximum)
            {
                GustStrength = Convert.ToSingle(Random.GetNext()) * (GustMaximumStrength - GustMinimumStrength) / RandomMaximum + GustMinimumStrength;
                GustEndTime = Convert.ToSingle(Random.GetNext()) * (GustMaximumDuration - GustMinimumDuration) / RandomMaximum + Time + GustMinimumDuration;
            }
        }

        private static float ClampToUnit(float Value)
        {
            if (Value >= 1f)
            {
                Value = 1f;
            }

            if (Value <= 0f)
            {
                Value = 0f;
            }

            return Value;
        }

        /// <summary>
        /// Each wind matrix turns by its vertical swing plus the bend about the horizontal axis across the wind, then by its horizontal swing about the axis
        /// along it. The wind's azimuth is atan2 of its X over its Y.
        /// </summary>
        private void ComputeWindMatrices()
        {
            float Azimuth = -Convert.ToSingle(Math.Atan2(DirectionXResponse.Current, DirectionYResponse.Current));
            float AcrossX = -Convert.ToSingle(Math.Cos(Azimuth));
            float AcrossY = -Convert.ToSingle(Math.Sin(Azimuth));
            for (int M = 0; M < ListWindMatrix.Count; ++M)
            {
                Matrix4x4 VerticalRotation = GetRotationAroundAxis(BranchVertical.ListAngle[M] + BendAngle, AcrossX, AcrossY, 0f);
                Matrix4x4 HorizontalRotation = GetRotationAroundAxis(BranchHorizontal.ListAngle[M], -AcrossY, AcrossX, 0f);
                ListWindMatrix[M] = Multiply(VerticalRotation, HorizontalRotation);
            }
        }

        /// <summary>
        /// A turn of Angle degrees about the axis (828607B8), in the rows the game stores.
        /// </summary>
        private static Matrix4x4 GetRotationAroundAxis(float Angle, float AxisX, float AxisY, float AxisZ)
        {
            float Radians = Angle / DegreesPerRadian;
            float Sine = Convert.ToSingle(Math.Sin(Radians));
            float Cosine = Convert.ToSingle(Math.Cos(Radians));
            float SineX = Sine * AxisX;
            float SineY = Sine * AxisY;
            float SineZ = Sine * AxisZ;
            float Versine = 1f - Cosine;
            float VersineX = Versine * AxisX;
            float VersineY = Versine * AxisY;
            float VersineZ = Versine * AxisZ;
            float VersineXY = VersineX * AxisY;
            float VersineXZ = VersineX * AxisZ;
            float VersineYZ = VersineY * AxisZ;

            Matrix4x4 Rotation = Matrix4x4.Identity;
            Rotation.M11 = VersineX * AxisX + Cosine;
            Rotation.M12 = SineZ + VersineXY;
            Rotation.M13 = VersineXZ - SineY;
            Rotation.M21 = VersineXY - SineZ;
            Rotation.M22 = VersineY * AxisY + Cosine;
            Rotation.M23 = SineX + VersineYZ;
            Rotation.M31 = SineY + VersineXZ;
            Rotation.M32 = VersineYZ - SineX;
            Rotation.M33 = VersineZ * AxisZ + Cosine;
            return Rotation;
        }

        /// <summary>
        /// The 3×3 product of two turns (82860C40), each term summed from the first column on; the rest is the identity.
        /// </summary>
        private static Matrix4x4 Multiply(Matrix4x4 First, Matrix4x4 Second)
        {
            Matrix4x4 Product = Matrix4x4.Identity;
            Product.M11 = First.M11 * Second.M11 + First.M12 * Second.M21 + First.M13 * Second.M31;
            Product.M12 = First.M11 * Second.M12 + First.M12 * Second.M22 + First.M13 * Second.M32;
            Product.M13 = First.M11 * Second.M13 + First.M12 * Second.M23 + First.M13 * Second.M33;
            Product.M21 = First.M21 * Second.M11 + First.M22 * Second.M21 + First.M23 * Second.M31;
            Product.M22 = First.M21 * Second.M12 + First.M22 * Second.M22 + First.M23 * Second.M32;
            Product.M23 = First.M21 * Second.M13 + First.M22 * Second.M23 + First.M23 * Second.M33;
            Product.M31 = First.M31 * Second.M11 + First.M32 * Second.M21 + First.M33 * Second.M31;
            Product.M32 = First.M31 * Second.M12 + First.M32 * Second.M22 + First.M33 * Second.M32;
            Product.M33 = First.M31 * Second.M13 + First.M32 * Second.M23 + First.M33 * Second.M33;
            return Product;
        }
    }
}
