using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The fishing line (FishLineStep): 24 points hanging from the rod's tip, the float held at the 19th on four points of its own and the hook
    /// at the last on three. Each tick they fall, are pulled back to their lengths sixteen times, then rest on the ground and rise or slow in
    /// the water.
    /// </summary>
    public class FishingLine
    {
        public const int PointCount = 24;
        public const int HookPoint = PointCount - 1;
        public const int FloatPoint = 18;
        public const int HookCornerCount = 3;
        public const int FloatCornerCount = 4;

        /// <summary>
        /// distp: the length of line between two points.
        /// </summary>
        public const float PointDistance = 1.6666666f;
        private const int PullCount = 16;
        private const float Gravity = -0.1f;
        private const float PullShare = 0.5f;
        private const float HookPullShare = 0.9f;
        private const float FloatPullShare = 0.2f;
        private const float GroundProbe = 40f;
        private const float GroundSlope = 0.2f;
        private const float HookGroundRise = 0.2f;
        private const float FloatGroundRise = 1f;
        private const float LineDrag = 0.96f;
        private const float HookPointDrag = 0.999f;
        private const float LineWaterDrag = 0.4f;
        private const float LineBuoyancy = 0.1f;
        private const float HookDrag = 0.99f;
        private const float FloatDrag = 0.999f;
        private const float FloatWaterDrag = 0.6f;
        private const float FloatBuoyancy = 0.3f;
        private const float SmallestDepth = 0.001f;
        private const float HookLength = 2f;
        private const float HookHalfWidth = 1f;
        private const float FloatHeight = 0.866f;
        private const float FloatBack = 1.005f;
        private const float FloatFront = 0.5f;

        private static readonly int[] ArrayHookLinkFrom = { 0, 0, 1 };
        private static readonly int[] ArrayHookLinkTo = { 1, 2, 2 };
        private static readonly int[] ArrayFloatLinkFrom = { 0, 0, 0, 1, 2, 3 };
        private static readonly int[] ArrayFloatLinkTo = { 1, 2, 3, 2, 3, 1 };

        public readonly Vector3[] ArrayPoint;
        public readonly Vector3[] ArrayHook;
        public readonly Vector3[] ArrayFloat;

        private readonly Vector3[] ArrayOldPoint;
        private readonly Vector3[] ArrayPointVelocity;
        private readonly Vector3[] ArrayOldHook;
        private readonly Vector3[] ArrayHookVelocity;
        private readonly Vector3[] ArrayOldFloat;
        private readonly Vector3[] ArrayFloatVelocity;
        private readonly float[] ArrayHookLength;
        private readonly float[] ArrayFloatLength;
        private bool IsHookHeld;
        private bool IsFloatHeld;
        private Vector3 HeldHookPosition;
        private Vector3 HeldFloatPosition;
        private float HookPull;

        public FishingLine()
        {
            ArrayPoint = new Vector3[PointCount];
            ArrayOldPoint = new Vector3[PointCount];
            ArrayPointVelocity = new Vector3[PointCount];
            ArrayHook = new Vector3[HookCornerCount];
            ArrayOldHook = new Vector3[HookCornerCount];
            ArrayHookVelocity = new Vector3[HookCornerCount];
            ArrayFloat = new Vector3[FloatCornerCount];
            ArrayOldFloat = new Vector3[FloatCornerCount];
            ArrayFloatVelocity = new Vector3[FloatCornerCount];
            ArrayHookLength = new float[ArrayHookLinkFrom.Length];
            ArrayFloatLength = new float[ArrayFloatLinkFrom.Length];
            Reset(Vector3.Zero);
        }

        public Vector3 FloatPosition
        {
            get
            {
                return ArrayPoint[FloatPoint];
            }
        }

        public Vector3 HookPosition
        {
            get
            {
                return ArrayPoint[HookPoint];
            }
        }

        /// <summary>
        /// FishLineInit: the line hangs straight down from the rod's tip.
        /// </summary>
        public void Reset(Vector3 RodTip)
        {
            ClearHolds();
            for (int P = 0; P < PointCount; ++P)
            {
                ArrayPoint[P] = RodTip - new Vector3(0f, PointDistance * P, 0f);
                ArrayOldPoint[P] = ArrayPoint[P];
                ArrayPointVelocity[P] = Vector3.Zero;
            }

            ArrayHook[0] = HookPosition;
            ArrayHook[1] = HookPosition + new Vector3(-HookHalfWidth, -HookLength, 0f);
            ArrayHook[2] = HookPosition + new Vector3(HookHalfWidth, -HookLength, 0f);
            ArrayFloat[0] = FloatPosition;
            ArrayFloat[1] = FloatPosition + new Vector3(0f, -FloatHeight, FloatBack);
            ArrayFloat[2] = FloatPosition + new Vector3(FloatHeight, -FloatHeight, -FloatFront);
            ArrayFloat[3] = FloatPosition + new Vector3(-FloatHeight, -FloatHeight, -FloatFront);
            for (int H = 0; H < HookCornerCount; ++H)
            {
                ArrayOldHook[H] = ArrayHook[H];
                ArrayHookVelocity[H] = Vector3.Zero;
            }

            for (int F = 0; F < FloatCornerCount; ++F)
            {
                ArrayOldFloat[F] = ArrayFloat[F];
                ArrayFloatVelocity[F] = Vector3.Zero;
            }

            for (int L = 0; L < ArrayHookLength.Length; ++L)
            {
                ArrayHookLength[L] = Vector3.Distance(ArrayHook[ArrayHookLinkFrom[L]], ArrayHook[ArrayHookLinkTo[L]]);
            }

            for (int L = 0; L < ArrayFloatLength.Length; ++L)
            {
                ArrayFloatLength[L] = Vector3.Distance(ArrayFloat[ArrayFloatLinkFrom[L]], ArrayFloat[ArrayFloatLinkTo[L]]);
            }
        }

        /// <summary>
        /// FishLineSetUki: this tick the float is held a share of the way to Position; a negative share lets it go.
        /// </summary>
        public void HoldFloat(Vector3 Position, float Share)
        {
            IsFloatHeld = Share >= 0f;
            HeldFloatPosition = ArrayFloat[0] + (Position - ArrayFloat[0]) * Share;
        }

        /// <summary>
        /// FishLineSetHook.
        /// </summary>
        public void HoldHook(Vector3 Position, float Share)
        {
            IsHookHeld = Share >= 0f;
            HeldHookPosition = ArrayHook[0] + (Position - ArrayHook[0]) * Share;
        }

        /// <summary>
        /// FishPullHook: how much a fish pulls the hook and the float this tick, down when negative.
        /// </summary>
        public void PullHook(float Pull)
        {
            HookPull = Pull;
        }

        /// <summary>
        /// A tick, the first point at the rod's tip. Collision gives the ground under the hook and the float; without one, or where it has none,
        /// it is the spot's.
        /// </summary>
        public void Step(Vector3 RodTip, float WaterLevel, float GroundLevel, DungeonCollision Collision)
        {
            float HookGround = GetGround(HookPosition, HookGroundRise, GroundLevel, Collision);
            float FloatGround = GetGround(FloatPosition, FloatGroundRise, GroundLevel, Collision);
            Fall();
            for (int P = 0; P < PullCount; ++P)
            {
                PullTogether(RodTip);
            }

            SettleLine(WaterLevel, Math.Min(HookGround, FloatGround));
            SettleHook(HookGround);
            SettleFloat(WaterLevel, FloatGround);
            ClearHolds();
        }

        /// <summary>
        /// Where the hook hangs (FishLineDraw): its height along the shank, its depth across the bend.
        /// </summary>
        public Matrix GetHookWorld()
        {
            Vector3 Up = GetDirection(ArrayHook[0] - (ArrayHook[1] + ArrayHook[2]) / 2f, Vector3.Up);
            Vector3 Depth = GetDirection(Vector3.Cross(ArrayHook[1] - ArrayHook[0], ArrayHook[2] - ArrayHook[0]), Vector3.Backward);
            return GetWorld(Vector3.Cross(Up, Depth), Up, Depth, ArrayHook[0]);
        }

        public Matrix GetFloatWorld()
        {
            Vector3 Center = (ArrayFloat[1] + ArrayFloat[2] + ArrayFloat[3]) / 3f;
            Vector3 Up = GetDirection(ArrayFloat[0] - Center, Vector3.Up);
            Vector3 Depth = GetDirection(Center - ArrayFloat[1], Vector3.Backward);
            return GetWorld(Vector3.Cross(Up, Depth), Up, Depth, ArrayFloat[0]);
        }

        /// <summary>
        /// The bait: the hook's turn at the middle of its three points.
        /// </summary>
        public Matrix GetBaitWorld()
        {
            Matrix BaitWorld = GetHookWorld();
            BaitWorld.Translation = (ArrayHook[0] + ArrayHook[1] + ArrayHook[2]) / 3f;
            return BaitWorld;
        }

        public float GetHookTop()
        {
            return Math.Max(Math.Max(ArrayHook[0].Y, ArrayHook[1].Y), ArrayHook[2].Y);
        }

        public float GetFloatTop()
        {
            return Math.Max(Math.Max(ArrayFloat[0].Y, ArrayFloat[1].Y), Math.Max(ArrayFloat[2].Y, ArrayFloat[3].Y));
        }

        private static Matrix GetWorld(Vector3 Right, Vector3 Up, Vector3 Depth, Vector3 Position)
        {
            Matrix World = Matrix.Identity;
            World.Right = Right;
            World.Up = Up;
            World.Backward = Depth;
            World.Translation = Position;
            return World;
        }

        private static Vector3 GetDirection(Vector3 Offset, Vector3 Default)
        {
            if (Offset.LengthSquared() <= 0f)
            {
                return Default;
            }

            return Vector3.Normalize(Offset);
        }

        private static float GetGround(Vector3 Position, float Rise, float GroundLevel, DungeonCollision Collision)
        {
            if (Collision == null)
            {
                return GroundLevel;
            }

            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            Vector3 Probe = new Vector3(0f, GroundProbe, 0f);
            if (Collision.GetSegmentHit(Position + Probe, Position - Probe, DungeonCollision.TownMode, out HitPoint, out HitTriangle)
                && Math.Abs(HitTriangle.Normal.Y) > GroundSlope)
            {
                return HitPoint.Y + Rise;
            }

            return GroundLevel;
        }

        private void ClearHolds()
        {
            IsHookHeld = false;
            IsFloatHeld = false;
            HookPull = 0f;
        }

        private void Fall()
        {
            for (int P = 0; P < PointCount; ++P)
            {
                ArrayPointVelocity[P].Y += Gravity;
                ArrayPoint[P] += ArrayPointVelocity[P];
            }

            ArrayPoint[HookPoint].Y += HookPull;
            for (int H = 0; H < HookCornerCount; ++H)
            {
                ArrayHookVelocity[H].Y += Gravity + HookPull;
                ArrayHook[H] += ArrayHookVelocity[H];
            }

            for (int F = 0; F < FloatCornerCount; ++F)
            {
                ArrayFloatVelocity[F].Y += Gravity + HookPull;
                ArrayFloat[F] += ArrayFloatVelocity[F];
            }
        }

        /// <summary>
        /// One of the sixteen passes that bring the points back to their distances, the hook and the float along with their points of the line.
        /// </summary>
        private void PullTogether(Vector3 RodTip)
        {
            ArrayPoint[0] = RodTip;
            ArrayOldPoint[0] = RodTip;
            for (int P = 1; P < PointCount; ++P)
            {
                float FarShare = PullShare;
                if (P == HookPoint)
                {
                    FarShare = HookPullShare;
                }

                Vector3 Offset = ArrayPoint[P - 1] - ArrayPoint[P];
                Vector3 Correction = GetStretch(Offset, PointDistance);
                ArrayPoint[P - 1] -= Correction * (1f - FarShare);
                ArrayPoint[P] += Correction * FarShare;
            }

            ArrayHook[0] = ArrayPoint[HookPoint];
            for (int L = 0; L < ArrayHookLength.Length; ++L)
            {
                PullLink(ArrayHook, ArrayHookLinkFrom[L], ArrayHookLinkTo[L], ArrayHookLength[L]);
            }

            Vector3 FloatOffset = ArrayPoint[FloatPoint] - ArrayFloat[0];
            ArrayPoint[FloatPoint] -= FloatOffset * (1f - FloatPullShare);
            ArrayFloat[0] += FloatOffset * FloatPullShare;
            for (int L = 0; L < ArrayFloatLength.Length; ++L)
            {
                PullLink(ArrayFloat, ArrayFloatLinkFrom[L], ArrayFloatLinkTo[L], ArrayFloatLength[L]);
            }

            if (IsHookHeld)
            {
                ArrayPoint[HookPoint] = HeldHookPosition;
                ArrayHook[0] = HeldHookPosition;
            }

            if (IsFloatHeld)
            {
                ArrayPoint[FloatPoint] = HeldFloatPosition;
                ArrayFloat[0] = HeldFloatPosition;
            }
        }

        private static void PullLink(Vector3[] ArrayCorner, int From, int To, float Length)
        {
            Vector3 Correction = GetStretch(ArrayCorner[From] - ArrayCorner[To], Length) * PullShare;
            ArrayCorner[From] -= Correction;
            ArrayCorner[To] += Correction;
        }

        /// <summary>
        /// The part of Offset past Length, negative in its direction when shorter.
        /// </summary>
        private static Vector3 GetStretch(Vector3 Offset, float Length)
        {
            float Distance = Offset.Length();
            if (Distance <= 0f)
            {
                return Vector3.Zero;
            }

            return Offset * ((Distance - Length) / Distance);
        }

        private void SettleLine(float WaterLevel, float Ground)
        {
            for (int P = 0; P < PointCount; ++P)
            {
                float Drag = LineDrag;
                if (P == HookPoint)
                {
                    Drag = HookPointDrag;
                }

                ArrayPointVelocity[P] = (ArrayPoint[P] - ArrayOldPoint[P]) * Drag;
                if (ArrayPoint[P].Y < Ground)
                {
                    ArrayPoint[P].Y = Ground;
                    ArrayPointVelocity[P] *= new Vector3(LineWaterDrag, -LineWaterDrag, LineWaterDrag);
                }

                if (ArrayPoint[P].Y < WaterLevel)
                {
                    ArrayPointVelocity[P] *= LineWaterDrag;
                    if (P <= FloatPoint)
                    {
                        ArrayPointVelocity[P].Y += LineBuoyancy;
                    }
                }

                ArrayOldPoint[P] = ArrayPoint[P];
            }
        }

        private void SettleHook(float Ground)
        {
            for (int H = 0; H < HookCornerCount; ++H)
            {
                ArrayHookVelocity[H] = ArrayHook[H] - ArrayOldHook[H];
                if (ArrayHook[H].Y < Ground)
                {
                    ArrayHook[H].Y = Ground;
                    ArrayHookVelocity[H] *= new Vector3(0.8f, -0.6f, 0.8f);
                }

                ArrayOldHook[H] = ArrayHook[H];
                ArrayHookVelocity[H] *= HookDrag;
            }
        }

        /// <summary>
        /// The float bobs: its corners under the water are pushed up, and one crossing the surface tips it upright.
        /// </summary>
        private void SettleFloat(float WaterLevel, float Ground)
        {
            for (int F = 0; F < FloatCornerCount; ++F)
            {
                ArrayFloatVelocity[F] = ArrayFloat[F] - ArrayOldFloat[F];
                if (ArrayFloat[F].Y < Ground)
                {
                    ArrayFloat[F].Y = Ground;
                    ArrayFloatVelocity[F] *= new Vector3(0.6f, -0.8f, 0.6f);
                }

                bool IsTopUnder = ArrayFloat[0].Y < WaterLevel;
                bool IsCornerUnder = ArrayFloat[F].Y < WaterLevel;
                float Height = Math.Abs(ArrayFloat[0].Y - ArrayFloat[F].Y);
                if (F != 0 && IsCornerUnder && IsTopUnder)
                {
                    ArrayFloatVelocity[F] *= FloatWaterDrag;
                    ArrayFloatVelocity[F].Y += FloatBuoyancy;
                }

                if (IsTopUnder && !IsCornerUnder)
                {
                    ArrayFloatVelocity[F].X *= FloatWaterDrag;
                    ArrayFloatVelocity[F].Z *= FloatWaterDrag;
                    if (Height > SmallestDepth)
                    {
                        ArrayFloatVelocity[F].Y += FloatBuoyancy * (WaterLevel - ArrayFloat[0].Y) / Height;
                    }
                }

                if (IsCornerUnder && !IsTopUnder && Height > SmallestDepth)
                {
                    ArrayFloatVelocity[F].Y += FloatBuoyancy * (WaterLevel - ArrayFloat[F].Y) / Height;
                }

                ArrayOldFloat[F] = ArrayFloat[F];
                ArrayFloatVelocity[F] *= FloatDrag;
            }
        }
    }
}
