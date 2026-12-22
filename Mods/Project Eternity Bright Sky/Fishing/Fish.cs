using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A fish of a fishing spot (CFish): it swims or rests, turning where it pleases, and every second or so may notice the bait near it, come
    /// to it, nibble, bite, and leave it. Hooked, it fights at the end of the line; landed, it shows its own model instead of the shadow all
    /// swimming fish share, still, for the hook to carry.
    /// </summary>
    public class Fish
    {
        public enum Actions { None, ApproachFood, EatFood, BiteHook, Leave, Landed, Battle }
        public enum Moves { Unset, Stop, Swim, Landed, Battle }

        private const float TurnStep = 0.05f;
        private const float SpeedStep = 0.01f;
        private const float BattleRate = 2f;
        private const float NoticeRate = 0.3f;
        private const float NibbleRate = 0.5f;
        private const float LeaveRate = 0.1f;
        private const float FoodReach = 1f;
        private const int ChanceScale = 1000;
        private const int ShortestTime = 20;
        private const int ActionTimeRange = 30;
        private const int MoveTimeRange = 100;
        private const int SwimTime = 30;
        private const float SwimSpeed = 0.2f;
        private const float SwimSpeedRange = 0.5f;
        private const float ApproachSpeed = 0.1f;
        private const float FastSpeed = 0.5f;
        private const float BiteSway = 0.2f;
        private const float ShadowModelSize = 25f;
        private const float WidthRate = 2f;
        private const int DeviationRolls = 12;
        private const float DeviationCenter = 6f;

        private const float CentimetresPerUnit = 10f;

        private const int SwimMotion = 0;
        private const int FastMotion = 1;
        private const int RestMotion = 6;

        public readonly int Kind;
        public readonly FishKind Definition;
        public readonly DungeonEventCharacter Shadow;

        /// <summary>
        /// The size chosen for it, ten times as much in centimetres.
        /// </summary>
        public readonly float Size;

        /// <summary>
        /// angle_model: the fish itself, loaded as it is landed.
        /// </summary>
        public DungeonEventCharacter LandedCharacter;
        public Actions Action;
        public Moves Move;
        public Vector3 Position;
        public float Facing;

        /// <summary>
        /// Taken off the hook (fish_kind -1): it neither moves nor shows any more.
        /// </summary>
        public bool IsGone;

        private readonly Random Randomizer;
        private int Bait;
        private Vector3 FoodPosition;
        private float FoodRadius;
        private int ActionTimer;
        private int MoveTimer;
        private float TargetFacing;
        private float TargetSpeed;
        private float Speed;

        public Fish(int Kind, DungeonEventCharacter Shadow, Random Randomizer)
        {
            this.Kind = Kind;
            this.Shadow = Shadow;
            this.Randomizer = Randomizer;
            Definition = FishKind.ArrayKind[Kind];
            Size = Definition.GetSize(GetDeviation(Randomizer));
            LandedCharacter = null;
            Position = Vector3.Zero;
            Facing = 0f;
            IsGone = false;
            Bait = FishingBait.NoBait;
            FoodPosition = Vector3.Zero;
            FoodRadius = -1f;
            ActionTimer = 0;
            MoveTimer = 0;
            TargetFacing = 0f;
            TargetSpeed = 0f;
            Speed = 0f;
            Release();
        }

        public int Centimetres
        {
            get
            {
                return (int)(Size * CentimetresPerUnit);
            }
        }

        public int Points
        {
            get
            {
                return Definition.GetPoints(Size);
            }
        }

        /// <summary>
        /// FishingInitFishStatus: it swims freely again.
        /// </summary>
        public void Release()
        {
            Action = Actions.None;
            Move = Moves.Unset;
        }

        public void SetFood(int NewBait, Vector3 NewPosition, float NewRadius)
        {
            Bait = NewBait;
            FoodPosition = NewPosition;
            FoodRadius = NewRadius;
        }

        public void StartBattle()
        {
            Move = Moves.Battle;
            Action = Actions.Battle;
        }

        public void Land(DungeonEventCharacter NewLandedCharacter)
        {
            LandedCharacter = NewLandedCharacter;
            Move = Moves.Landed;
            Action = Actions.Landed;
            TargetSpeed = 0f;
            if (LandedCharacter != null)
            {
                LandedCharacter.SetMotion(FastMotion, false, false);
                LandedCharacter.Scale = new Vector3(Size / Definition.ModelSize);
            }
        }

        /// <summary>
        /// A tick (CFish::Step). Collision holds it in the water's walls; without one it goes where it likes.
        /// </summary>
        public void Step(DungeonCollision Collision)
        {
            if (IsGone)
            {
                return;
            }

            if (Action == Actions.Landed)
            {
                if (LandedCharacter != null)
                {
                    LandedCharacter.Step();
                }

                return;
            }

            if (ActionTimer < 0 || Action == Actions.None)
            {
                ChooseAction();
            }

            if (MoveTimer <= 0)
            {
                ChooseMove();
            }

            float ActiveTurnStep = TurnStep;
            float ActiveSpeedStep = SpeedStep;
            SetTargets();
            if (Action == Actions.Battle)
            {
                ActiveTurnStep *= BattleRate;
                ActiveSpeedStep *= BattleRate;
            }

            --MoveTimer;
            --ActionTimer;
            Facing = GetTurnedAngle(Facing, TargetFacing, ActiveTurnStep);
            if (Speed < TargetSpeed)
            {
                Speed = Math.Min(Speed + ActiveSpeedStep, TargetSpeed);
            }
            else if (Speed > TargetSpeed)
            {
                Speed = Math.Max(Speed - ActiveSpeedStep, TargetSpeed);
            }

            StepShadow();
            MoveInWater(Position + new Vector3(Speed * (float)Math.Sin(Facing), 0f, Speed * (float)Math.Cos(Facing)), Collision);
            Shadow.Position = Position;
            Shadow.Rotation = new Vector3(0f, Facing, 0f);
            Shadow.Scale = new Vector3(Size / ShadowModelSize);
        }

        /// <summary>
        /// AngleInterpolate in its step mode: Step nearer To by the shorter way round.
        /// </summary>
        public static float GetTurnedAngle(float From, float To, float Step)
        {
            float Delta = MathHelper.WrapAngle(To - From);
            if (Math.Abs(Delta) <= Step)
            {
                return To;
            }

            if (Delta < 0f)
            {
                return MathHelper.WrapAngle(From - Step);
            }

            return MathHelper.WrapAngle(From + Step);
        }

        /// <summary>
        /// nrnd: twelve rolls from 0 to 1, less 6.
        /// </summary>
        private static float GetDeviation(Random DeviationRandomizer)
        {
            float Deviation = -DeviationCenter;
            for (int R = 0; R < DeviationRolls; ++R)
            {
                Deviation += (float)DeviationRandomizer.NextDouble();
            }

            return Deviation;
        }

        private void ChooseAction()
        {
            ActionTimer = ShortestTime + Randomizer.Next(ActionTimeRange);
            switch (Action)
            {
                case Actions.None:
                    if (Bait >= 0 && IsNearFood(FoodRadius) && IsLucky(GetTaste() * NoticeRate))
                    {
                        Action = Actions.ApproachFood;
                    }
                    break;

                case Actions.ApproachFood:
                    if (IsNearFood(FoodReach) && IsLucky(GetTaste() * NibbleRate))
                    {
                        Action = Actions.EatFood;
                    }

                    if (IsLeaving())
                    {
                        Action = Actions.Leave;
                        ActionTimer >>= 1;
                    }
                    break;

                case Actions.EatFood:
                    if (IsNearFood(FoodReach) && IsLucky(GetTaste() * NibbleRate))
                    {
                        Action = Actions.BiteHook;
                    }

                    if (IsLeaving())
                    {
                        Action = Actions.Leave;
                    }
                    break;

                case Actions.BiteHook:
                    Action = Actions.Leave;
                    ActionTimer *= 2;
                    break;

                case Actions.Leave:
                    Action = Actions.None;
                    break;
            }
        }

        private void ChooseMove()
        {
            if (Move == Moves.Unset || Randomizer.Next(2) != 0)
            {
                Move = Moves.Swim;
            }
            else
            {
                Move = Moves.Stop;
            }

            MoveTimer = ShortestTime + Randomizer.Next(MoveTimeRange);
            TargetSpeed = 0f;
            if (Move != Moves.Stop)
            {
                TargetFacing = MathHelper.WrapAngle(MathHelper.TwoPi * (float)Randomizer.NextDouble());
                MoveTimer += SwimTime;
                TargetSpeed = SwimSpeed + SwimSpeedRange * (float)Randomizer.NextDouble();
            }
        }

        /// <summary>
        /// Where the action turns it and how fast it goes; swimming keeps what ChooseMove chose.
        /// </summary>
        private void SetTargets()
        {
            float FoodFacing = (float)Math.Atan2(FoodPosition.X - Position.X, FoodPosition.Z - Position.Z);
            switch (Action)
            {
                case Actions.ApproachFood:
                    TargetFacing = FoodFacing;
                    TargetSpeed = ApproachSpeed;
                    if (Vector3.Distance(FoodPosition, Position) < FoodReach)
                    {
                        TargetSpeed = 0f;
                    }
                    break;

                case Actions.EatFood:
                    TargetFacing = FoodFacing;
                    TargetSpeed = 0f;
                    break;

                case Actions.BiteHook:
                    TargetFacing = MathHelper.WrapAngle(FoodFacing + BiteSway * (float)Randomizer.NextDouble());
                    TargetSpeed = 0f;
                    break;

                case Actions.Battle:
                    TargetFacing = MathHelper.WrapAngle(MathHelper.TwoPi * (float)Randomizer.NextDouble());
                    TargetSpeed = FastSpeed;
                    break;

                case Actions.Leave:
                    TargetFacing = MathHelper.WrapAngle(FoodFacing - MathHelper.Pi);
                    TargetSpeed = FastSpeed;
                    break;
            }
        }

        private void StepShadow()
        {
            if (Action == Actions.BiteHook || Action == Actions.Battle)
            {
                Shadow.SetMotion(FastMotion, false, false);
            }
            else if (Move == Moves.Stop)
            {
                Shadow.SetMotion(RestMotion, false, false);
            }
            else if (Move == Moves.Swim)
            {
                Shadow.SetMotion(SwimMotion, false, false);
            }

            Shadow.Step();
        }

        private void MoveInWater(Vector3 NextPosition, DungeonCollision Collision)
        {
            if (Collision == null)
            {
                Position = NextPosition;
                return;
            }

            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            if (!Collision.GetSegmentHit(Position, NextPosition, DungeonCollision.TownMode, out HitPoint, out HitTriangle))
            {
                Position = NextPosition;
            }

            Vector3 Widened;
            Collision.CheckWidth(Position, WidthRate * Size / Definition.ModelSize, DungeonCollision.TownMode, out Widened);
            Position = Widened;
        }

        private bool IsNearFood(float Reach)
        {
            return FoodRadius > 0f && Vector3.Distance(FoodPosition, Position) <= Reach;
        }

        private bool IsLeaving()
        {
            return Bait < 0 || IsLucky(LeaveRate);
        }

        private float GetTaste()
        {
            if (Bait < 0)
            {
                return 0f;
            }

            return Definition.ArrayBaitTaste[Bait];
        }

        /// <summary>
        /// rand_check, in thousandths.
        /// </summary>
        private bool IsLucky(float Probability)
        {
            return Randomizer.Next(ChanceScale) < (int)(Probability * ChanceScale);
        }
    }
}
