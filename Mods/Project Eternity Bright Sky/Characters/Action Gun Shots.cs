using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The shots of Max's other guns, which the scene steps after the hits (DngStep: RocketLauncher, MachineGun, LaserGun) and draws after
    /// the battle effects (CRocketLauncherMan::Draw, CLaserGunMan::Draw):
    /// the machine gun's bullets (CMachineGun: 16, at 40 a tick for 90 ticks, undrawn, short sparks where they stop on a wall),
    /// the launcher's grenades (CRocketLauncher: 24, homing on Max's target, a smoke trail, the burst ＹグレＨ),
    /// and the laser gun's beams (CLaserGun: 16, a coloured additive trail and the beam model, the flash ＹビームＨ where they hit).
    /// Each hurts through its collision primitive, a sphere (a line for a bullet) of radius 5 at where it is.
    /// </summary>
    public class ActionGunShots
    {
        public enum ShotStates { Free, Fired, Flying, Burst }

        public class MachineGunBullet
        {
            public bool IsActive;
            public Vector3 Position;
            public Vector3 Velocity;
            public int Life;
            public ActionCollisionPrimitive Primitive;
        }

        /// <summary>
        /// A grenade or a laser shot: where it flies, how it turns toward its target, its ring of past positions (one every 3 ticks) and the
        /// length of trail drawn from it, which grows by 5 with each new position and shrinks by 1 a tick once it burst.
        /// </summary>
        public class TrailShot
        {
            public ShotStates State;
            public Vector3 Position;
            public Vector3 Direction;
            public Vector3 TargetPosition;
            public int TargetNumber;

            /// <summary>
            /// A monster shot it: it homes on the player.
            /// </summary>
            public bool IsAimedAtPlayer;
            public int AimedPlayerNumber;
            public float Speed;
            public float SpeedAdd;
            public float SpeedMaximum;
            public int HomingDelay;
            public int HomingTime;
            public int Life;
            public bool IsModelDrawn;
            public readonly Vector3[] ArrayTrail;
            public int TrailIndex;
            public int TrailTimer;
            public int TrailLength;
            public Vector3 Color;
            public float Scale;
            public float ScaleAdd;
            public float ScaleMaximum;
            public ActionCollisionPrimitive Primitive;

            public TrailShot(int TrailCount)
            {
                ArrayTrail = new Vector3[TrailCount];
                State = ShotStates.Free;
                TargetNumber = -1;
                Primitive = null;
            }
        }

        public const int MachineGunBulletCount = 16;
        public const int RocketCount = 24;
        public const int LaserCount = 16;
        public const int RocketTrailCount = 16;
        public const int LaserTrailCount = 8;
        public const float ShotRadius = 5f;

        /// <summary>
        /// CreatSmoothPass's division of the trails: 6, so 4 points to each span of the ring.
        /// </summary>
        public const int TrailDivision = 6;

        /// <summary>
        /// The model the grenades draw (FxScriptMan's base chara ワイン樽弾).
        /// </summary>
        public const string GrenadeModelEffectName = "ワイン樽弾";

        private const float MachineGunSpeed = 40f;
        private const int MachineGunLife = 90;
        private const int MachineGunSparkLife = 16;
        private const int MachineGunSparkCount = 8;

        /// <summary>
        /// CRocketLauncher::SetPos and CLaserGun::SetPos: the defaults a shot starts with, before the gun's own.
        /// </summary>
        private const float RocketSpeed = 15f;
        private const int RocketHomingDelay = 15;
        private const int RocketHomingTime = 60;
        private const int RocketLife = 150;
        private const float LaserSpeed = 20f;
        private const int LaserLife = 120;

        /// <summary>
        /// How far a homing shot turns toward its target each tick (mgVectorInterpolate by PI / 60).
        /// </summary>
        private const float HomingTurn = (float)(Math.PI / 60.0);
        private const int TrailTicks = 3;
        private const int TrailGrowth = 5;
        private const int TrailMinimum = 3;
        private const float BurstTowardCamera = 20f;
        private const int BurstSparkLife = 30;
        private const int BurstSparkCount = 32;

        public const string GrenadeBurstEffectName = "ＹグレＨ";
        public const string LaserFlashEffectName = "ＹビームＨ";
        private const int SoundGrenadeBurst = 31;
        private const int SoundLaserHit = 0x20;

        /// <summary>
        /// ＹビームＨ's size (SetValue(0, 1.8)).
        /// </summary>
        private const float LaserFlashSize = 1.8f;

        public readonly MachineGunBullet[] ArrayMachineGunBullet;
        public readonly TrailShot[] ArrayRocket;
        public readonly TrailShot[] ArrayLaser;

        /// <summary>
        /// How many points the curve through a grenade's or a laser's ring has: their Draw keeps the trail no longer.
        /// </summary>
        public readonly int RocketPathPointCount;
        public readonly int LaserPathPointCount;
        private readonly ActionMonsters Monsters;
        private int MachineGunIndex;

        public ActionGunShots(ActionMonsters Monsters)
        {
            this.Monsters = Monsters;
            ArrayMachineGunBullet = new MachineGunBullet[MachineGunBulletCount];
            for (int B = 0; B < MachineGunBulletCount; ++B)
            {
                ArrayMachineGunBullet[B] = new MachineGunBullet();
            }

            ArrayRocket = new TrailShot[RocketCount];
            for (int R = 0; R < RocketCount; ++R)
            {
                ArrayRocket[R] = new TrailShot(RocketTrailCount);
            }

            ArrayLaser = new TrailShot[LaserCount];
            for (int L = 0; L < LaserCount; ++L)
            {
                ArrayLaser[L] = new TrailShot(LaserTrailCount);
            }

            RocketPathPointCount = GetSmoothPointCount(RocketTrailCount, TrailDivision);
            LaserPathPointCount = GetSmoothPointCount(LaserTrailCount, TrailDivision);
            MachineGunIndex = 0;
        }

        /// <summary>
        /// The floor changes: every shot goes (event 8108's Clear of the three).
        /// </summary>
        public void Clear()
        {
            foreach (MachineGunBullet ActiveBullet in ArrayMachineGunBullet)
            {
                ActiveBullet.IsActive = false;
                ActiveBullet.Primitive = null;
            }

            foreach (TrailShot ActiveRocket in ArrayRocket)
            {
                Free(ActiveRocket);
            }

            foreach (TrailShot ActiveLaser in ArrayLaser)
            {
                Free(ActiveLaser);
            }

            MachineGunIndex = 0;
        }

        /// <summary>
        /// CMachineGun::Set, then ShotMachineGun gives its hit to the slot the index stands on: the next free slot after the index takes the bullet,
        /// along the barrel at 40 a tick. When every slot is taken the hit still goes to the index's slot, as the game does.
        /// </summary>
        public void SetMachineGun(Vector3 Position, Vector3 Direction, ActionCollisionPrimitive Primitive)
        {
            int Slot = -1;
            for (int T = 0; T < MachineGunBulletCount && Slot == -1; ++T)
            {
                ++MachineGunIndex;
                if (MachineGunIndex >= MachineGunBulletCount)
                {
                    MachineGunIndex = 0;
                }

                if (!ArrayMachineGunBullet[MachineGunIndex].IsActive)
                {
                    Slot = MachineGunIndex;
                }
            }

            if (Slot >= 0)
            {
                MachineGunBullet NewBullet = ArrayMachineGunBullet[Slot];
                NewBullet.Position = Position;
                NewBullet.Velocity = GetNormal(Direction) * MachineGunSpeed;
                NewBullet.IsActive = true;
                NewBullet.Life = MachineGunLife;
            }

            ArrayMachineGunBullet[MachineGunIndex].Primitive = Primitive;
        }

        /// <summary>
        /// CRocketLauncherMan::Get, then SetPos: a free grenade slot, or null.
        /// </summary>
        public TrailShot GetRocket(Vector3 Start, Vector3 Target, Vector3 Direction)
        {
            foreach (TrailShot ActiveRocket in ArrayRocket)
            {
                if (ActiveRocket.State == ShotStates.Free)
                {
                    SetPosition(ActiveRocket, Start, Target, Direction);
                    ActiveRocket.Speed = RocketSpeed;
                    ActiveRocket.HomingDelay = RocketHomingDelay;
                    ActiveRocket.HomingTime = RocketHomingTime;
                    ActiveRocket.Life = RocketLife;
                    return ActiveRocket;
                }
            }

            return null;
        }

        /// <summary>
        /// CLaserGunMan::Get, then SetPos: a free laser slot, or null; SetLaserLook gives it its look afterward.
        /// </summary>
        public TrailShot GetLaser(Vector3 Start, Vector3 Target, Vector3 Direction)
        {
            foreach (TrailShot ActiveLaser in ArrayLaser)
            {
                if (ActiveLaser.State == ShotStates.Free)
                {
                    SetPosition(ActiveLaser, Start, Target, Direction);
                    ActiveLaser.Speed = LaserSpeed;
                    ActiveLaser.SpeedAdd = 0f;
                    ActiveLaser.SpeedMaximum = LaserSpeed;
                    ActiveLaser.HomingDelay = RocketHomingDelay;
                    ActiveLaser.HomingTime = RocketHomingTime;
                    ActiveLaser.Life = LaserLife;
                    ActiveLaser.Color = new Vector3(0f, 128f, 128f);
                    ActiveLaser.Scale = 1f;
                    ActiveLaser.ScaleAdd = 0f;
                    ActiveLaser.ScaleMaximum = 1f;
                    return ActiveLaser;
                }
            }

            return null;
        }

        /// <summary>
        /// CLaserGun::SetVisualCode: the size, growth, colour and speed of each look.
        /// </summary>
        public static void SetLaserLook(TrailShot Laser, Weapon.LaserLooks Look)
        {
            switch (Look)
            {
                case Weapon.LaserLooks.Green:
                    SetLaserScale(Laser, 0.1f, 0.1f, 0.5f);
                    Laser.Color = new Vector3(64f, 128f, 64f);
                    break;

                case Weapon.LaserLooks.Blue:
                    SetLaserScale(Laser, 0.2f, 0.4f, 0.8f);
                    Laser.Speed = 30f;
                    Laser.Color = new Vector3(64f, 64f, 128f);
                    break;

                case Weapon.LaserLooks.Purple:
                    SetLaserScale(Laser, 0.2f, 0.4f, 1.4f);
                    SetLaserSpeed(Laser, 15f, 5f, 40f);
                    Laser.Color = new Vector3(128f, 32f, 128f);
                    break;

                case Weapon.LaserLooks.Cyan:
                    SetLaserScale(Laser, 0.2f, 0.2f, 0.6f);
                    SetLaserSpeed(Laser, 0f, 2f, 35f);
                    Laser.HomingDelay = 0;
                    Laser.HomingTime = 99999;
                    Laser.Life = 75;
                    Laser.Color = new Vector3(0f, 128f, 128f);
                    break;

                case Weapon.LaserLooks.Orange:
                    SetLaserScale(Laser, 0.4f, 0.4f, 1.8f);
                    SetLaserSpeed(Laser, 10f, 5f, 30f);
                    Laser.HomingDelay = 0;
                    Laser.HomingTime = 5;
                    Laser.Life = 75;
                    Laser.Color = new Vector3(128f, 64f, 0f);
                    break;
            }
        }

        public void Step()
        {
            foreach (TrailShot ActiveRocket in ArrayRocket)
            {
                StepRocket(ActiveRocket);
            }

            StepMachineGun();

            foreach (TrailShot ActiveLaser in ArrayLaser)
            {
                StepLaser(ActiveLaser);
            }
        }

        /// <summary>
        /// CreatSmoothPass: a Catmull-Rom curve through the ring of positions from its oldest (Start), with the points of each span at steps of
        /// 1 / (Division - 1) short of its end. Returns how many points it wrote.
        /// </summary>
        public static int CreateSmoothPath(Vector3[] ArrayRing, int Start, int Division, Vector3[] ArrayPoint)
        {
            int PointCount = ArrayRing.Length;
            int Written = 0;
            float Step = 1f / (Division - 1f);
            int[] ArrayControl = new int[4];
            for (int S = 0; S < PointCount - 1; ++S)
            {
                if (S > 0 && S < PointCount - 2)
                {
                    SetControls(ArrayControl, S - 1, S, S + 1, S + 2);
                }
                else if (S <= 0)
                {
                    SetControls(ArrayControl, 0, 0, 1, 2);
                }
                else
                {
                    SetControls(ArrayControl, S - 1, S, S + 1, S + 1);
                }

                for (int C = 0; C < 4; ++C)
                {
                    ArrayControl[C] = (ArrayControl[C] + Start) % PointCount;
                }

                Vector3 P0 = ArrayRing[ArrayControl[0]];
                Vector3 P1 = ArrayRing[ArrayControl[1]];
                Vector3 P2 = ArrayRing[ArrayControl[2]];
                Vector3 P3 = ArrayRing[ArrayControl[3]];
                float T = 0f;
                while (T < 1f - Step && Written < ArrayPoint.Length)
                {
                    float T2 = T * T;
                    float T3 = T * T2;
                    float W0 = -0.5f * T3 + T2 - 0.5f * T;
                    float W1 = 1.5f * T3 - 2.5f * T2 + 1f;
                    float W2 = -1.5f * T3 + 2f * T2 + 0.5f * T;
                    float W3 = 0.5f * T3 - 0.5f * T2;
                    ArrayPoint[Written] = P0 * W0 + P1 * W1 + P2 * W2 + P3 * W3;
                    T += Step;
                    ++Written;
                }
            }

            return Written;
        }

        /// <summary>
        /// mgLookAtMatrixZ: the model's z along Direction, its y up as far as the direction lets it.
        /// </summary>
        public static Matrix GetLookAtMatrix(Vector3 Direction)
        {
            Vector3 Unit = GetNormal(Direction);
            float Ground = (float)Math.Sqrt(Unit.X * Unit.X + Unit.Z * Unit.Z);
            float Cosine = 0f;
            float Sine = 1f;
            if (Ground != 0f)
            {
                Cosine = Unit.X / Ground;
                Sine = Unit.Z / Ground;
            }

            Matrix Pitch = new Matrix(1f, 0f, 0f, 0f, 0f, Ground, -Unit.Y, 0f, 0f, Unit.Y, Ground, 0f, 0f, 0f, 0f, 1f);
            Matrix Yaw = new Matrix(Sine, 0f, -Cosine, 0f, 0f, 1f, 0f, 0f, Cosine, 0f, Sine, 0f, 0f, 0f, 0f, 1f);
            return Pitch * Yaw;
        }

        /// <summary>
        /// CMachineGun::Step: each bullet moves, its hit becomes the line of its move; on a wall it stops with short sparks where it was, once its
        /// hit touched something it stops, else it lives a tick less.
        /// </summary>
        private void StepMachineGun()
        {
            foreach (MachineGunBullet ActiveBullet in ArrayMachineGunBullet)
            {
                if (!ActiveBullet.IsActive)
                {
                    continue;
                }

                Vector3 PreviousPosition = ActiveBullet.Position;
                ActiveBullet.Position += ActiveBullet.Velocity;
                if (ActiveBullet.Primitive != null)
                {
                    ActiveBullet.Primitive.SetCoord(PreviousPosition, ActiveBullet.Position, ShotRadius);
                }

                if (CheckWall(PreviousPosition, ActiveBullet.Position))
                {
                    StopBullet(ActiveBullet);
                    if (Monsters.BattleEffects != null)
                    {
                        Monsters.BattleEffects.SetShotSpark(PreviousPosition, MachineGunSparkLife, MachineGunSparkCount);
                    }
                }
                else if (ActiveBullet.Primitive != null && ActiveBullet.Primitive.HitNumber > 0)
                {
                    StopBullet(ActiveBullet);
                }
                else
                {
                    --ActiveBullet.Life;
                    if (ActiveBullet.Life <= 0)
                    {
                        StopBullet(ActiveBullet);
                    }
                }
            }
        }

        /// <summary>
        /// CRocketLauncher::Step: the grenade turns toward its target while it homes, flies, and bursts on a wall, once its hit touched something
        /// or when its life is out: ＹグレＨ toward the camera, the battle bank's sound 31, and short sparks unless it only ran out.
        /// </summary>
        private void StepRocket(TrailShot Rocket)
        {
            if (Rocket.State == ShotStates.Free)
            {
                return;
            }

            if (Rocket.State == ShotStates.Fired)
            {
                Rocket.State = ShotStates.Flying;
            }

            if (Rocket.State == ShotStates.Flying)
            {
                Vector3 PreviousPosition = Fly(Rocket);
                if (CheckWall(PreviousPosition, Rocket.Position) || (Rocket.Primitive != null && Rocket.Primitive.HitNumber > 0) || Rocket.Life <= 0)
                {
                    Burst(Rocket);
                }

                if (Rocket.State == ShotStates.Burst)
                {
                    Vector3 EffectPosition = GetTowardCamera(Rocket.Position);
                    CreateEffect(Rocket, GrenadeBurstEffectName, EffectPosition);
                    PlayBattleSound(SoundGrenadeBurst);
                    if (Rocket.Life > 0 && Monsters.BattleEffects != null)
                    {
                        Monsters.BattleEffects.SetShotSpark(EffectPosition, BurstSparkLife, BurstSparkCount);
                    }

                    DeletePrimitive(Rocket);
                }

                StepTrail(Rocket);
            }

            StepBurst(Rocket, RocketPathPointCount);
        }

        /// <summary>
        /// CLaserGun::Step: as a grenade, but a hit on a wall or on something flashes ＹビームＨ in the shot's colour toward the camera with the
        /// battle bank's sound 0x20, and the shot speeds up and grows before its life is checked; the sparks stand at the shot.
        /// </summary>
        private void StepLaser(TrailShot Laser)
        {
            if (Laser.State == ShotStates.Free)
            {
                return;
            }

            if (Laser.State == ShotStates.Fired)
            {
                Laser.State = ShotStates.Flying;
            }

            if (Laser.State == ShotStates.Flying)
            {
                Vector3 PreviousPosition = Fly(Laser);
                if (CheckWall(PreviousPosition, Laser.Position))
                {
                    Burst(Laser);
                    FlashLaser(Laser);
                }

                if (Laser.Primitive != null && Laser.Primitive.HitNumber > 0)
                {
                    Burst(Laser);
                    FlashLaser(Laser);
                }

                Laser.Speed = Math.Min(Laser.Speed + Laser.SpeedAdd, Laser.SpeedMaximum);
                Laser.Scale = Math.Min(Laser.Scale + Laser.ScaleAdd, Laser.ScaleMaximum);
                if (Laser.Life <= 0)
                {
                    Burst(Laser);
                }

                if (Laser.State == ShotStates.Burst)
                {
                    if (Laser.Life > 0 && Monsters.BattleEffects != null)
                    {
                        Monsters.BattleEffects.SetShotSpark(Laser.Position, BurstSparkLife, BurstSparkCount);
                    }

                    DeletePrimitive(Laser);
                }

                StepTrail(Laser);
            }

            StepBurst(Laser, LaserPathPointCount);
        }

        /// <summary>
        /// The timers count down, the shot turns toward its target's target entry (or the point it aimed at) while it homes, then moves; its hit
        /// follows it. Returns where it was.
        /// </summary>
        private Vector3 Fly(TrailShot Shot)
        {
            if (Shot.HomingDelay > 0)
            {
                --Shot.HomingDelay;
            }

            if (Shot.HomingTime > 0)
            {
                --Shot.HomingTime;
            }

            --Shot.Life;

            if (Shot.HomingDelay <= 0 && Shot.HomingTime > 0)
            {
                if (Shot.TargetNumber != -1)
                {
                    ActionMonster Target = Monsters.GetMonster(Shot.TargetNumber);
                    if (Target != null)
                    {
                        Shot.TargetPosition = Target.GetTargetPosition();
                    }
                }

                if (Shot.IsAimedAtPlayer)
                {
                    ActionCharacter AimedPlayer = Monsters.GetTarget(Shot.AimedPlayerNumber);
                    if (AimedPlayer == null)
                    {
                        AimedPlayer = Monsters.Player;
                    }

                    Shot.TargetPosition = AimedPlayer.GetEntryPosition(ActionEntryObject.GroupTarget);
                }

                Vector3 ToTarget = GetNormal(Shot.TargetPosition - Shot.Position);
                Vector3 Gap = ToTarget - Shot.Direction;
                if (Gap.Length() < HomingTurn)
                {
                    Shot.Direction = ToTarget;
                }
                else
                {
                    Shot.Direction += GetNormal(Gap) * HomingTurn;
                }
            }

            Vector3 PreviousPosition = Shot.Position;
            Shot.Position += Shot.Direction * Shot.Speed;
            if (Shot.Primitive != null)
            {
                Shot.Primitive.SetCoord(Shot.Position, ShotRadius);
            }

            return PreviousPosition;
        }

        private void FlashLaser(TrailShot Laser)
        {
            ActionEffect Flash = CreateEffect(Laser, LaserFlashEffectName, GetTowardCamera(Laser.Position));
            if (Flash != null)
            {
                Flash.WorkVector2 = Laser.Color;
                Flash.SetValue(0, BitConverter.SingleToInt32Bits(LaserFlashSize));
            }

            PlayBattleSound(SoundLaserHit);
        }

        private static void Burst(TrailShot Shot)
        {
            Shot.State = ShotStates.Burst;
            Shot.IsModelDrawn = false;
        }

        /// <summary>
        /// Every third tick the shot's position goes into its ring and its trail grows.
        /// </summary>
        private static void StepTrail(TrailShot Shot)
        {
            ++Shot.TrailTimer;
            if (Shot.TrailTimer >= TrailTicks)
            {
                Shot.ArrayTrail[Shot.TrailIndex] = Shot.Position;
                Shot.TrailIndex = (Shot.TrailIndex + 1) % Shot.ArrayTrail.Length;
                Shot.TrailTimer = 0;
                Shot.TrailLength += TrailGrowth;
            }
        }

        /// <summary>
        /// How many points CreateSmoothPath writes for a ring of that length.
        /// </summary>
        private static int GetSmoothPointCount(int RingLength, int Division)
        {
            float Step = 1f / (Division - 1f);
            int SpanPointCount = 0;
            for (float T = 0f; T < 1f - Step; T += Step)
            {
                ++SpanPointCount;
            }

            return (RingLength - 1) * SpanPointCount;
        }

        /// <summary>
        /// A burst shot's trail shrinks a tick at a time; below 3 the slot is free. A shot still there keeps no more trail than its curve has
        /// points, as the Draw that follows each Step cuts it.
        /// </summary>
        private static void StepBurst(TrailShot Shot, int PathPointCount)
        {
            if (Shot.State == ShotStates.Burst)
            {
                --Shot.TrailLength;
                if (Shot.TrailLength < TrailMinimum)
                {
                    Shot.State = ShotStates.Free;
                    return;
                }
            }

            Shot.TrailLength = Math.Min(Shot.TrailLength, PathPointCount);
        }

        private static void SetPosition(TrailShot Shot, Vector3 Start, Vector3 Target, Vector3 Direction)
        {
            Shot.TargetNumber = -1;
            Shot.IsAimedAtPlayer = false;
            Shot.AimedPlayerNumber = ActionCollisionPrimitive.PlayerCharacterId;
            Shot.Primitive = null;
            Shot.Position = Start;
            Shot.TargetPosition = Target;
            Shot.Direction = Direction;
            Shot.State = ShotStates.Fired;
            Shot.TrailTimer = 0;
            Shot.TrailIndex = 0;
            Shot.TrailLength = 0;
            for (int T = 0; T < Shot.ArrayTrail.Length; ++T)
            {
                Shot.ArrayTrail[T] = Start;
            }

            Shot.IsModelDrawn = true;
        }

        private static void SetLaserScale(TrailShot Laser, float Scale, float ScaleAdd, float ScaleMaximum)
        {
            Laser.Scale = Scale;
            Laser.ScaleAdd = ScaleAdd;
            Laser.ScaleMaximum = ScaleMaximum;
        }

        private static void SetLaserSpeed(TrailShot Laser, float Speed, float SpeedAdd, float SpeedMaximum)
        {
            Laser.Speed = Speed;
            Laser.SpeedAdd = SpeedAdd;
            Laser.SpeedMaximum = SpeedMaximum;
        }

        private static void SetControls(int[] ArrayControl, int First, int Second, int Third, int Fourth)
        {
            ArrayControl[0] = First;
            ArrayControl[1] = Second;
            ArrayControl[2] = Third;
            ArrayControl[3] = Fourth;
        }

        private void Free(TrailShot Shot)
        {
            Shot.State = ShotStates.Free;
            Shot.TrailLength = 0;
            Shot.TrailIndex = 0;
            Shot.IsModelDrawn = false;
            Shot.Primitive = null;
            Shot.TargetNumber = -1;
        }

        private void StopBullet(MachineGunBullet ActiveBullet)
        {
            ActiveBullet.IsActive = false;
            if (ActiveBullet.Primitive != null)
            {
                Monsters.Primitives.Delete(ActiveBullet.Primitive);
                ActiveBullet.Primitive = null;
            }
        }

        private void DeletePrimitive(TrailShot Shot)
        {
            if (Shot.Primitive != null)
            {
                Monsters.Primitives.Delete(Shot.Primitive);
                Shot.Primitive = null;
            }
        }

        /// <summary>
        /// CheckHit of the map's shot collision (mode 4) along the move.
        /// </summary>
        private bool CheckWall(Vector3 PreviousPosition, Vector3 Position)
        {
            if (Monsters.Collision == null)
            {
                return false;
            }

            Vector3 HitPosition;
            int PieceNumber;
            Vector3 HitNormal;
            return Monsters.Collision.GetSurfaceHit(PreviousPosition, Position - PreviousPosition, ActionCharacter.ShotCollisionMode, out HitPosition, out PieceNumber,
                out HitNormal);
        }

        private Vector3 GetTowardCamera(Vector3 Position)
        {
            return Position + GetNormal(Monsters.CameraPosition - Position) * BurstTowardCamera;
        }

        /// <summary>
        /// FxScriptMan's CreateEffSpt: the effect from the list of who fired (the character in play for a monster's shot), its first work vector
        /// at Position.
        /// </summary>
        private ActionEffect CreateEffect(TrailShot Shot, string EffectName, Vector3 Position)
        {
            if (Monsters.Effects == null || Monsters.Player == null)
            {
                return null;
            }

            ActionCharacter Shooter = Monsters.Player;
            if (Shot.Primitive != null && Monsters.GetTarget(Shot.Primitive.Owner) != null)
            {
                Shooter = Monsters.GetTarget(Shot.Primitive.Owner);
            }

            ActionEffect NewEffect = Monsters.Effects.Create(EffectName, Shooter.Character, Shooter.CharacterId, false);
            if (NewEffect != null)
            {
                NewEffect.WorkVector1 = Position;
            }

            return NewEffect;
        }

        private void PlayBattleSound(int SoundNumber)
        {
            if (Monsters.Sounds != null)
            {
                Monsters.Sounds.Play(Monsters.BattleSoundBank, SoundNumber);
            }
        }

        private static Vector3 GetNormal(Vector3 Vector)
        {
            if (Vector.LengthSquared() > 0f)
            {
                Vector.Normalize();
            }

            return Vector;
        }
    }
}
