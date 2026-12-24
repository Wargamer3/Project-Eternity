using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Dark Cloud 2's battle effects (BattleEffectMan BattleFX, dng_effect.cpp), drawn with the system pictures: the sparks of a hit or a guard
    /// (CHitEffectImage, 32 to each, drawn as small pictures of effect00 or as lines), the flash at the hit (CFlushEffect, a picture of effect01
    /// that grows and fades) and the clouds and glitter a dying monster leaves (CDeadEffect, 48 to each, pictures of effect00 in seven colours).
    /// The dungeon keeps 4 of each kind (dng_main) and takes the next one each time, the oldest giving way. Everything steps once a tick after
    /// the hits were checked. As the game does, a hit's sparks are stepped and drawn in order only up to the first one whose life ran out.
    /// </summary>
    public class ActionBattleEffects
    {
        public enum HitKinds { Board, SparkShort, SparkLong }

        public enum DeadKinds { Cloud, Glitter }

        private const int DungeonHitCount = 4;
        public const int FlushCount = 4;
        public const int DeadCount = 4;
        public const int SparkCount = 32;
        public const int DeadPrimitiveCount = 48;

        /// <summary>
        /// The effects stand 20 nearer the camera than the hit.
        /// </summary>
        private const float TowardCamera = 20f;

        public class BattleSpark
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public int Life;
            public int LifeMax;
            public float Alpha;
            public float AlphaStep;
            public float Speed;
            public float Rate;
            public float Size;
            public DeadKinds Kind;
        }

        public class HitEffect
        {
            public readonly BattleSpark[] ArraySpark;
            public HitKinds Kind;
            public int SparkNumber;
            public int LiveNumber;
            public float Gravity;
            public int TextureLeft;
            public int TextureTop;
            public int TextureWidth;
            public int TextureHeight;
            public float SpriteSize;

            public HitEffect()
            {
                ArraySpark = new BattleSpark[SparkCount];
                for (int S = 0; S < SparkCount; ++S)
                {
                    ArraySpark[S] = new BattleSpark();
                }

                Kind = HitKinds.Board;
                SparkNumber = 0;
                LiveNumber = 0;
            }
        }

        public class FlushEffect
        {
            public bool IsActive;
            public Vector3 Position;
            public float Size;
            public float Grow;
            public int FadeSpeed;
            public int Alpha;
            public int TextureU;
            public int TextureV;
            public int TextureSize;
        }

        public class DeadEffect
        {
            public readonly BattleSpark[] ArrayPrimitive;
            public Vector3 Position;
            public float Radius;
            public float Height;
            public float Size;
            public int Duration;
            public int Elapsed;
            public int Next;
            public int LiveNumber;

            public DeadEffect()
            {
                ArrayPrimitive = new BattleSpark[DeadPrimitiveCount];
                for (int P = 0; P < DeadPrimitiveCount; ++P)
                {
                    ArrayPrimitive[P] = new BattleSpark();
                }
            }
        }

        /// <summary>
        /// The picture the sparks are cut from, or null for the system's.
        /// </summary>
        public Texture2D HitPicture;
        public readonly HitEffect[] ArrayHit;
        public readonly FlushEffect[] ArrayFlush;
        public readonly DeadEffect[] ArrayDead;
        private readonly Random EffectRandom;
        private int HitNext;
        private int FlushNext;
        private int DeadNext;

        public ActionBattleEffects(Random EffectRandom)
            : this(EffectRandom, DungeonHitCount)
        {
        }

        public ActionBattleEffects(Random EffectRandom, int HitCount)
        {
            this.EffectRandom = EffectRandom;
            HitPicture = null;
            ArrayHit = new HitEffect[HitCount];
            ArrayFlush = new FlushEffect[FlushCount];
            ArrayDead = new DeadEffect[DeadCount];
            for (int H = 0; H < HitCount; ++H)
            {
                ArrayHit[H] = new HitEffect();
            }

            for (int F = 0; F < FlushCount; ++F)
            {
                ArrayFlush[F] = new FlushEffect();
            }

            for (int D = 0; D < DeadCount; ++D)
            {
                ArrayDead[D] = new DeadEffect();
            }

            Clear();
        }

        public void Clear()
        {
            foreach (HitEffect ActiveHit in ArrayHit)
            {
                ActiveHit.SparkNumber = 0;
                ActiveHit.LiveNumber = 0;
            }

            foreach (FlushEffect ActiveFlush in ArrayFlush)
            {
                ActiveFlush.IsActive = false;
            }

            foreach (DeadEffect ActiveDead in ArrayDead)
            {
                ActiveDead.Duration = 0;
                ActiveDead.LiveNumber = 0;
                ActiveDead.Next = 0;
                foreach (BattleSpark ActivePrimitive in ActiveDead.ArrayPrimitive)
                {
                    ActivePrimitive.Life = 0;
                }
            }

            HitNext = 0;
            FlushNext = 0;
            DeadNext = 0;
        }

        /// <summary>
        /// monster.cpp's HitEffectSet: a monster hit. Yellow dots burst up, a starburst flashes (bigger and longer on a knockdown) and long
        /// sparks fly.
        /// </summary>
        public void SetMonsterHit(Vector3 Point, Vector3 CameraPosition, int HitFlags)
        {
            Vector3 Position = GetTowardCamera(Point, CameraPosition);
            HitEffect FirstHit = SetHit(Position, 30f, 60f, 0.2f, 0.1f, 30, 32);
            FirstHit.Kind = HitKinds.Board;
            SetTextureRectangle(FirstHit, 32, 0, 32, 32);

            if ((HitFlags & ActionHit.HitKnockdown) != 0)
            {
                SetFlush(Position, 8, 16f, 2f, 128, 128, 128);
            }
            else
            {
                SetFlush(Position, 10, 15f, 1.5f, 128, 128, 128);
            }

            HitEffect SecondHit = SetHit(Position, 60f, 45f, 0f, 0f, 15, 16);
            SecondHit.Kind = HitKinds.SparkLong;
        }

        /// <summary>
        /// monster.cpp's GuardEffectSet: short sparks and a small star. Returns where the effects stand, for the guard effect the game starts there
        /// when asked (ガードエフェクトＡ).
        /// </summary>
        public Vector3 SetMonsterGuard(Vector3 Point, Vector3 CameraPosition)
        {
            Vector3 Position = GetTowardCamera(Point, CameraPosition);
            HitEffect GuardHit = SetHit(Position, 50f, 30f, 0f, 0.1f, 30, 32);
            GuardHit.Kind = HitKinds.SparkShort;
            SetFlush(Position, 16, 10f, 3f, 64, 192, 64);
            return Position;
        }

        /// <summary>
        /// actionchara.cpp's HitEffectSet: Max is hit. Dots burst up, a small star flashes at the hit itself and smaller dots spread.
        /// </summary>
        public void SetMaxHit(Vector3 Point, Vector3 CameraPosition)
        {
            Vector3 Position = GetTowardCamera(Point, CameraPosition);
            HitEffect FirstHit = SetHit(Position, 30f, 50f, 0.4f, 0.1f, 30, 32);
            FirstHit.Kind = HitKinds.Board;
            SetFlush(Point, 20, 10f, 2f, 64, 192, 64);

            HitEffect SecondHit = SetHit(Position, 40f, 40f, 0f, 0.05f, 32, 32);
            SecondHit.Kind = HitKinds.Board;
            SetTextureRectangle(SecondHit, 0, 80, 16, 16);
            SecondHit.SpriteSize = 2f;
        }

        /// <summary>
        /// actionchara.cpp's GuardEffectSet: Max guards. Returns where the effects stand, where the game starts the guard effect (ガードエフェクトＡ).
        /// </summary>
        public Vector3 SetMaxGuard(Vector3 Point, Vector3 CameraPosition)
        {
            Vector3 Position = GetTowardCamera(Point, CameraPosition);
            HitEffect GuardHit = SetHit(Position, 50f, 30f, 0f, 0.1f, 30, 32);
            GuardHit.Kind = HitKinds.SparkShort;
            SetFlush(Position, 16, 10f, 3f, 65, 193, 62);
            return Position;
        }

        /// <summary>
        /// The sparks a gun's shot leaves where it stops (CMachineGun, CRocketLauncher and CLaserGun's SethitEffect): short sparks thrown up,
        /// spread 50, speed 30, no power, falling by 0.1.
        /// </summary>
        public void SetShotSpark(Vector3 Origin, int Life, int Count)
        {
            HitEffect ShotHit = SetHit(Origin, 50f, 30f, 0f, 0.1f, Life, Count);
            ShotHit.Kind = HitKinds.SparkShort;
        }

        /// <summary>
        /// CDeadEffect::SetDeadEffect, in the next of the four.
        /// </summary>
        public void SetDead(Vector3 Position, float Radius, float Height, float Size, int Duration)
        {
            DeadEffect ActiveDead = ArrayDead[DeadNext];
            DeadNext = (DeadNext + 1) % DeadCount;
            ActiveDead.Position = Position;
            ActiveDead.Radius = Radius;
            ActiveDead.Height = Height;
            ActiveDead.Size = Size;
            ActiveDead.Duration = Duration;
            ActiveDead.Elapsed = 0;
        }

        /// <summary>
        /// BattleEffectMan::Step: the hits, the flashes, then the deaths.
        /// </summary>
        public void Step()
        {
            foreach (HitEffect ActiveHit in ArrayHit)
            {
                StepHit(ActiveHit);
            }

            foreach (FlushEffect ActiveFlush in ArrayFlush)
            {
                if (!ActiveFlush.IsActive)
                {
                    continue;
                }

                ActiveFlush.Size += ActiveFlush.Grow;
                ActiveFlush.Alpha -= ActiveFlush.FadeSpeed;
                if (ActiveFlush.Alpha <= 0)
                {
                    ActiveFlush.Alpha = 0;
                    ActiveFlush.IsActive = false;
                }
            }

            foreach (DeadEffect ActiveDead in ArrayDead)
            {
                StepDead(ActiveDead);
            }
        }

        private static Vector3 GetTowardCamera(Vector3 Point, Vector3 CameraPosition)
        {
            Vector3 ToCamera = CameraPosition - Point;
            if (ToCamera.LengthSquared() > 0f)
            {
                ToCamera.Normalize();
            }

            return Point + ToCamera * TowardCamera;
        }

        private static void SetTextureRectangle(HitEffect ActiveHit, int Left, int Top, int Width, int Height)
        {
            ActiveHit.TextureLeft = Left;
            ActiveHit.TextureTop = Top;
            ActiveHit.TextureWidth = Width;
            ActiveHit.TextureHeight = Height;
        }

        /// <summary>
        /// The splash a racing fish leaves behind it, Size wide, with pictures cut at TextureCell.
        /// </summary>
        public void SetSplash(Vector3 Origin, Vector3 Direction, float Spread, float Gravity, int Count, float Size, Rectangle TextureCell)
        {
            HitEffect Splash = SetHit(Origin, Direction, Spread, 30f, 0.4f, Gravity, 20, Count);
            Splash.Kind = HitKinds.Board;
            Splash.SpriteSize = Size;
            SetTextureRectangle(Splash, TextureCell.X, TextureCell.Y, TextureCell.Width, TextureCell.Height);
        }

        private HitEffect SetHit(Vector3 Origin, float Spread, float Speed, float Power, float Gravity, int Life, int Count)
        {
            return SetHit(Origin, Vector3.Up, Spread, Speed, Power, Gravity, Life, Count);
        }

        /// <summary>
        /// CHitEffectImage::SethitEffect in the next of the effects, its sparks thrown from the hit: each toward a point Speed along Direction from
        /// it spread by Spread, starting within 3 below the hit, living about Life ticks and slowing by up to half of Power a tick.
        /// </summary>
        private HitEffect SetHit(Vector3 Origin, Vector3 Direction, float Spread, float Speed, float Power, float Gravity, int Life, int Count)
        {
            HitEffect ActiveHit = ArrayHit[HitNext];
            HitNext = (HitNext + 1) % ArrayHit.Length;

            int SparkNumber = Math.Min(Count, SparkCount);
            Vector3 Center = Origin + Direction * Speed;
            ActiveHit.Gravity = Gravity;
            ActiveHit.LiveNumber = SparkNumber;
            ActiveHit.SparkNumber = SparkNumber;
            for (int S = 0; S < SparkNumber; ++S)
            {
                BattleSpark ActiveSpark = ActiveHit.ArraySpark[S];
                float X = Center.X + 2f * (Spread * GetRandom()) - Spread;
                float Y = Center.Y + 2f * (Spread * GetRandom()) - Spread;
                float Z = Center.Z + 2f * (Spread * GetRandom()) - Spread;
                ActiveSpark.Velocity = new Vector3(X, Y, Z) - Origin;
                if (ActiveSpark.Velocity.LengthSquared() > 0f)
                {
                    ActiveSpark.Velocity.Normalize();
                }

                ActiveSpark.Position = new Vector3(Origin.X + 3f * GetRandom() - 3f, Origin.Y + 3f * GetRandom() - 3f, Origin.Z + 3f * GetRandom() - 3f);
                ActiveSpark.Life = Life + (int)(Life * GetRandom()) - Life / 2;
                ActiveSpark.Alpha = 1f;
                ActiveSpark.AlphaStep = 1f / ActiveSpark.Life;
                ActiveSpark.Speed = Speed / ActiveSpark.Life;
                ActiveSpark.Rate = Power * (0.5f * GetRandom());
                ActiveSpark.Size = 32f + 200f * GetRandom();
            }

            SetTextureRectangle(ActiveHit, 0, 0, 0x1F, 0x1F);
            ActiveHit.SpriteSize = 5f;
            return ActiveHit;
        }

        private void SetFlush(Vector3 Position, int FadeSpeed, float Size, float Grow, int TextureU, int TextureV, int TextureSize)
        {
            FlushEffect ActiveFlush = ArrayFlush[FlushNext];
            FlushNext = (FlushNext + 1) % FlushCount;
            ActiveFlush.Position = Position;
            ActiveFlush.FadeSpeed = FadeSpeed;
            ActiveFlush.Alpha = 160;
            ActiveFlush.IsActive = true;
            ActiveFlush.Size = Size;
            ActiveFlush.Grow = Grow;
            ActiveFlush.TextureU = TextureU;
            ActiveFlush.TextureV = TextureV;
            ActiveFlush.TextureSize = TextureSize;
        }

        /// <summary>
        /// CHitEffectImage::Step: each spark moves at its speed, falls by the gravity and slows; the walk stops at the first spark whose life is out.
        /// </summary>
        private static void StepHit(HitEffect ActiveHit)
        {
            if (ActiveHit.LiveNumber <= 0)
            {
                return;
            }

            for (int S = 0; S < ActiveHit.SparkNumber; ++S)
            {
                BattleSpark ActiveSpark = ActiveHit.ArraySpark[S];
                if (ActiveSpark.Life <= 0)
                {
                    return;
                }

                ActiveSpark.Position += ActiveSpark.Velocity * ActiveSpark.Speed;
                ActiveSpark.Velocity.Y -= ActiveHit.Gravity;
                if (!(ActiveSpark.Speed <= 0f))
                {
                    ActiveSpark.Speed -= ActiveSpark.Rate;
                }

                --ActiveSpark.Life;
                ActiveSpark.Alpha -= ActiveSpark.AlphaStep;
                if (ActiveSpark.Life <= 0)
                {
                    --ActiveHit.LiveNumber;
                }
            }
        }

        /// <summary>
        /// CDeadEffect::Step: the clouds and glitter drift up and slow sideways; for its duration the effect makes a cloud and a glitter each
        /// tick, and ten clouds on its first tick.
        /// </summary>
        private void StepDead(DeadEffect ActiveDead)
        {
            if (ActiveDead.Duration <= 0 && ActiveDead.LiveNumber <= 0)
            {
                return;
            }

            foreach (BattleSpark ActivePrimitive in ActiveDead.ArrayPrimitive)
            {
                if (ActivePrimitive.Life <= 0)
                {
                    continue;
                }

                ActivePrimitive.Position += ActivePrimitive.Velocity;
                ActivePrimitive.Velocity.X -= 0.2f * ActivePrimitive.Velocity.X;
                ActivePrimitive.Velocity.Z -= 0.2f * ActivePrimitive.Velocity.Z;
                if (ActivePrimitive.Kind == DeadKinds.Glitter)
                {
                    ActivePrimitive.Size -= 0.01f;
                }

                --ActivePrimitive.Life;
                if (ActivePrimitive.Life <= 0)
                {
                    --ActiveDead.LiveNumber;
                }
            }

            if (ActiveDead.Duration > 0 && ActiveDead.Elapsed < ActiveDead.Duration)
            {
                ++ActiveDead.Elapsed;
                if (ActiveDead.Elapsed >= ActiveDead.Duration)
                {
                    ActiveDead.Duration = 0;
                }

                if (ActiveDead.Elapsed == 1)
                {
                    for (int C = 0; C < 10; ++C)
                    {
                        CreateDeadPrimitive(ActiveDead, DeadKinds.Cloud);
                    }
                }

                CreateDeadPrimitive(ActiveDead, DeadKinds.Cloud);
                CreateDeadPrimitive(ActiveDead, DeadKinds.Glitter);
            }
        }

        /// <summary>
        /// CDeadEffect::CreatPrim: a cloud or a glitter somewhere within the radius and the lower 0.3 of the height, thrown sideways and up.
        /// </summary>
        private void CreateDeadPrimitive(DeadEffect ActiveDead, DeadKinds Kind)
        {
            BattleSpark ActivePrimitive = ActiveDead.ArrayPrimitive[ActiveDead.Next];
            ActivePrimitive.Kind = Kind;
            ActivePrimitive.Position = new Vector3(2f * (ActiveDead.Radius * GetRandom()) - ActiveDead.Radius, 0.3f * (ActiveDead.Height * GetRandom()),
                2f * (ActiveDead.Radius * GetRandom()) - ActiveDead.Radius);
            ActivePrimitive.Velocity = new Vector3(8f * GetRandom() - 4f, 1f + 0.5f * GetRandom(), 8f * GetRandom() - 4f);
            ActivePrimitive.Life = (int)(10f * GetRandom()) + 20;
            ActivePrimitive.LifeMax = ActivePrimitive.Life;
            ActivePrimitive.Speed = 0.2f;
            if (Kind == DeadKinds.Cloud)
            {
                ActivePrimitive.Size = 1.5f + ActiveDead.Size * GetRandom();
                ActivePrimitive.Rate = 32f + 8f * GetRandom();
            }
            else
            {
                ActivePrimitive.Size = 0.1f + ActiveDead.Size * (0.8f * GetRandom());
                ActivePrimitive.Rate = 32f + 64f * GetRandom();
            }

            ActiveDead.Next = (ActiveDead.Next + 1) % DeadPrimitiveCount;
            ++ActiveDead.LiveNumber;
        }

        private float GetRandom()
        {
            return (float)EffectRandom.NextDouble();
        }
    }
}
