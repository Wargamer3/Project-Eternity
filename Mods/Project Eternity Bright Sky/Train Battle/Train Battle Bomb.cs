using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The bomb and the one who puts a new one down after each explosion (BombControl): it waits on the roof, is carried by Max, flies, bounces along
    /// the rails and explodes on what it meets, or after a while.
    /// </summary>
    public class TrainBattleBomb
    {
        public enum BombStates { ReloadStart, Reloading, Placed, Carried, Thrown, Exploding }

        /// <summary>
        /// The one who gives the bombs: his motions, the frame of his hand, and when his motion takes the bomb and leaves it.
        /// </summary>
        private const string BomberStandMotion = "立ち";
        private const string BomberTakeMotion = "爆弾を取る";
        private const string BomberHandNode = "bomb";
        private const float BomberTakeRatio = 0.3f;
        private const float BomberPutRatio = 0.73f;
        private const int StartFlags = ActionMotion.Hold | ActionMotion.Restart;
        private static readonly Vector3 BomberPosition = new Vector3(0f, 113f, -300f);
        private static readonly Vector3 StartPosition = new Vector3(-0.8f, 136.5f, -320f);

        /// <summary>
        /// The frame of Max's hand.
        /// </summary>
        private const string MaxHandNode = "nage";

        /// <summary>
        /// The bomb flies this long. It falls faster each tick, bounces on the ground at half its speed, which takes it back with the rails, and stays
        /// between the walls of the tunnel.
        /// </summary>
        private const int FlightTicks = 50;
        private const float Gravity = 0.6f;
        private const float Bounce = -0.5f;
        private const float GroundSpeed = -50f;
        private const float GroundGrip = 0.3f;
        private const float SideWall = 400f;
        private const int BounceSound = 12;

        /// <summary>
        /// A bomb that meets the train takes a tenth of it.
        /// </summary>
        private const float TrainHeight = 100f;
        private const float TrainDamage = 0.1f;

        /// <summary>
        /// The explosion is left behind by the train, unless it hit something, and hurts in its first ticks.
        /// </summary>
        private const string ExplosionEffect = "爆発";
        private const float ExplosionScale = 2f;
        private const float ExplosionSpeed = -25f;
        private const int ExplosionTicks = 40;
        private const int ImpactTicks = 8;
        private const float ImpactReach = 150f;

        /// <summary>
        /// A flying bomb explodes this near the buggy, or its roof.
        /// </summary>
        private const float BuggyReach = 40f;
        private const float BuggyRoofReach = 30f;
        private const float BuggyRoofHeight = 40f;

        private readonly StoryEventObject Bomb;
        private readonly StoryEventObject Bomber;
        private readonly StoryEventObject Max;
        private readonly TrainBattleTrain Train;
        private readonly DungeonCollision Collision;
        private readonly ActionSounds Sounds;
        private readonly ActionEffects Effects;
        private readonly IEffectOwner EffectOwner;

        public BombStates State;
        private Vector3 Velocity;
        private int StateTicks;
        private int ImpactTicksLeft;
        private bool IsStopped;
        private bool IsInHand;
        private bool IsPut;
        private ActionEffect Explosion;

        public TrainBattleBomb(StoryEventScene Scene, TrainBattleTrain Train, DungeonCollision Collision, ActionSounds Sounds, ActionEffects Effects, IEffectOwner EffectOwner)
        {
            this.Train = Train;
            this.Collision = Collision;
            this.Sounds = Sounds;
            this.Effects = Effects;
            this.EffectOwner = EffectOwner;
            Bomb = Scene.GetCharacter(TrainBattle.BombCharacter);
            Bomber = Scene.GetCharacter(TrainBattle.BomberCharacter);
            Max = Scene.GetCharacter(StoryEventScene.PartyCharacter);
            Bomb.SetShadow(false);
            Bomb.SetPosition(StartPosition);
            Bomber.SetPosition(BomberPosition);
            Bomber.SetRotation(new Vector3(0f, MathHelper.Pi, 0f));
            Bomber.SetMotion(BomberStandMotion, 0, StoryEventObject.OwnStep);
            State = BombStates.Placed;
            Velocity = Vector3.Zero;
            StateTicks = 0;
            ImpactTicksLeft = 0;
            IsStopped = false;
            IsInHand = false;
            IsPut = false;
            Explosion = null;
        }

        public Vector3 GetPosition()
        {
            return Bomb.GetPosition();
        }

        /// <summary>
        /// TakeBomb: Max's hand holds it.
        /// </summary>
        public void Take()
        {
            State = BombStates.Carried;
            Velocity = Vector3.Zero;
            Hold(Max, MaxHandNode);
        }

        public void Throw(Vector3 ThrowVelocity)
        {
            LeaveHand(Max, MaxHandNode);
            State = BombStates.Thrown;
            StateTicks = FlightTicks;
            Velocity = ThrowVelocity;
            IsStopped = false;
        }

        private void Hold(StoryEventObject Holder, string HandNode)
        {
            Bomb.SetPosition(Vector3.Zero);
            Bomb.SetParent(Holder, HandNode);
        }

        private void LeaveHand(StoryEventObject Holder, string HandNode)
        {
            Matrix BombWorld = Matrix.CreateRotationY(Bomb.GetRotation().Y) * Holder.GetNodeWorld(HandNode);
            Bomb.SetParent(null, string.Empty);
            Bomb.SetPosition(BombWorld.Translation);
            Bomb.SetRotation(new Vector3(0f, (float)Math.Atan2(BombWorld.M31, BombWorld.M33), 0f));
        }

        /// <summary>
        /// BombCheck: a bomb about to pass near the buggy explodes, and one that has just exploded near it hits it.
        /// </summary>
        public void CheckBuggy(TrainBattleBuggy Buggy)
        {
            Vector3 BuggyPosition = Buggy.GetPosition();
            Vector3 BombPosition = Bomb.GetPosition();
            if (State == BombStates.Thrown)
            {
                Vector3 Nearest;
                Vector3 NextPosition = BombPosition + Velocity;
                Vector3 RoofPosition = BuggyPosition + new Vector3(0f, BuggyRoofHeight, 0f);
                if (ActionCollisionPrimitive.GetDistanceToLine(BuggyPosition, BombPosition, NextPosition, out Nearest) < BuggyReach
                    || ActionCollisionPrimitive.GetDistanceToLine(RoofPosition, BombPosition, NextPosition, out Nearest) < BuggyRoofReach)
                {
                    Stop();
                }
            }

            if (ImpactTicksLeft > 0 && ImpactTicksLeft < ImpactTicks && Vector3.Distance(BombPosition, BuggyPosition) < ImpactReach)
            {
                ImpactTicksLeft = 0;
                if (Buggy.TakeDamage(BombPosition))
                {
                    IsStopped = true;
                }
            }
        }

        private void Stop()
        {
            Velocity = Vector3.Zero;
            StateTicks = 0;
            IsStopped = true;
        }

        public void Step()
        {
            switch (State)
            {
                case BombStates.ReloadStart:
                    ImpactTicksLeft = 0;
                    IsInHand = false;
                    IsPut = false;
                    Bomber.SetMotion(BomberTakeMotion, StartFlags, StoryEventObject.OwnStep);
                    Bomb.SetPosition(Vector3.Zero);
                    Bomb.IsActive = false;
                    State = BombStates.Reloading;
                    break;

                case BombStates.Reloading:
                    StepReload();
                    break;

                case BombStates.Thrown:
                    StepFlight();
                    break;

                case BombStates.Exploding:
                    StepExplosion();
                    break;
            }
        }

        private void StepReload()
        {
            float Progress = Bomber.GetMotionProgress();
            if (!IsInHand && Progress >= BomberTakeRatio)
            {
                IsInHand = true;
                Hold(Bomber, BomberHandNode);
                Bomb.IsActive = true;
            }

            if (IsInHand && !IsPut && Progress >= BomberPutRatio)
            {
                IsPut = true;
                LeaveHand(Bomber, BomberHandNode);
            }

            if (IsPut && Bomber.CheckMotionEnd())
            {
                Bomber.SetMotion(BomberStandMotion, 0, StoryEventObject.OwnStep);
                State = BombStates.Placed;
            }
        }

        private void StepFlight()
        {
            Vector3 PreviousPosition = Bomb.GetPosition();
            Vector3 Position = PreviousPosition + Velocity;
            if (StateTicks <= 0)
            {
                Explode();
            }
            else
            {
                Vector3 HitPoint;
                CollisionTriangle HitTriangle;
                if (Collision.GetSegmentHit(PreviousPosition, Position, DungeonCollision.ShotMode, out HitPoint, out HitTriangle) && HitPoint.Y > TrainHeight)
                {
                    Position = HitPoint;
                    Stop();
                    Train.TakeDamage(TrainDamage);
                }

                Position.X = MathHelper.Clamp(Position.X, -SideWall, SideWall);
                if (Position.Y < 0f)
                {
                    Velocity.Y *= Bounce;
                    Position.Y = 0f;
                    Velocity.Z += GroundGrip * (GroundSpeed - Velocity.Z);
                    Sounds.Play(TrainBattleContent.SoundBank, BounceSound);
                }

                Velocity.Y -= Gravity;
            }

            Bomb.SetPosition(Position);
            --StateTicks;
        }

        private void Explode()
        {
            Explosion = Effects.Create(ExplosionEffect, EffectOwner, TrainBattle.BombCharacter, true);
            if (Explosion != null)
            {
                Explosion.Scale = new Vector3(ExplosionScale);
                Explosion.Origin = Bomb.GetPosition();
            }

            Velocity = new Vector3(0f, 0f, ExplosionSpeed);
            State = BombStates.Exploding;
            StateTicks = ExplosionTicks;
            ImpactTicksLeft = ImpactTicks;
            Bomb.IsActive = false;
        }

        private void StepExplosion()
        {
            Vector3 Position = Bomb.GetPosition();
            if (!IsStopped)
            {
                Position += Velocity;
            }

            Bomb.SetPosition(Position);
            if (Explosion != null)
            {
                Explosion.Origin = Position;
            }

            --StateTicks;
            ImpactTicksLeft = Math.Max(0, ImpactTicksLeft - 1);
            if (StateTicks <= 0)
            {
                State = BombStates.ReloadStart;
            }
        }
    }
}
