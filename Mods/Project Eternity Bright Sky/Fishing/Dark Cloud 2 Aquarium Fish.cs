using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish in a tank of the aquarium (CAquaFish in menu/menuaqua.cpp): what it is about, how it swims, what a meal does to it, and the picture
    /// shown over its head (CAquaFishEff). One Step is one frame of the aquarium, 30 a second.
    /// </summary>
    public class DarkCloud2AquariumFish
    {
        /// <summary>
        /// AQUA_FISH_THINK.
        /// </summary>
        public enum Thoughts { Rest, Swim, FoodLook, FoodEat, Battle, BattleRest, LoveSearch, LoveChase }

        /// <summary>
        /// AQUA_FISH_ACTION: the part of a fight a fish is in.
        /// </summary>
        public enum Phases { Approach, SwingStart, Swing, RestMove, Rest }

        /// <summary>
        /// AQUA_FISH_EFF: the picture over the fish.
        /// </summary>
        public enum Marks { None, Heart, Note, Alert }

        private const string MotionNormal = "通常";
        private const string MotionLively = "バトル（元気）";

        private const int GrowthLimit = 10;
        private const int GrowthRestart = -2;
        private const int SizeLimit = 2000;
        private const int WeightLimit = 60000;
        private const int ElectricFeedsLeft = 200;
        private const int BattleHitGoal = 180;

        private const float BodyHeight = 18f;
        private const float ScaleBase = 0.6f;
        private const float ScaleLimit = 0.95f;
        private const float PitchLimit = MathHelper.Pi / 10f;
        private const float ChargeStep = MathHelper.Pi / 30f;
        private const float WaveStep = MathHelper.Pi / 60f;

        /// <summary>
        /// Swimming round, a fish turns once past half the width, whatever its depth.
        /// </summary>
        private const float RoundWidth = 0.5f;
        private const int WallPatience = 240;
        private const int SwimTime = 600;
        private const int FlashTime = 30;
        private const int MarkFade = 15;
        private const int ShortMarkTime = 300;
        private const int LongMarkTime = 4000;
        private const int EagerMarkTime = 30000;

        /// <summary>
        /// dirtbl: the way a fish swimming round turns to past each corner, by the way it goes round.
        /// </summary>
        private const float AlmostHalfTurn = 3.1101768f;
        private static readonly float[][] ArrayRoundTurn =
            {
                new float[] { MathHelper.PiOver2, -AlmostHalfTurn, 0f, -MathHelper.PiOver2 },
                new float[] { 0f, MathHelper.PiOver2, -MathHelper.PiOver2, -AlmostHalfTurn }
            };

        public readonly PartyBagSlot Slot;
        public readonly DarkCloud2Fish Data;
        public readonly ActionMotion Motion;
        private readonly DarkCloud2FishKind Kind;
        private readonly Random FishRandom;

        public Vector3 Position;
        public Vector3 Move;
        public Vector3 TargetPosition;
        public float Pitch;
        public float Yaw;
        public float TargetPitch;
        public float TargetYaw;

        /// <summary>
        /// turn: how far the pitch turns a frame, and in how many frames the fish would turn half a turn.
        /// </summary>
        public float PitchStep;
        public float HalfTurnFrames;

        public Thoughts Thought;
        public int ThoughtTimer;
        public int ActionTimer;
        public float Slowing;
        public Phases Phase;
        public int HitCount;
        public DarkCloud2AquariumFish Target;
        public float Scale;
        public float Radius;
        public int Fatigue;
        public int FatigueLimit;

        /// <summary>
        /// What the last move ran into (AQUA_FISH_COL).
        /// </summary>
        public bool IsOnWall;
        public bool IsOnOrnament;
        public bool IsOnTarget;
        public bool IsOnFish;

        /// <summary>
        /// The bait just eaten, until its effects are counted.
        /// </summary>
        public int EatenItem;
        public Marks Mark;
        public int MarkTimer;

        private int RoundWay;
        private float RoundDepth;
        private float RoundWave;
        private float RoundSpeed;
        private float RoundSpeedLimit;
        private int WallTime;
        private float ChargeAngle;
        private int FlashCount;

        /// <summary>
        /// Low on health, it glows red part of the time.
        /// </summary>
        public bool IsFlashing
        {
            get
            {
                return Data.Health < 30 && FlashCount < 14;
            }
        }

        public float MarkOpacity
        {
            get
            {
                if (MarkTimer < MarkFade)
                {
                    return Math.Max(0, MarkTimer) / (float)MarkFade;
                }

                return 1f;
            }
        }

        public DarkCloud2AquariumFish(PartyBagSlot Slot, ActionMotion Motion, Random FishRandom)
        {
            this.Slot = Slot;
            this.Motion = Motion;
            this.FishRandom = FishRandom;
            Data = Slot.Fish;
            Kind = DarkCloud2FishTable.GetKindOfItem(Slot.ItemNumber);
            Position = Vector3.Zero;
            Move = Vector3.Zero;
            TargetPosition = Vector3.Zero;
            Pitch = 0f;
            Yaw = GetRandom(MathHelper.TwoPi) - MathHelper.Pi;
            TargetPitch = 0f;
            TargetYaw = Yaw;
            PitchStep = MathHelper.Pi / 100f;
            HalfTurnFrames = 1f;
            Thought = Thoughts.Rest;
            ThoughtTimer = FishRandom.Next(41) + 10;
            ActionTimer = 0;
            Slowing = 1f;
            Phase = Phases.Approach;
            HitCount = 0;
            Target = null;
            Fatigue = 0;
            FatigueLimit = (Data.ArrayStat[(int)DarkCloud2Fish.Stats.Stamina] / 10 + FishRandom.Next(20) + 26) * 20;
            EatenItem = 0;
            Mark = Marks.None;
            MarkTimer = 0;
            RoundWay = 0;
            RoundDepth = 0f;
            RoundWave = 0f;
            RoundSpeed = 0f;
            RoundSpeedLimit = 0f;
            WallTime = 0;
            ChargeAngle = 0f;
            FlashCount = 0;
            SetScale();
        }

        private float GetRandom(float Range)
        {
            return (float)FishRandom.NextDouble() * Range;
        }

        /// <summary>
        /// SetAdjustScale: the fish's size against its kind's, up to a limit.
        /// </summary>
        private void SetScale()
        {
            Scale = Math.Min(ScaleLimit, ScaleBase * Data.Size / Kind.BreedSize);
            Radius = BodyHeight * (Scale / ScaleBase);
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateTranslation(0f, 0f, BodyHeight / 6f) * Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Pitch) * Matrix.CreateRotationY(Yaw)
                * Matrix.CreateTranslation(Position);
        }

        public void ShowMark(Marks NewMark)
        {
            Mark = NewMark;
            MarkTimer = ShortMarkTime;
            if (NewMark == Marks.Alert)
            {
                MarkTimer = EagerMarkTime;
            }
        }

        public void ClearMark()
        {
            Mark = Marks.None;
            MarkTimer = 0;
        }

        public void StepMark()
        {
            if (Mark == Marks.None)
            {
                return;
            }

            --MarkTimer;
            if (MarkTimer <= 0)
            {
                ClearMark();
            }
        }

        private void SetMotion(string MotionName)
        {
            Motion.SetMotion(MotionName, 0);
        }

        /// <summary>
        /// NormalGetNextVelo.
        /// </summary>
        public void MoveToTarget(float Speed)
        {
            Move = GetTargetDirection() * Speed;
        }

        /// <summary>
        /// NormalGetNextRot.
        /// </summary>
        public void TurnToTarget()
        {
            Vector3 Direction = GetTargetDirection();
            TargetPitch = (float)Math.Atan2(Math.Sqrt(Direction.X * Direction.X + Direction.Z * Direction.Z), Direction.Y);
            if (Direction.Y > 0f)
            {
                TargetPitch = -TargetPitch;
            }

            TargetYaw = (float)Math.Atan2(Direction.X, Direction.Z);
        }

        private Vector3 GetTargetDirection()
        {
            Vector3 Direction = TargetPosition - Position;
            if (Direction.LengthSquared() <= 0f)
            {
                return Vector3.Zero;
            }

            return Vector3.Normalize(Direction);
        }

        /// <summary>
        /// CalcMoveSpeed: the speed a fish's boost, or its stamina after a mate, makes of one.
        /// </summary>
        public float GetMoveSpeed(float Speed)
        {
            float Limit = 3f;
            switch (Thought)
            {
                case Thoughts.Battle:
                    Speed *= 0.65f + 0.024f * Data.ArrayStat[(int)DarkCloud2Fish.Stats.Boost];
                    Limit = 4.4f;
                    break;

                case Thoughts.BattleRest:
                    Speed *= 0.65f + 0.024f * Data.ArrayStat[(int)DarkCloud2Fish.Stats.Boost];
                    break;

                case Thoughts.LoveSearch:
                case Thoughts.LoveChase:
                    Speed *= 0.4f + 0.02f * Data.ArrayStat[(int)DarkCloud2Fish.Stats.Stamina];
                    break;
            }

            return Math.Min(Limit, Speed);
        }

        public void AddFatigue(int Amount)
        {
            Fatigue = Math.Max(0, Fatigue + Amount);
        }

        public void StartRest()
        {
            TargetPitch = 0f;
            ActionTimer = FishRandom.Next(130) + 100;
            Slowing = 0.8f;
            SetMotion(MotionNormal);
            Motion.StepRate = 0.5f;
            Thought = Thoughts.Rest;
        }

        public void StartSwim()
        {
            ActionTimer = 0;
            SetMotion(MotionNormal);
            RoundWay = FishRandom.Next(2);
            RoundDepth = GetRandom(0.02f) - 0.01f;
            RoundSpeedLimit = 0.12f + GetRandom(0.2f) - 0.1f;
            RoundSpeed = 0f;
            RoundWave = GetRandom(MathHelper.TwoPi) - MathHelper.Pi;
            HalfTurnFrames = 50f + GetRandom(5f) - 2.5f;
            ThoughtTimer = 0;
            Thought = Thoughts.Swim;
        }

        public void StartFoodLook(Vector3 FoodPosition)
        {
            TargetPosition = FoodPosition;
            ActionTimer = (FishRandom.Next(4) + 4) * 30;
            Slowing = 0.7f;
            HalfTurnFrames = 15f;
            Thought = Thoughts.FoodLook;
        }

        public void StartFoodEat(Vector3 FoodPosition)
        {
            SetMotion(MotionLively);
            TargetPosition = FoodPosition;
            Vector3 Direction = GetTargetDirection();
            TargetYaw = (float)Math.Atan2(Direction.X, Direction.Z);
            ThoughtTimer = 0;
            PitchStep = MathHelper.Pi / 24f;
            HalfTurnFrames = 24f;
            ShowMark(Marks.Alert);
            EatenItem = 0;
            Thought = Thoughts.FoodEat;
        }

        /// <summary>
        /// A fish with nobody to fight rests a while.
        /// </summary>
        public void StartBattle(DarkCloud2AquariumFish NewTarget)
        {
            Target = NewTarget;
            if (Target == null)
            {
                Thought = Thoughts.BattleRest;
                ThoughtTimer = FishRandom.Next(300) + 300;
                return;
            }

            ThoughtTimer = FishRandom.Next(210) + 150;
            Thought = Thoughts.Battle;
        }

        public void StartBattleRest()
        {
            TargetPosition = new Vector3(GetRandom(60f) - 30f, 17f + GetRandom(27f), GetRandom(34f) - 17f);
            MoveToTarget(0.05f);
            HalfTurnFrames = 24f;
            Phase = Phases.RestMove;
            Thought = Thoughts.BattleRest;
        }

        public void StartLoveChase(DarkCloud2AquariumFish Mate)
        {
            Target = Mate;
            SetMotion(MotionLively);
            Thought = Thoughts.LoveChase;
            ThoughtTimer = FishRandom.Next(101) + 140;
            ShowMark(Marks.Heart);
        }

        /// <summary>
        /// MoveActionRound: straight ahead, up and down in a wave, turned back past each corner and up over the ornaments.
        /// </summary>
        public void SwimRound()
        {
            float[] ArrayTurn = ArrayRoundTurn[RoundWay];
            float HalfWidth = DarkCloud2Aquarium.HalfWidth * RoundWidth;
            float HalfDepth = DarkCloud2Aquarium.HalfDepth * RoundDepth;
            float NewYaw = TargetYaw;
            if (Position.X < -HalfWidth)
            {
                if (Position.Z < -HalfDepth)
                {
                    NewYaw = ArrayTurn[0];
                }
                else if (Position.Z > HalfDepth)
                {
                    NewYaw = ArrayTurn[1];
                }
            }
            else if (Position.X > HalfWidth)
            {
                if (Position.Z < -HalfDepth)
                {
                    NewYaw = ArrayTurn[2];
                }
                else if (Position.Z > HalfDepth)
                {
                    NewYaw = ArrayTurn[3];
                }
            }
            else if (IsOnWall)
            {
                ++WallTime;
                if (WallTime > WallPatience)
                {
                    NewYaw = MathHelper.PiOver2;
                    if ((RoundWay == 0 && Position.Z >= 0f) || (RoundWay == 1 && Position.Z < 0f))
                    {
                        NewYaw = -MathHelper.PiOver2;
                    }

                    WallTime = 0;
                }
            }
            else
            {
                WallTime = 0;
            }

            RoundSpeed = Math.Min(RoundSpeedLimit, RoundSpeed + 0.01f);
            TargetYaw = NewYaw;
            RoundWave = MathHelper.WrapAngle(RoundWave + WaveStep);
            Vector3 Direction = new Vector3((float)Math.Sin(Yaw), 0.1f * (float)Math.Sin(RoundWave), (float)Math.Cos(Yaw));
            if (IsOnOrnament)
            {
                Direction.Y += 0.2f;
            }

            Move = Direction * RoundSpeed;
        }

        /// <summary>
        /// MoveActionBattle: up to the other fish, a step back once it touches it, and at it again.
        /// </summary>
        public void Fight()
        {
            if (Target == null)
            {
                StartBattle(null);
                return;
            }

            if (Phase == Phases.Approach)
            {
                TargetPosition = Target.Position;
                MoveToTarget(GetMoveSpeed(0.24f));
                TurnToTarget();
                --ThoughtTimer;
            }

            if (Phase == Phases.SwingStart)
            {
                ChargeAngle = 0f;
                Phase = Phases.Swing;
                SetMotion(MotionLively);
                Motion.StepRate = 1f;
            }

            if (Phase != Phases.Swing)
            {
                return;
            }

            ChargeAngle += ChargeStep;
            if (ChargeAngle > MathHelper.Pi)
            {
                ChargeAngle = MathHelper.Pi;
                TargetPosition = Target.Position;
            }

            if (ChargeAngle < MathHelper.Pi)
            {
                ChargeAngle += ChargeStep;
                if (Math.Abs(ChargeAngle - 28f * ChargeStep) <= ChargeStep)
                {
                    Mark = Marks.Alert;
                    MarkTimer = LongMarkTime;
                }

                float Reach = 0.5f * (float)Math.Sin(MathHelper.WrapAngle(MathHelper.PiOver2 + ChargeAngle));
                Vector3 Offset = Target.Position - Position;
                if (Offset.LengthSquared() > 0f)
                {
                    Offset.Normalize();
                }

                TargetPosition = Target.Position + Offset * Reach;
            }
            else if (IsOnTarget)
            {
                ChargeAngle = 0f;
                Phase = Phases.Approach;
                ClearMark();
                Motion.StepRate = 0.5f;
            }
            else
            {
                MoveToTarget(GetMoveSpeed(0.3f));
                TurnToTarget();
                --ThoughtTimer;
            }
        }

        /// <summary>
        /// The end of ColCheck: the fish turns to its target angles, the pitch kept low.
        /// </summary>
        public void Turn()
        {
            Yaw = GetTurned(Yaw, TargetYaw, MathHelper.Pi / HalfTurnFrames);
            Pitch = MathHelper.Clamp(GetTurned(Pitch, TargetPitch, PitchStep), -PitchLimit, PitchLimit);
        }

        /// <summary>
        /// mgAngleInterpolate in steps.
        /// </summary>
        private static float GetTurned(float From, float To, float Step)
        {
            float Left = MathHelper.WrapAngle(To - From);
            if (Math.Abs(Left) <= Step)
            {
                return To;
            }

            return MathHelper.WrapAngle(From + Math.Sign(Left) * Step);
        }

        /// <summary>
        /// ParamStep's fight: enough hits make the fish better at it. True when it got better.
        /// </summary>
        public bool LearnFight()
        {
            if (Thought != Thoughts.Battle || HitCount <= BattleHitGoal)
            {
                return false;
            }

            HitCount = 0;
            int Before = Data.ArrayStat[(int)DarkCloud2Fish.Stats.Battle];
            if (Before >= DarkCloud2Fish.StatLimit)
            {
                return false;
            }

            ++Data.ArrayStat[(int)DarkCloud2Fish.Stats.Battle];
            Data.LimitStats(FishRandom);
            ShowMark(Marks.Note);
            return Data.ArrayStat[(int)DarkCloud2Fish.Stats.Battle] > Before;
        }

        /// <summary>
        /// ParamStep's meal: what the bait adds, the other sex from a carrot, the electric fish from its worm, and the growth. A fish that ate all
        /// it can in its life only gets the meal's other effects.
        /// </summary>
        public void Digest(DarkCloud2AquariumFood.FoodRow Food)
        {
            if (!Data.HasFlag(DarkCloud2Fish.FlagFeedLimitReached))
            {
                Data.ArrayStat[(int)DarkCloud2Fish.Stats.Stamina] += Food.Stamina;
                Data.ArrayStat[(int)DarkCloud2Fish.Stats.Boost] += Food.Boost;
                Data.ArrayStat[(int)DarkCloud2Fish.Stats.Endurance] += Food.Endurance;
                Data.ArrayStat[(int)DarkCloud2Fish.Stats.Tenacity] += Food.Tenacity;
                Data.GrowCount += Food.Growth;
                Data.Timer += DarkCloud2AquariumFood.MealTime;
            }

            Data.BreedFeedsLeft = Math.Max(0, Data.BreedFeedsLeft - 1);
            if (Food.ItemNumber == DarkCloud2AquariumFood.ItemCarrot)
            {
                if (Data.Sex == DarkCloud2Fish.Sexes.Male)
                {
                    Data.Sex = DarkCloud2Fish.Sexes.Female;
                }
                else
                {
                    Data.Sex = DarkCloud2Fish.Sexes.Male;
                }
            }

            Data.Flags |= DarkCloud2Fish.FlagRaised;
            if (Data.GrowCount > GrowthLimit)
            {
                int Growth = FishRandom.Next(3) + 1;
                Data.Size += Growth;
                Data.Weight += Growth * (FishRandom.Next(3) + 3);
                Data.GrowCount = GrowthRestart;
            }

            Data.Size = Math.Min(SizeLimit, Data.Size);
            Data.Weight = Math.Min(WeightLimit, Data.Weight);
            Data.LimitStats(FishRandom);
            SetScale();
            if (Food.ItemNumber == DarkCloud2AquariumFood.ItemElectricWorm)
            {
                Data.Flags |= DarkCloud2Fish.FlagElectric;
                Data.FeedsLeft = ElectricFeedsLeft;
            }

            if (!Data.HasFlag(DarkCloud2Fish.FlagElectric))
            {
                --Data.FeedsLeft;
                if (Data.FeedsLeft <= 0)
                {
                    Data.FeedsLeft = 0;
                    Data.Flags |= DarkCloud2Fish.FlagFeedLimitReached;
                }
            }

            EatenItem = 0;
        }

        public void StepFlash()
        {
            ++FlashCount;
            if (FlashCount >= FlashTime)
            {
                FlashCount = 0;
            }
        }

        public bool HasSwumEnough()
        {
            return ThoughtTimer >= SwimTime;
        }
    }
}
