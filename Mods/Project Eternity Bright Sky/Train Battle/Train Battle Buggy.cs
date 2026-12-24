using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The buggy that follows the train (BuggyControl): it drives a while, shoots at the train from its side, jumps over the rails to the other side
    /// and starts again. Three bombs stop it.
    /// </summary>
    public class TrainBattleBuggy
    {
        public enum BuggyStates { Drive, Jump, Damage, Attack }

        public const int MaximumLife = 3;

        /// <summary>
        /// The buggy's motions, whose names say from which side it shoots or is hit.
        /// </summary>
        private const string DriveMotion = "走行";
        private const string JumpMotion = "ジャンプ";
        private const string LeftAttackMotion = "左側から攻撃";
        private const string RightAttackMotion = "右側から攻撃";
        private const string LeftDamageMotion = "左側でダメージ";
        private const string RightDamageMotion = "右側でダメージ";
        private const int StartFlags = ActionMotion.Hold | ActionMotion.Restart;

        /// <summary>
        /// The gun's frame, how far it shoots, how long a hit is seen, and what a tick of it takes from the train.
        /// </summary>
        private const string GunNode = "dcol00";
        private const float GunReach = 400f;
        private const int GunHitTicks = 3;
        private const float GunHitScale = 2f;
        private const float GunHitRise = 10f;
        private const float GunDamage = 0.00125f;

        /// <summary>
        /// The dust stops while this chair is higher than DustHeight.
        /// </summary>
        private const string DustEffect = "バギー砂煙";
        private const string DustNode = "macho_chair";
        private const float DustHeight = 40f;

        /// <summary>
        /// Where it drives: this far from the rails on either side and behind the train.
        /// </summary>
        private const float StartX = 225f;
        private const float NearSide = 145f;
        private const float FarSide = 345f;
        private const float FrontZ = -1100f;
        private const float BackZ = -1350f;
        private const float WanderStep = 0.5f;
        private const float MaximumSpeed = 10f;

        /// <summary>
        /// The jump leaves the ground a tenth into its motion and lands at 0.83, JumpTicks later at JumpX of the other side.
        /// </summary>
        private const float JumpStart = 0.1f;
        private const float JumpLanding = 0.83f;
        private const float JumpX = 245f;
        private const float JumpTicks = 65f;

        private const int FirstDriveTicks = 100;
        private const int DriveTicks = 60;
        private const int DriveRandomTicks = 60;
        private const int DamageDriveTicks = 60;
        private const int EndlessTicks = 99999;
        private const int CycleLength = 3;

        /// <summary>
        /// The engine, the jump and the gun (looping while asked for), the hit, and how far they are heard.
        /// </summary>
        private const int EngineSound = 2;
        private const int JumpSound = 4;
        private const int GunSound = 6;
        private const int DamageSound = 18;
        private const int EngineVoice = 1;
        private const int GunVoice = 2;
        private const int JumpVoice = 3;
        private const int LoopKeepTicks = 3;
        private const float SoundNear = 400f;
        private const float SoundFar = 1600f;

        /// <summary>
        /// What the driver shouts: as he jumps, as he shoots, and as each bomb hits.
        /// </summary>
        private const int JumpLine = 8580010;
        private const int FirstAttackLine = 8580020;
        private const int SecondAttackLine = 8580030;
        private const int FirstDamageLine = 8580040;
        private const int SecondDamageLine = 8580050;
        private const int LastDamageLine = 8580060;

        private readonly StoryEventObject Buggy;
        private readonly StoryEventObject GunFire;
        private readonly StoryEventObject GunHit;
        private readonly TrainBattleTrain Train;
        private readonly DungeonCollision Collision;
        private readonly ActionSounds Sounds;
        private readonly StoryEventVoice Voice;
        private readonly Random GameRandom;
        private readonly ActionEffect Dust;

        public BuggyStates State;
        public int Life;
        private int StateStep;
        private int StateTicks;
        private int Cycle;
        private bool IsOnFirstSide;
        private bool IsHitFromLeft;
        private int GunHitTicksLeft;
        private Vector3 Velocity;

        public TrainBattleBuggy(StoryEventScene Scene, TrainBattleTrain Train, DungeonCollision Collision, ActionSounds Sounds, StoryEventVoice Voice, Random GameRandom,
            ActionEffects Effects, IEffectOwner EffectOwner)
        {
            this.Train = Train;
            this.Collision = Collision;
            this.Sounds = Sounds;
            this.Voice = Voice;
            this.GameRandom = GameRandom;
            Buggy = Scene.GetCharacter(TrainBattle.BuggyCharacter);
            GunFire = Scene.GetCharacter(TrainBattle.GunFireCharacter);
            GunHit = Scene.GetCharacter(TrainBattle.GunHitCharacter);
            Buggy.SetPosition(new Vector3(StartX, 0f, FrontZ));
            GunFire.SetParent(Buggy, GunNode);
            GunFire.IsActive = false;
            GunHit.IsActive = false;
            GunHit.SetScale(new Vector3(GunHitScale));
            Dust = Effects.Create(DustEffect, EffectOwner, TrainBattle.BuggyCharacter, true);
            State = BuggyStates.Drive;
            Life = MaximumLife;
            StateStep = 0;
            StateTicks = FirstDriveTicks;
            Cycle = 0;
            IsOnFirstSide = true;
            IsHitFromLeft = false;
            GunHitTicksLeft = 0;
            Velocity = Vector3.Zero;
        }

        public Vector3 GetPosition()
        {
            return Buggy.GetPosition();
        }

        /// <summary>
        /// BuggyDamage: a bomb that explodes near it hits it, unless it is jumping.
        /// </summary>
        public bool TakeDamage(Vector3 BombPosition)
        {
            if (State == BuggyStates.Jump)
            {
                return false;
            }

            IsHitFromLeft = BombPosition.X < GetPosition().X;
            State = BuggyStates.Damage;
            StateStep = 0;
            StateTicks = 1;
            --Life;
            return true;
        }

        public void Step()
        {
            Vector3 Position = Buggy.GetPosition();
            GunFire.IsActive = false;
            switch (State)
            {
                case BuggyStates.Drive:
                    Buggy.SetMotion(DriveMotion, 0, StoryEventObject.OwnStep);
                    --StateTicks;
                    KeepSound(EngineSound, EngineVoice);
                    break;

                case BuggyStates.Attack:
                    StepAttack();
                    break;

                case BuggyStates.Jump:
                    StepJump(ref Position);
                    break;

                case BuggyStates.Damage:
                    StepDamage();
                    break;
            }

            GunHit.IsActive = GunHitTicksLeft > 0;
            if (GunHitTicksLeft > 0)
            {
                --GunHitTicksLeft;
            }

            if (Dust != null)
            {
                Dust.IsScriptPaused = Buggy.GetNodeWorld(DustNode).Translation.Y > DustHeight;
            }

            if (StateTicks <= 0)
            {
                StartNextState();
            }

            if (State != BuggyStates.Jump)
            {
                Wander(ref Position);
            }

            Buggy.SetPosition(Position);
            Voice.Step();
        }

        private void StartNextState()
        {
            StateStep = 0;
            switch (Cycle % CycleLength)
            {
                case 0:
                    State = BuggyStates.Drive;
                    StateTicks = GameRandom.Next(DriveRandomTicks) + DriveTicks;
                    break;

                case 1:
                    State = BuggyStates.Attack;
                    StateTicks = EndlessTicks;
                    break;

                case 2:
                    State = BuggyStates.Jump;
                    StateTicks = EndlessTicks;
                    break;
            }

            ++Cycle;
        }

        private void StepAttack()
        {
            KeepSound(EngineSound, EngineVoice);
            switch (StateStep)
            {
                case 0:
                    string AttackMotion = RightAttackMotion;
                    if (IsOnFirstSide)
                    {
                        AttackMotion = LeftAttackMotion;
                    }

                    Buggy.SetMotion(AttackMotion, StartFlags, StoryEventObject.OwnStep);
                    int Line = SecondAttackLine;
                    if (GameRandom.Next(2) != 0)
                    {
                        Line = FirstAttackLine;
                    }

                    Speak(Line);
                    ++StateStep;
                    break;

                case 1:
                    KeepSound(GunSound, GunVoice);
                    if (Buggy.CheckMotionEnd())
                    {
                        ++StateStep;
                    }

                    GunFire.IsActive = true;
                    Shoot();
                    Train.TakeDamage(GunDamage);
                    break;

                case 2:
                    Buggy.SetMotion(DriveMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
                    StateTicks = 0;
                    break;
            }
        }

        /// <summary>
        /// The sparks where the gun's line meets the map.
        /// </summary>
        private void Shoot()
        {
            if (GunHitTicksLeft > 0)
            {
                return;
            }

            Matrix GunWorld = Buggy.GetNodeWorld(GunNode);
            Vector3 Muzzle = GunWorld.Translation;
            Vector3 End = Vector3.Transform(new Vector3(0f, 0f, GunReach), GunWorld);
            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            if (!Collision.GetSegmentHit(Muzzle, End, DungeonCollision.TownMode, out HitPoint, out HitTriangle))
            {
                return;
            }

            GunHitTicksLeft = GunHitTicks;
            GunHit.SetPosition(HitPoint + new Vector3(0f, GunHitRise, 0f));
            GunHit.SetRotation(new Vector3(0f, (float)Math.Atan2(Muzzle.X - End.X, Muzzle.Z - End.Z), 0f));
        }

        private void StepJump(ref Vector3 Position)
        {
            switch (StateStep)
            {
                case 0:
                    Buggy.SetMotion(JumpMotion, StartFlags, StoryEventObject.OwnStep);
                    ++StateStep;
                    KeepSound(EngineSound, EngineVoice);
                    if (GameRandom.Next(4) == 0)
                    {
                        Speak(JumpLine);
                    }

                    break;

                case 1:
                    KeepSound(EngineSound, EngineVoice);
                    if (Buggy.GetMotionProgress() >= JumpStart)
                    {
                        ++StateStep;
                        float OtherSide = JumpX;
                        if (IsOnFirstSide)
                        {
                            OtherSide = -JumpX;
                        }

                        Velocity.X = (OtherSide - Position.X) / JumpTicks;
                        KeepSound(JumpSound, JumpVoice);
                    }

                    break;

                case 2:
                    KeepSound(JumpSound, JumpVoice);
                    if (Buggy.GetMotionProgress() >= JumpLanding)
                    {
                        ++StateStep;
                    }

                    Position.X += Velocity.X;
                    break;

                case 3:
                    KeepSound(JumpSound, JumpVoice);
                    KeepSound(EngineSound, EngineVoice);
                    if (Buggy.CheckMotionEnd())
                    {
                        ++StateStep;
                        Buggy.SetMotion(DriveMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
                        StateTicks = 0;
                        IsOnFirstSide = !IsOnFirstSide;
                        Velocity.X = 0f;
                    }

                    break;
            }
        }

        private void StepDamage()
        {
            if (StateStep == 0)
            {
                Sounds.Play(TrainBattleContent.SoundBank, DamageSound);
                string DamageMotion = RightDamageMotion;
                if (IsHitFromLeft)
                {
                    DamageMotion = LeftDamageMotion;
                }

                Buggy.SetMotion(DamageMotion, StartFlags, StoryEventObject.OwnStep);
                ++StateStep;
                int Line = FirstDamageLine;
                if (Life == 1)
                {
                    Line = SecondDamageLine;
                }
                else if (Life == 0)
                {
                    Line = LastDamageLine;
                }

                Speak(Line);
            }
            else if (Buggy.CheckMotionEnd())
            {
                State = BuggyStates.Drive;
                StateTicks = DamageDriveTicks;
                StateStep = 0;
            }
        }

        private void Wander(ref Vector3 Position)
        {
            Velocity.X = MathHelper.Clamp(Velocity.X + GetWander(), -MaximumSpeed, MaximumSpeed);
            Velocity.Z = MathHelper.Clamp(Velocity.Z + GetWander(), -MaximumSpeed, MaximumSpeed);
            Position.X += Velocity.X;
            Position.Z += Velocity.Z;
            float Least = -FarSide;
            float Most = -NearSide;
            if (IsOnFirstSide)
            {
                Least = NearSide;
                Most = FarSide;
            }

            if (Position.X < Least || Position.X > Most)
            {
                Position.X = MathHelper.Clamp(Position.X, Least, Most);
                Velocity.X = 0f;
            }

            if (Position.Z < BackZ || Position.Z > FrontZ)
            {
                Position.Z = MathHelper.Clamp(Position.Z, BackZ, FrontZ);
                Velocity.Z = 0f;
            }
        }

        private float GetWander()
        {
            return WanderStep * ((float)GameRandom.NextDouble() - 0.5f);
        }

        private void Speak(int Line)
        {
            Voice.Open(Line);
            Voice.Play();
        }

        private void KeepSound(int SoundNumber, int SoundVoice)
        {
            Sounds.KeepLoop(TrainBattleContent.SoundBank, SoundNumber, LoopKeepTicks, SoundVoice, Buggy.GetPosition(), SoundNear, SoundFar);
        }
    }
}
