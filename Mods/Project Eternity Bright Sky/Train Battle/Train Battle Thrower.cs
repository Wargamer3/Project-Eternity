using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Max on the roof of the train (CharaControl): he walks, picks the bomb up from near it with R1 held, carries it over his head and throws it where he
    /// looks.
    /// </summary>
    public class TrainBattleThrower
    {
        public enum ThrowerStates { Free, PickUpStart, PickingUp, Carrying, Throwing }

        private const string StandMotion = "バトル立ち";
        private const string WalkMotion = "バトル歩き";
        private const string RunMotion = "バトル走り";
        private const string PickUpMotion = "持ち上げ";
        private const string CarryStandMotion = "持ち上げ停止";
        private const string CarryWalkMotion = "持ち上げ歩き";
        private const string ThrowMotion = "爆弾投げ";
        private const int StartFlags = ActionMotion.Hold | ActionMotion.Restart;

        /// <summary>
        /// When the motions take the bomb (frame 15 of 11 to 26) and leave it (frame 44 of 38 to 55).
        /// </summary>
        private const float TakeRatio = 4f / 15f;
        private const float ThrowRatio = 6f / 17f;

        /// <summary>
        /// How near the bomb he takes it, and how far from facing it he may be.
        /// </summary>
        private const float TakeReach = 40f;
        private const float TakeAngle = 2f;

        private const float SideSpeed = 5f;
        private const float DepthSpeed = 3.5f;
        private const float Gravity = 0.6f;
        private const float MaximumFall = 10f;
        private const float TurnStep = 0.3f;
        private const float SlowAngle = 2f;
        private const float RunStrength = 0.8f;
        private const float WalkStep = 0.1f;
        private const float CarryStep = 0.3f;
        private const float ThrowSpeed = 10f;
        private const float ThrowRise = 6f;
        private const float BodyRadius = 13f;
        private const float BodyHeight = 34f;
        private const float BombRadius = 14f;
        private const float MovingSpeed = 0.1f;
        private const int TakeSound = 10;
        private const int ThrowSound = 11;
        private static readonly Vector3 StartPosition = new Vector3(0f, 134f, -340f);

        private readonly StoryEventObject Max;
        private readonly TrainBattleBomb Bomb;
        private readonly DungeonCollision Collision;
        private readonly ActionSounds Sounds;

        public ThrowerStates State;

        /// <summary>
        /// Whether the last tick moved him over the roof.
        /// </summary>
        public bool IsMoving;
        private float FallSpeed;

        public TrainBattleThrower(StoryEventScene Scene, TrainBattleBomb Bomb, DungeonCollision Collision, ActionSounds Sounds)
        {
            this.Bomb = Bomb;
            this.Collision = Collision;
            this.Sounds = Sounds;
            Max = Scene.GetCharacter(StoryEventScene.PartyCharacter);
            Max.IsActive = true;
            Max.IsShown = true;
            Max.SetMotion(StandMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
            State = ThrowerStates.Free;
            IsMoving = false;
            GoToStart();
        }

        public Vector3 GetPosition()
        {
            return Max.GetPosition();
        }

        public float GetFacing()
        {
            return Max.GetRotation().Y;
        }

        /// <summary>
        /// He is back beside the bombs after each explosion.
        /// </summary>
        public void GoToStart()
        {
            FallSpeed = 0f;
            Max.SetPosition(StartPosition);
            Max.SetRotation(Vector3.Zero);
        }

        /// <summary>
        /// One tick. The stick moves him as the camera at CameraAngle sees it.
        /// </summary>
        public void Step(TrainBattlePad Pad, float CameraAngle)
        {
            StepState(Pad);
            float Cosine = (float)Math.Cos(CameraAngle);
            float Sine = (float)Math.Sin(CameraAngle);
            Vector3 Movement = Vector3.Zero;
            if (State == ThrowerStates.Free || State == ThrowerStates.Carrying)
            {
                Movement.X = (Pad.Stick.X * Cosine + Pad.Stick.Y * Sine) * SideSpeed;
                Movement.Z = (Pad.Stick.Y * Cosine - Pad.Stick.X * Sine) * DepthSpeed;
                Movement = Walk(Movement, Pad.Stick.Length());
            }

            Move(Movement);
        }

        private void StepState(TrainBattlePad Pad)
        {
            switch (State)
            {
                case ThrowerStates.Free:
                    if (Pad.IsConfirmPressed && Pad.IsR1Held && CanTakeBomb())
                    {
                        State = ThrowerStates.PickUpStart;
                    }

                    break;

                case ThrowerStates.PickUpStart:
                    Max.SetMotion(PickUpMotion, StartFlags, StoryEventObject.OwnStep);
                    State = ThrowerStates.PickingUp;
                    break;

                case ThrowerStates.PickingUp:
                    if (Bomb.State == TrainBattleBomb.BombStates.Placed && Max.GetMotionProgress() >= TakeRatio)
                    {
                        Bomb.Take();
                        Sounds.Play(TrainBattleContent.SoundBank, TakeSound);
                    }

                    if (Bomb.State == TrainBattleBomb.BombStates.Carried && Max.CheckMotionEnd())
                    {
                        State = ThrowerStates.Carrying;
                    }

                    break;

                case ThrowerStates.Carrying:
                    if (Pad.IsConfirmPressed)
                    {
                        Max.SetMotion(ThrowMotion, StartFlags, StoryEventObject.OwnStep);
                        State = ThrowerStates.Throwing;
                    }

                    break;

                case ThrowerStates.Throwing:
                    if (Bomb.State == TrainBattleBomb.BombStates.Carried && Max.GetMotionProgress() >= ThrowRatio)
                    {
                        float Facing = GetFacing();
                        Bomb.Throw(new Vector3((float)Math.Sin(Facing) * ThrowSpeed, ThrowRise, (float)Math.Cos(Facing) * ThrowSpeed));
                        Sounds.Play(TrainBattleContent.SoundBank, ThrowSound);
                    }

                    if (Bomb.State != TrainBattleBomb.BombStates.Carried && Max.CheckMotionEnd())
                    {
                        State = ThrowerStates.Free;
                    }

                    break;
            }
        }

        private bool CanTakeBomb()
        {
            if (Bomb.State != TrainBattleBomb.BombStates.Placed)
            {
                return false;
            }

            Vector3 ToBomb = Bomb.GetPosition() - Max.GetPosition();
            float Angle = GetFacing() - (float)Math.Atan2(ToBomb.X, ToBomb.Z);
            return ToBomb.Length() <= TakeReach && Math.Abs(MathHelper.WrapAngle(Angle)) <= TakeAngle;
        }

        /// <summary>
        /// He turns to where he goes, at half his speed while he is far from facing it, and walks, runs or stands.
        /// </summary>
        private Vector3 Walk(Vector3 Movement, float Strength)
        {
            bool IsCarrying = State == ThrowerStates.Carrying;
            if (Movement.X == 0f && Movement.Z == 0f)
            {
                string RestMotion = StandMotion;
                if (IsCarrying)
                {
                    RestMotion = CarryStandMotion;
                }

                Max.SetMotion(RestMotion, 0, StoryEventObject.OwnStep);
                return Movement;
            }

            float TargetAngle = (float)Math.Atan2(Movement.X, Movement.Z);
            float Facing = GridFloorCamera.InterpolateAngle(GetFacing(), TargetAngle, TurnStep);
            if (Math.Abs(TargetAngle - Facing) >= SlowAngle)
            {
                Movement *= 0.5f;
            }

            Max.SetRotation(new Vector3(0f, Facing, 0f));
            if (Strength >= RunStrength && !IsCarrying)
            {
                Max.SetMotion(RunMotion, 0, StoryEventObject.OwnStep);
                return Movement;
            }

            float StepRate = Math.Min(1f, WalkStep + Strength / RunStrength);
            if (IsCarrying)
            {
                Max.SetMotion(CarryWalkMotion, 0, StoryEventObject.OwnStep);
                Max.SetMotionStep(CarryStep * StepRate);
            }
            else
            {
                Max.SetMotion(WalkMotion, 0, StoryEventObject.OwnStep);
                Max.SetMotionStep(StepRate);
            }

            return Movement;
        }

        private void Move(Vector3 Movement)
        {
            FallSpeed = Math.Min(MaximumFall, FallSpeed + Gravity);
            Movement.Y = -FallSpeed;
            bool IsLanded;
            Vector3 Position = ActionMonster.MoveCheck(Max.GetPosition(), Movement, BodyRadius, BodyHeight, ActionCharacter.MoveCollisionMode, Collision, out IsLanded);
            if (IsLanded)
            {
                FallSpeed = 0f;
            }

            if (Bomb.State == TrainBattleBomb.BombStates.Placed)
            {
                Position = LeaveBomb(Position);
            }

            Max.SetPosition(Position);
            IsMoving = new Vector2(Movement.X, Movement.Z).Length() > MovingSpeed;
        }

        /// <summary>
        /// The bomb on the roof stands in his way (CreateCharaCPoly).
        /// </summary>
        private Vector3 LeaveBomb(Vector3 Position)
        {
            Vector3 FromBomb = Position - Bomb.GetPosition();
            FromBomb.Y = 0f;
            float Distance = FromBomb.Length();
            if (Distance <= 0f || Distance >= BombRadius)
            {
                return Position;
            }

            return Position + FromBomb * ((BombRadius - Distance) / Distance);
        }
    }
}
