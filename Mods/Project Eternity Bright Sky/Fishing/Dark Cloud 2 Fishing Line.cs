using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Dark Cloud 2's fishing rod and line (fishingobj.cpp): the rod bends on five weights, its line runs over up to 64 weights 5 apart from its
    /// tip to the hook, with the float at the 61st, and lengthens or shortens at the tip. While a fish fights, the line is straight from the tip
    /// to the fish, which swims around and pulls to a side now and then. Ticks are the game's, 30 a second.
    /// </summary>
    public class DarkCloud2FishingLine
    {
        public const int PointCount = 64;
        private const int HookIndex = PointCount - 1;
        private const int FloatIndex = 60;
        private const int LastTop = 59;
        private const float PointDistance = 5f;
        private const int RodPointCount = 5;
        private const int RodTip = RodPointCount - 1;
        public const float NoWater = -100000f;

        /// <summary>
        /// GetColArea's fishing water, which the line goes through; the line stops on what neither of these modes goes through.
        /// </summary>
        public const int FishingWaterKind = 7;
        public const int LineCollisionMode = 9;

        private const float LineGravity = 0.36f;
        private const float FlightGravity = 0.6f;
        private const float RodGravity = 0.6f;
        private const float RodDamping = 0.6f;
        private const float LowestBattleLength = 20f;

        /// <summary>
        /// CastingLure: the flight's speed and its rise.
        /// </summary>
        private const float FlightLift = 0.8f;
        private const float FlightSpeedDivisor = 1.6f;
        private const float FlightBrakeStart = 0.8f;
        private const float FlightPull = 2f;

        private const float LineDamping = 0.95f;
        private const float LineGroundShare = 0.4f;
        private const float LineGroundDamping = 0.1f;
        private const float HookGroundDamping = 0.05f;
        private const float GroundProbeRise = 4f;
        private const float GroundProbeDepth = 1f;
        private const float CollisionReach = 20f;
        private const float HeldFishDamping = 0.4f;
        private const float WaterDepth = 0.05f;
        private const float WaterDamping = 0.1f;
        private const float WaterLift = 0.61f;
        private const float HookHiddenDepth = 3f;

        /// <summary>
        /// FishBattle: the fish swims at 8 a tick 10 under the water, turns by up to 0.1 a tick, and every 60 to 139 ticks pulls to a side for 30.
        /// </summary>
        private const float FishSpeed = 8f;
        private const float FishDepth = 10f;
        private const float FishTurn = 0.1f;
        private const float FishRoam = 2.5132742f;
        private const float FishPullRoam = 1.2566371f;
        private const float FishRadius = 10f;
        private const int ChanceTicks = 30;
        private const int ChanceSoundTick = 28;
        private const int ChanceWaitBase = 60;
        private const int ChanceWaitRange = 80;
        private const float BattleFloatDistance = 15f;

        public readonly DarkCloud2LinePoint[] ArrayPoint;
        public readonly DarkCloud2LinePoint[] ArrayRodPoint;
        public readonly DarkCloud2TackleShape Float;
        private readonly DarkCloud2TackleShape BaitHook;
        private readonly DarkCloud2LinePoint FlyingPoint;
        private readonly DarkCloud2LinePoint FishPoint;
        private readonly float[] ArrayRodLength;
        private readonly float[] ArrayRodStiffness;
        private readonly float[] ArrayRodDamping;
        private readonly List<CollisionTriangle> ListTriangle;
        private readonly Random FishingRandom;

        /// <summary>
        /// The hook, or the lure in its place.
        /// </summary>
        public DarkCloud2TackleShape Hook;
        public bool HasLureRod;
        private bool HasLure;

        /// <summary>
        /// The first point out of the rod's tip and how far the next one is from it.
        /// </summary>
        public int Top;
        private float TopDistance;

        public float WaterLevel;
        public bool IsHookShown;

        private bool IsFlying;
        private int FlightTicks;
        private Vector3 FlightStart;
        private Vector3 FlightTarget;

        public bool IsInBattle;
        private float BattleLength;
        private float FishAngle;
        private int ChanceWait;

        /// <summary>
        /// The ticks left of the fish's pull and its side: 1 right, -1 left.
        /// </summary>
        public int ChanceTime;
        public int ChanceSide;

        public DarkCloud2FishingLine(Random FishingRandom)
        {
            this.FishingRandom = FishingRandom;
            ArrayPoint = CreatePoints(PointCount);
            ArrayRodPoint = CreatePoints(RodPointCount);
            FlyingPoint = new DarkCloud2LinePoint();
            FishPoint = new DarkCloud2LinePoint();
            Float = DarkCloud2TackleShape.CreateFloat();
            BaitHook = DarkCloud2TackleShape.CreateHook();
            Hook = BaitHook;
            ListTriangle = new List<CollisionTriangle>();
            ArrayRodLength = new float[RodPointCount];
            ArrayRodStiffness = new float[RodPointCount];
            ArrayRodDamping = new float[RodPointCount];
            for (int R = 0; R < RodPointCount; ++R)
            {
                ArrayRodStiffness[R] = (RodPointCount - R) * 0.3f / RodPointCount + 0.3f;
                ArrayRodDamping[R] = (RodPointCount - R) * 0.2f / RodPointCount + 0.2f;
            }

            HasLureRod = false;
            HasLure = false;
            Top = LastTop;
            TopDistance = PointDistance;
            WaterLevel = NoWater;
            IsHookShown = true;
        }

        private static DarkCloud2LinePoint[] CreatePoints(int Count)
        {
            DarkCloud2LinePoint[] ArrayNewPoint = new DarkCloud2LinePoint[Count];
            for (int P = 0; P < Count; ++P)
            {
                ArrayNewPoint[P] = new DarkCloud2LinePoint();
            }

            return ArrayNewPoint;
        }

        public Vector3 HookPosition
        {
            get
            {
                return ArrayPoint[HookIndex].Position;
            }
        }

        public Vector3 OldHookPosition
        {
            get
            {
                return ArrayPoint[HookIndex].OldPosition;
            }
        }

        public Vector3 FloatPosition
        {
            get
            {
                return ArrayPoint[FloatIndex].Position;
            }
        }

        public Vector3 FishPosition
        {
            get
            {
                return FishPoint.Position;
            }
        }

        public Vector3 RodTipPosition
        {
            get
            {
                return ArrayRodPoint[RodTip].Position;
            }
        }

        /// <summary>
        /// GetShowHari: the hook and what hangs from it are not drawn deep in the water.
        /// </summary>
        public bool IsHookVisible
        {
            get
            {
                return IsHookShown && HookPosition.Y >= WaterLevel - HookHiddenDepth;
            }
        }

        /// <summary>
        /// GetNowLineLength.
        /// </summary>
        public float Length
        {
            get
            {
                if (IsInBattle)
                {
                    return BattleLength;
                }

                return PointDistance * (HookIndex - Top) + TopDistance;
            }
        }

        /// <summary>
        /// InitRodPoint: the rod straight from its first frame to its tip, the line hanging 20 long from it, with a hook and its float.
        /// </summary>
        public void Reset(Vector3 RodStart, Vector3 RodEnd)
        {
            for (int R = 0; R < RodPointCount; ++R)
            {
                ArrayRodPoint[R].Place(Vector3.Lerp(RodStart, RodEnd, R / (float)(RodPointCount - 1)));
                if (R > 0)
                {
                    ArrayRodLength[R - 1] = Vector3.Distance(ArrayRodPoint[R].Position, ArrayRodPoint[R - 1].Position);
                }
            }

            Top = LastTop;
            TopDistance = PointDistance;
            for (int P = Top; P < PointCount; ++P)
            {
                ArrayPoint[P].Place(RodEnd - new Vector3(0f, PointDistance * (P - Top), 0f));
            }

            Float.Reset(FloatPosition);
            BaitHook.Reset(HookPosition);
            EndCast();
            IsInBattle = false;
            IsHookShown = true;
        }

        /// <summary>
        /// SetFishingMode and InitLureObj: what hangs at the end, a hook under its float, a lure of a length, or nothing on the lure rod.
        /// </summary>
        public void SetBaitTackle()
        {
            HasLureRod = false;
            HasLure = false;
            Hook = BaitHook;
        }

        public void SetLureTackle(bool HasLure, float LureLength)
        {
            HasLureRod = true;
            this.HasLure = HasLure;
            if (HasLure)
            {
                Hook = DarkCloud2TackleShape.CreateLure(LureLength);
            }
            else
            {
                Hook = DarkCloud2TackleShape.CreateEmpty();
            }

            Hook.Reset(HookPosition);
        }

        /// <summary>
        /// ExtendLine: gives line out, or takes it in when Amount is negative; false once it is all in.
        /// </summary>
        public bool Extend(float Amount)
        {
            if (IsInBattle)
            {
                BattleLength += Amount;
                if (BattleLength < LowestBattleLength)
                {
                    IsInBattle = false;
                    Top = LastTop;
                    TopDistance = PointDistance;
                    return false;
                }

                return true;
            }

            TopDistance += Amount;
            if (Amount > 0f)
            {
                while (TopDistance > PointDistance && Top > 0)
                {
                    TopDistance -= PointDistance;
                    --Top;
                    ArrayPoint[Top].Place(RodTipPosition);
                }

                TopDistance = Math.Min(TopDistance, PointDistance);
            }

            if (Amount < 0f)
            {
                while (TopDistance < 0f)
                {
                    TopDistance += PointDistance;
                    ++Top;
                }

                if (Top >= LastTop)
                {
                    Top = LastTop;
                    TopDistance = PointDistance;
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// PullUki: something tugs the hook down.
        /// </summary>
        public void PullHook(float Amount)
        {
            ArrayPoint[HookIndex].Velocity.Y -= Amount;
        }

        /// <summary>
        /// CastingLure: the hook flies to Target; the ticks it takes.
        /// </summary>
        public int Cast(Vector3 Target)
        {
            FlightStart = HookPosition;
            FlightTarget = Target;
            FlyingPoint.Place(FlightStart);
            Vector3 Direction = Target - FlightStart;
            Direction.Y = 0f;
            float Distance = 2f * Direction.Length();
            float Speed = (float)Math.Sqrt(FlightGravity * Distance / FlightSpeedDivisor);
            FlightTicks = (int)(Distance / Speed);
            Direction.Normalize();
            FlyingPoint.Velocity = Direction * Speed;
            FlyingPoint.Velocity.Y = Speed * FlightLift;
            IsFlying = true;
            return FlightTicks;
        }

        public void EndCast()
        {
            IsFlying = false;
            FlightTicks = 0;
        }

        /// <summary>
        /// CatchLine: the hook goes to Max's hand, by Reach a tick; false until it is there.
        /// </summary>
        public bool BringHook(Vector3 Target, float Reach)
        {
            Vector3 ToTarget = Target - HookPosition;
            bool IsReached = ToTarget.Length() < Reach;
            Vector3 NewPosition = Target;
            if (!IsReached)
            {
                NewPosition = HookPosition + Vector3.Normalize(ToTarget) * Reach;
            }

            ArrayPoint[HookIndex].Place(NewPosition);
            Hook.ArrayPoint[0].Place(NewPosition);
            return IsReached;
        }

        /// <summary>
        /// SlowLineVelo.
        /// </summary>
        public void SlowLine(float Rate)
        {
            for (int P = Top; P < PointCount; ++P)
            {
                ArrayPoint[P].Velocity *= Rate;
            }
        }

        /// <summary>
        /// ResetLineVelo: the line still under its tip.
        /// </summary>
        public void StraightenLine()
        {
            Vector3 TipPosition = ArrayPoint[Top].Position;
            for (int P = Top; P < PointCount; ++P)
            {
                ArrayPoint[P].Place(new Vector3(TipPosition.X, ArrayPoint[P].Position.Y, TipPosition.Z));
            }
        }

        /// <summary>
        /// InitFishBattle.
        /// </summary>
        public void StartBattle()
        {
            FishPoint.Place(HookPosition);
            BattleLength = Vector3.Distance(HookPosition, RodTipPosition);
            IsInBattle = true;
            FishAngle = 0f;
            ChanceWait = GetNextChanceWait();
            ChanceTime = 0;
        }

        public void EndBattle()
        {
            IsInBattle = false;
            ChanceWait = 0;
            ChanceTime = 0;
        }

        private int GetNextChanceWait()
        {
            return FishingRandom.Next(ChanceWaitRange) + ChanceWaitBase;
        }

        /// <summary>
        /// CheckRodActionChance: 1 while the rod is held against the fish's pull, -1 while it is held with it, else 0. IsSoundAsked once a pull.
        /// </summary>
        public int CheckPull(int RodSide, out bool IsSoundAsked)
        {
            IsSoundAsked = false;
            if (!IsInBattle || ChanceTime <= 0)
            {
                return 0;
            }

            int Product = RodSide * ChanceSide;
            if (Product == 0)
            {
                IsSoundAsked = ChanceTime == ChanceSoundTick;
            }

            return Product;
        }

        /// <summary>
        /// FishBattle: one tick of the fish around the way Max faces.
        /// </summary>
        public void StepFish(float Facing, DungeonCollision Collision)
        {
            if (!IsInBattle)
            {
                return;
            }

            float TargetAngle = Facing + ((float)FishingRandom.NextDouble() - 0.5f) * FishRoam;
            if (ChanceTime <= 0)
            {
                --ChanceWait;
                if (ChanceWait <= 0)
                {
                    ChanceTime = ChanceTicks;
                    ChanceSide = FishingRandom.Next(2) * 2 - 1;
                }
            }

            if (ChanceTime > 0)
            {
                TargetAngle = Facing - ChanceSide * (float)FishingRandom.NextDouble() * FishPullRoam;
                --ChanceTime;
                if (ChanceTime <= 0)
                {
                    ChanceWait = GetNextChanceWait();
                }
            }

            float Turn = MathHelper.WrapAngle(TargetAngle - FishAngle);
            FishAngle = MathHelper.WrapAngle(FishAngle + MathHelper.Clamp(Turn, -FishTurn, FishTurn));
            FishPoint.Velocity = new Vector3(FishSpeed * (float)Math.Sin(FishAngle), 0f, FishSpeed * (float)Math.Cos(FishAngle));
            FishPoint.Position.Y = WaterLevel - FishDepth;
            Vector3 Wanted = FishPoint.Position + FishPoint.Velocity;
            Vector3 Pushed = Collision.PushOutOfWalls(Wanted, FishRadius, FishRadius, 0);
            FishPoint.Position = new Vector3(Pushed.X, FishPoint.Position.Y, Pushed.Z);
        }

        /// <summary>
        /// CheckHit straight down over the ground a tick gathered: the highest of it between Top and Bottom.
        /// </summary>
        public static bool GetGroundHeight(List<CollisionTriangle> ListTriangle, Vector3 Position, float Top, float Bottom, out float Height)
        {
            Height = float.MinValue;
            foreach (CollisionTriangle ActiveTriangle in ListTriangle)
            {
                float TriangleHeight;
                if (ActiveTriangle.GetHeightAt(Position.X, Position.Z, out TriangleHeight) && TriangleHeight <= Top && TriangleHeight >= Bottom)
                {
                    Height = Math.Max(Height, TriangleHeight);
                }
            }

            return Height > float.MinValue;
        }

        /// <summary>
        /// RodStep: one tick of the rod, whose first two weights stand where the hand holds it, then of the line and what hangs from it.
        /// </summary>
        public void Step(Vector3 RodStart, Vector3 RodSecond, DungeonCollision Collision)
        {
            ArrayRodPoint[0].Place(RodStart);
            ArrayRodPoint[1].Place(RodSecond);
            if (IsFlying)
            {
                StepFlight();
            }

            for (int R = 2; R < RodPointCount; ++R)
            {
                ArrayRodPoint[R].OldPosition = ArrayRodPoint[R].Position;
                if (!IsInBattle)
                {
                    ArrayRodPoint[R].Position += ArrayRodPoint[R].Velocity;
                }
            }

            for (int P = Top; P < PointCount; ++P)
            {
                ArrayPoint[P].OldPosition = ArrayPoint[P].Position;
                ArrayPoint[P].Position += ArrayPoint[P].Velocity;
                ArrayPoint[P].Position.Y -= LineGravity;
            }

            Hook.Move();
            if (!HasLureRod)
            {
                Float.Move();
            }

            BendRod();
            if (IsInBattle)
            {
                HoldFish();
            }
            else
            {
                BindLine();
            }

            for (int R = 1; R < RodPointCount; ++R)
            {
                ArrayRodPoint[R].Velocity = (ArrayRodPoint[R].Position - ArrayRodPoint[R].OldPosition) * RodDamping;
                ArrayRodPoint[R].Velocity.Y -= RodGravity;
            }

            GatherTriangles(Collision);
            LandLine();
            if (FlightTicks <= 0)
            {
                EndCast();
            }

            if (IsFlying)
            {
                ArrayPoint[HookIndex].Position = FlyingPoint.Position;
                if (Top < HookIndex - 1)
                {
                    ArrayPoint[HookIndex - 1].Velocity = FlyingPoint.Velocity * 0.8f;
                }

                if (Top < HookIndex - 2)
                {
                    ArrayPoint[HookIndex - 2].Velocity = FlyingPoint.Velocity * 0.5f;
                }
            }

            float HookDamping = 1f;
            if (!IsHookShown)
            {
                HookDamping = HeldFishDamping;
            }

            Hook.Correct(ListTriangle, HookDamping);
            if (!HasLureRod)
            {
                Float.Correct(ListTriangle, 1f);
            }

            FloatLine();
            Hook.Float(WaterLevel);
            if (!HasLureRod)
            {
                Float.Float(WaterLevel);
            }
        }

        private void StepFlight()
        {
            FlyingPoint.Velocity.Y -= FlightGravity;
            float CastDistance = GetGroundDistance(FlightStart, FlightTarget);
            float FlownDistance = GetGroundDistance(FlightStart, FlyingPoint.Position);
            Vector3 FlightStep = FlyingPoint.Velocity;
            if (CastDistance * FlightBrakeStart < FlownDistance)
            {
                float Scale = (CastDistance - FlownDistance) / (CastDistance * (1f - FlightBrakeStart));
                FlightStep.X *= Scale;
                FlightStep.Z *= Scale;
                Extend(GetGroundDistance(Vector3.Zero, FlightStep));
            }
            else
            {
                if (Vector3.Distance(ArrayPoint[Top].Position, ArrayPoint[Top + 1].Position) > TopDistance)
                {
                    Extend(0.8f * GetGroundDistance(Vector3.Zero, FlightStep));
                }

                for (int P = Top + 1; P < HookIndex; ++P)
                {
                    Vector3 Pull = FlyingPoint.Position - ArrayPoint[P].Position;
                    if (Pull.LengthSquared() > 0f)
                    {
                        ArrayPoint[P].Velocity += Vector3.Normalize(Pull) * FlightPull;
                    }
                }
            }

            if (GetGroundDistance(FlightTarget, FlyingPoint.Position) < GetGroundDistance(Vector3.Zero, FlightStep))
            {
                FlightStep.X = 0f;
                FlightStep.Z = 0f;
                FlyingPoint.Velocity.X = 0f;
                FlyingPoint.Velocity.Z = 0f;
                FlyingPoint.Position.X = FlightTarget.X;
                FlyingPoint.Position.Z = FlightTarget.Z;
            }

            FlyingPoint.Position += FlightStep;
            ArrayPoint[HookIndex].Place(FlyingPoint.Position);
            --FlightTicks;
        }

        private static float GetGroundDistance(Vector3 First, Vector3 Second)
        {
            return new Vector2(Second.X - First.X, Second.Z - First.Z).Length();
        }

        /// <summary>
        /// The two passes over the rod: its tip toward the line or the fish, each weight back in line with its neighbours from the tip down, then
        /// each length and its straightness from the hand up.
        /// </summary>
        private void BendRod()
        {
            for (int I = 0; I < 2; ++I)
            {
                if (IsInBattle)
                {
                    DarkCloud2LinePoint.Bind(ArrayRodPoint[RodTip], FishPoint, BattleLength, 0.2f);
                }
                else
                {
                    DarkCloud2LinePoint.Bind(ArrayRodPoint[RodTip], ArrayPoint[Top], 0f, 0.8f);
                }

                for (int R = RodTip - 1; R >= 2; --R)
                {
                    Vector3 Segment = ArrayRodPoint[R].Position - ArrayRodPoint[R - 1].Position;
                    Vector3 Bend = (ArrayRodPoint[R + 1].Position - ArrayRodPoint[R - 1].Position) * 0.5f - Segment;
                    Segment = Vector3.Normalize(Segment + Bend * ArrayRodDamping[R - 1]) * ArrayRodLength[R - 1];
                    ArrayRodPoint[R].Position = ArrayRodPoint[R - 1].Position + Segment;
                }

                for (int R = 1; R < RodTip; ++R)
                {
                    Vector3 Direction = Vector3.Normalize(ArrayRodPoint[R].Position - ArrayRodPoint[R - 1].Position);
                    Vector3 Segment = ArrayRodPoint[R + 1].Position - ArrayRodPoint[R].Position;
                    Segment += (Direction * ArrayRodLength[R] - Segment) * ArrayRodStiffness[R];
                    ArrayRodPoint[R + 1].Position = ArrayRodPoint[R].Position + Vector3.Normalize(Segment) * ArrayRodLength[R];
                }
            }
        }

        /// <summary>
        /// The end of the line stays on the fish and the float 15 before it.
        /// </summary>
        private void HoldFish()
        {
            Vector3 ToFish = Vector3.Normalize(FishPoint.Position - RodTipPosition);
            Vector3 HeldFloatPosition = FishPoint.Position - ToFish * BattleFloatDistance;
            ArrayPoint[HookIndex].Place(FishPoint.Position);
            for (int I = 0; I < 4; ++I)
            {
                Hook.ArrayPoint[0].Place(FishPoint.Position);
                Hook.KeepLengths();
                if (!HasLureRod)
                {
                    ArrayPoint[FloatIndex].Place(HeldFloatPosition);
                    Float.ArrayPoint[0].Place(HeldFloatPosition);
                    Float.KeepLengths();
                }
            }
        }

        /// <summary>
        /// BindFishObj.
        /// </summary>
        private void BindLine()
        {
            ArrayPoint[Top].Place(RodTipPosition);
            for (int I = 0; I < 4; ++I)
            {
                for (int P = Top; P < HookIndex; ++P)
                {
                    float Share = 0.5f;
                    if (P >= LastTop)
                    {
                        Share = 0.52f;
                    }

                    float SegmentLength = PointDistance;
                    if (P == Top)
                    {
                        SegmentLength = TopDistance;
                    }

                    DarkCloud2LinePoint.Bind(ArrayPoint[P], ArrayPoint[P + 1], SegmentLength, Share);
                }

                if (IsFlying)
                {
                    ArrayPoint[HookIndex].Position = FlyingPoint.Position;
                }

                if (!HasLureRod || HasLure)
                {
                    DarkCloud2LinePoint.Bind(ArrayPoint[HookIndex], Hook.ArrayPoint[0], 0f, 0.45f);
                }

                Hook.KeepLengths();
                if (!HasLureRod)
                {
                    DarkCloud2LinePoint.Bind(ArrayPoint[FloatIndex], Float.ArrayPoint[0], 0f, 0.4f);
                    Float.KeepLengths();
                }

                ArrayPoint[Top].Place(RodTipPosition);
            }
        }

        private void GatherTriangles(DungeonCollision Collision)
        {
            Vector3 Lowest = ArrayPoint[Top].Position;
            Vector3 Highest = Lowest;
            for (int P = Top; P < PointCount; ++P)
            {
                Lowest = Vector3.Min(Lowest, ArrayPoint[P].Position);
                Highest = Vector3.Max(Highest, ArrayPoint[P].Position);
            }

            Vector3 Reach = new Vector3(CollisionReach);
            Collision.GetTrianglesInBox(new BoundingBox(Lowest - Reach, Highest + Reach), ListTriangle);
            for (int T = ListTriangle.Count - 1; T >= 0; --T)
            {
                if (ListTriangle[T].GroundKind == FishingWaterKind || (ListTriangle[T].IgnoreMask & LineCollisionMode) != 0)
                {
                    ListTriangle.RemoveAt(T);
                }
            }
        }

        private void LandLine()
        {
            for (int P = Top; P < PointCount; ++P)
            {
                DarkCloud2LinePoint ActivePoint = ArrayPoint[P];
                float Damping = LineDamping;
                float PreviousHeight = ArrayPoint[Math.Max(Top, P - 1)].Position.Y;
                float NextHeight = ArrayPoint[Math.Min(HookIndex, P + 1)].Position.Y;
                float Highest = Math.Max(ActivePoint.Position.Y, Math.Max(PreviousHeight, NextHeight)) + GroundProbeRise;
                float Lowest = Math.Min(ActivePoint.Position.Y, Math.Min(PreviousHeight, NextHeight)) - GroundProbeDepth;
                float Height;
                if (GetGroundHeight(ListTriangle, ActivePoint.Position, Highest, Lowest, out Height) && Height + 1f >= ActivePoint.Position.Y)
                {
                    ActivePoint.Position.Y += LineGroundShare * (Height + 1f - ActivePoint.Position.Y);
                    if (P == HookIndex)
                    {
                        Damping *= HookGroundDamping;
                    }
                    else
                    {
                        Damping *= LineGroundDamping;
                    }
                }

                ActivePoint.Velocity = (ActivePoint.Position - ActivePoint.OldPosition) * Damping;
            }
        }

        private void FloatLine()
        {
            for (int P = Top; P < HookIndex; ++P)
            {
                if (P == FloatIndex && !HasLureRod)
                {
                    continue;
                }

                DarkCloud2LinePoint ActivePoint = ArrayPoint[P];
                if (ActivePoint.Position.Y < WaterLevel)
                {
                    if (ActivePoint.Position.Y < WaterLevel - WaterDepth)
                    {
                        ActivePoint.Velocity *= WaterDamping;
                    }

                    ActivePoint.Velocity.Y += Math.Min(WaterLift, WaterLevel - ActivePoint.Position.Y);
                }
            }
        }

        /// <summary>
        /// ParaBlend: a point of the curve through the rod's weights, Share of the way from the hand to the tip.
        /// </summary>
        public Vector3 GetRodCurve(float Share)
        {
            int Index = Math.Min(RodPointCount - 1, (int)(Share * (RodPointCount - 1)));
            float Local = Share * (RodPointCount - 1) - Index;
            return Vector3.CatmullRom(ArrayRodPoint[Math.Max(0, Index - 1)].Position, ArrayRodPoint[Index].Position,
                ArrayRodPoint[Math.Min(RodPointCount - 1, Index + 1)].Position, ArrayRodPoint[Math.Min(RodPointCount - 1, Index + 2)].Position, Local);
        }
    }
}
