using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One projectile in flight, a slot of the game's CSHOT_EFFECT: its phase, where it is, how it moves and which key frame of its model it shows.
    /// </summary>
    public class DungeonShot
    {
        public const int NoLoop = -1;
        public const float NoJitter = -1f;

        public bool IsActive;
        public int Phase;
        public Vector3 Position;
        public Vector3 Velocity;
        public Matrix Rotation;
        public int Damage;

        /// <summary>
        /// Ticks of flight left before the shot moves to its last phase, counting down to -1.
        /// </summary>
        public int FlightTicksLeft;

        /// <summary>
        /// Ticks the shot waits after each hit before it can hit again (CSHOT_EFFECT::SetWait), and the ticks of that wait still left.
        /// </summary>
        public int HitWait;
        public int HitWaitTicksLeft;

        /// <summary>
        /// For a character's shot: the character who fired it, and the hit id its hits leave on monsters (owner x 10 + attack number).
        /// </summary>
        public int Character;
        public int HitId;
        public bool Flinches;

        /// <summary>
        /// For a monster's shot: the monster that fired it (CSHOT_EFFECT::SetUserID2), whose own body its hits pass through.
        /// </summary>
        public DungeonMonster Shooter;

        /// <summary>
        /// CSHOT_EFFECT::SetLoop: the phase whose motion the shot loops once it reaches it, neither moving nor hitting, or NoLoop.
        /// </summary>
        public int LoopPhase;

        /// <summary>
        /// The frame of the player's model the shot is held on (Set with a parent frame), or empty for a shot on its own.
        /// </summary>
        public string ParentFrame;

        /// <summary>
        /// CSHOT_EFFECT::SetRandomRate: how far off its place the shot is drawn on each axis, anew each draw, or NoJitter.
        /// </summary>
        public float Jitter;

        /// <summary>
        /// CSHOT_EFFECT::SetNoSound: its phases play no sound.
        /// </summary>
        public bool IsSilent;

        public int Motion;
        public float MotionFrame;
        public bool IsMotionHeld;

        /// <summary>
        /// A motion just set shows its first key frame for one tick before it advances, as the game's blend of one step does.
        /// </summary>
        public bool IsMotionRestarted;

        public Matrix World
        {
            get
            {
                return Rotation * Matrix.CreateTranslation(Position);
            }
        }

        public DungeonShot()
        {
            IsActive = false;
            Phase = MonsterShot.StartPhase;
            Position = Vector3.Zero;
            Velocity = Vector3.Zero;
            Rotation = Matrix.Identity;
            Damage = 0;
            FlightTicksLeft = -1;
            HitWait = 0;
            HitWaitTicksLeft = 0;
            Character = 0;
            HitId = 0;
            Flinches = true;
            Shooter = null;
            LoopPhase = NoLoop;
            ParentFrame = string.Empty;
            Jitter = NoJitter;
            IsSilent = false;
            Motion = MonsterShot.NoMotion;
            MotionFrame = 0f;
            IsMotionHeld = false;
            IsMotionRestarted = false;
        }

        /// <summary>
        /// CCharacter::SetMotion with the restart flag, after the shot set the motion's first key frame. A held motion stops before its end.
        /// </summary>
        public void SetMotion(int NewMotion, float StartFrame, bool IsHeld)
        {
            Motion = NewMotion;
            MotionFrame = StartFrame;
            IsMotionHeld = IsHeld;
            IsMotionRestarted = true;
        }

        /// <summary>
        /// The model's step when the shot is drawn: a held motion stays once its next step would reach its end, any other loops.
        /// </summary>
        public void AdvanceMotion(MonsterMotion ActiveMotion)
        {
            if (IsMotionRestarted)
            {
                IsMotionRestarted = false;
                return;
            }

            if (IsMotionHeld && !(MotionFrame + ActiveMotion.Speed + 0.01f < ActiveMotion.End))
            {
                return;
            }

            MotionFrame += ActiveMotion.Speed;
            if (MotionFrame >= ActiveMotion.End)
            {
                MotionFrame -= ActiveMotion.End - ActiveMotion.Start;
            }
        }

        /// <summary>
        /// The velocity kept in direction and set to a phase's speed.
        /// </summary>
        public void SetSpeed(float Speed)
        {
            if (Velocity.LengthSquared() > 0.000001f)
            {
                Velocity = Vector3.Normalize(Velocity) * Speed;
            }
        }

        /// <summary>
        /// LookAtMatrixZ: turns the model's forward axis (+Z) along a direction.
        /// </summary>
        public static Matrix GetFacingRotation(Vector3 Direction)
        {
            float Yaw = (float)Math.Atan2(Direction.X, Direction.Z);
            float Pitch = -(float)Math.Asin(MathHelper.Clamp(Direction.Y, -1f, 1f));
            return Matrix.CreateRotationX(Pitch) * Matrix.CreateRotationY(Yaw);
        }
    }
}
