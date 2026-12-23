using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The float, the hook or the lure at the end of the line (CFishObj): weights kept at their distances, which fall, rest on the ground and
    /// float up in the water. The first one hangs from the line.
    /// </summary>
    public class DarkCloud2TackleShape
    {
        private const float Gravity = 0.6f;
        private const float BindShare = 0.5f;
        private const float AirDamping = 0.95f;
        private const float GroundDamping = 0.2f;
        private const float GroundProbeRise = 4f;
        private const float GroundProbeDepth = 1f;
        private const float GroundSpace = 1f;
        private const float FallReturn = 0.5f;
        private const float FloatingDamping = 0.3f;
        private const float WaterDamping = 0.1f;
        private const float SmallestSpan = 0.01f;
        private const float FloatBuoyancy = 1.6f;
        private const float LureBuoyancy = 2.5f;

        /// <summary>
        /// InitUkiObj's float: its top, then the three corners of its base; and its hook.
        /// </summary>
        private static readonly Vector3[] ArrayFloatRest = { new Vector3(0f, 2f, 0f), new Vector3(0f, -1.5f, 3f), new Vector3(2.598f, -1.5f, -1.5f),
            new Vector3(-2.598f, -1.5f, -1.5f) };
        private static readonly Vector3[] ArrayHookRest = { new Vector3(0f, 0f, 0f), new Vector3(1f, -4f, 0f), new Vector3(-1f, -4f, 0f) };

        /// <summary>
        /// The pairs held at their distance, and the pairs that float: the point lifted, then the one whose height tells how much is in the water.
        /// </summary>
        private static readonly Point[] ArrayFloatBind = { new Point(0, 1), new Point(0, 2), new Point(0, 3), new Point(1, 2), new Point(2, 3), new Point(3, 1) };
        private static readonly Point[] ArrayHookBind = { new Point(0, 1), new Point(0, 2), new Point(1, 2) };
        private static readonly Point[] ArrayLureBind = { new Point(0, 1), new Point(1, 2), new Point(0, 2), new Point(1, 3), new Point(1, 4), new Point(3, 4) };
        private static readonly Point[] ArrayFloatLift = { new Point(1, 0), new Point(2, 0), new Point(3, 0) };
        private static readonly Point[] ArrayLureLift = { new Point(2, 0), new Point(2, 1) };

        public readonly DarkCloud2LinePoint[] ArrayPoint;
        private readonly Vector3[] ArrayRest;
        private readonly Point[] ArrayBind;
        private readonly float[] ArrayBindLength;
        private readonly Point[] ArrayLift;
        private readonly float Buoyancy;

        private DarkCloud2TackleShape(Vector3[] ArrayRest, Point[] ArrayBind, Point[] ArrayLift, float Buoyancy)
        {
            this.ArrayRest = ArrayRest;
            this.ArrayBind = ArrayBind;
            this.ArrayLift = ArrayLift;
            this.Buoyancy = Buoyancy;
            ArrayPoint = new DarkCloud2LinePoint[ArrayRest.Length];
            for (int P = 0; P < ArrayPoint.Length; ++P)
            {
                ArrayPoint[P] = new DarkCloud2LinePoint();
            }

            ArrayBindLength = new float[ArrayBind.Length];
            for (int B = 0; B < ArrayBind.Length; ++B)
            {
                ArrayBindLength[B] = Vector3.Distance(ArrayRest[ArrayBind[B].X], ArrayRest[ArrayBind[B].Y]);
            }
        }

        public static DarkCloud2TackleShape CreateFloat()
        {
            return new DarkCloud2TackleShape(ArrayFloatRest, ArrayFloatBind, ArrayFloatLift, FloatBuoyancy);
        }

        public static DarkCloud2TackleShape CreateHook()
        {
            return new DarkCloud2TackleShape(ArrayHookRest, ArrayHookBind, Array.Empty<Point>(), 0f);
        }

        /// <summary>
        /// InitLureObj: a lure as long as Length, its ends floating.
        /// </summary>
        public static DarkCloud2TackleShape CreateLure(float Length)
        {
            Vector3[] ArrayLureRest = { Vector3.Zero, new Vector3(0f, 0f, Length), new Vector3(0f, -1f, 0.5f * Length), new Vector3(0f, 1f, 2f + Length),
                new Vector3(0f, -1f, 2f + Length) };
            return new DarkCloud2TackleShape(ArrayLureRest, ArrayLureBind, ArrayLureLift, LureBuoyancy);
        }

        /// <summary>
        /// The end of a lure rod without a lure.
        /// </summary>
        public static DarkCloud2TackleShape CreateEmpty()
        {
            Vector3[] ArrayEmptyRest = { Vector3.Zero };
            return new DarkCloud2TackleShape(ArrayEmptyRest, Array.Empty<Point>(), Array.Empty<Point>(), 0f);
        }

        /// <summary>
        /// The shape at rest around a place.
        /// </summary>
        public void Reset(Vector3 Position)
        {
            for (int P = 0; P < ArrayPoint.Length; ++P)
            {
                ArrayPoint[P].Place(ArrayRest[P] + Position);
            }
        }

        /// <summary>
        /// MovePoint.
        /// </summary>
        public void Move()
        {
            foreach (DarkCloud2LinePoint ActivePoint in ArrayPoint)
            {
                ActivePoint.OldPosition = ActivePoint.Position;
                ActivePoint.Position += ActivePoint.Velocity;
                ActivePoint.Position.Y -= Gravity;
            }
        }

        /// <summary>
        /// BindStep.
        /// </summary>
        public void KeepLengths()
        {
            for (int B = 0; B < ArrayBind.Length; ++B)
            {
                DarkCloud2LinePoint.Bind(ArrayPoint[ArrayBind[B].X], ArrayPoint[ArrayBind[B].Y], ArrayBindLength[B], BindShare);
            }
        }

        /// <summary>
        /// Correct: each point stays over the ground, then its move of the tick, slowed, is its next one.
        /// </summary>
        public void Correct(List<CollisionTriangle> ListTriangle, float Damping)
        {
            foreach (DarkCloud2LinePoint ActivePoint in ArrayPoint)
            {
                float Friction = AirDamping;
                float Correction = 0f;
                float Top = Math.Max(ActivePoint.Position.Y, ActivePoint.OldPosition.Y) + GroundProbeRise;
                float Bottom = Math.Min(ActivePoint.Position.Y, ActivePoint.OldPosition.Y) - GroundProbeDepth;
                float Height;
                if (DarkCloud2FishingLine.GetGroundHeight(ListTriangle, ActivePoint.Position, Top, Bottom, out Height)
                    && Height + GroundSpace > ActivePoint.Position.Y)
                {
                    Correction = -ActivePoint.Velocity.Y * FallReturn;
                    ActivePoint.Position.Y = Height + GroundSpace;
                    Friction *= GroundDamping;
                }

                ActivePoint.Velocity = (ActivePoint.Position - ActivePoint.OldPosition) * (Friction * Damping);
                ActivePoint.Velocity.Y += Correction;
            }
        }

        /// <summary>
        /// FloatPoint: the more of a pair is under water, the more its first point is lifted; everything under water slows down.
        /// </summary>
        public void Float(float WaterLevel)
        {
            for (int L = 0; L < ArrayLift.Length; ++L)
            {
                DarkCloud2LinePoint Lifted = ArrayPoint[ArrayLift[L].X];
                float First = Lifted.Position.Y;
                float Second = ArrayPoint[ArrayLift[L].Y].Position.Y;
                float Span = Math.Abs(First - Second);
                if (Span < SmallestSpan)
                {
                    continue;
                }

                float Ratio = (WaterLevel - Math.Min(First, Second)) / Span;
                if (Ratio < 0f)
                {
                    continue;
                }

                Lifted.Velocity.X *= FloatingDamping;
                Lifted.Velocity.Z *= FloatingDamping;
                Lifted.Velocity.Y += Buoyancy * Math.Min(1f, Ratio);
            }

            foreach (DarkCloud2LinePoint ActivePoint in ArrayPoint)
            {
                if (ActivePoint.Position.Y < WaterLevel)
                {
                    ActivePoint.Velocity.X *= WaterDamping;
                    ActivePoint.Velocity.Z *= WaterDamping;
                    if (ActivePoint.Velocity.Y < 0f)
                    {
                        ActivePoint.Velocity.Y *= WaterDamping;
                    }
                }
            }
        }
    }
}
