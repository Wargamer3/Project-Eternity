using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class WorldParticleEmitterTimeline : WorldSpriteTimeline
    {
        public enum EmissionModes { Burst, Continuous, Loop }

        private const int ContinuousDirectionCount = 256;
        private const string TimelineType = "World Particle Emitter";
        private const int MaximumParticles = 4096;

        private readonly List<Vector3> ListParticleDirection;
        private bool ParticleDirectionsChanged = true;
        private int _ParticleCount = 16;
        private float _Spread = 70;
        private float _Speed = 160;
        private int _LifetimeFrames = 24;
        private int _Seed;
        private EmissionModes _EmissionMode;
        private int _ParticlesPerSecond = 24;
        private int _EmissionFrames;

        public WorldParticleEmitterTimeline()
            : base(TimelineType, "New World Particle Emitter")
        {
            ListParticleDirection = new List<Vector3>();
        }

        private WorldParticleEmitterTimeline(BinaryReader BR, ContentManager Content)
            : base(BR, Content, TimelineType)
        {
            ListParticleDirection = new List<Vector3>();
            ParticleCount = BR.ReadInt32();
            Spread = BR.ReadSingle();
            Speed = BR.ReadSingle();
            LifetimeFrames = BR.ReadInt32();
            Seed = BR.ReadInt32();
            EmissionMode = ReadEmissionMode(BR.ReadByte());
            ParticlesPerSecond = BR.ReadInt32();
            EmissionFrames = BR.ReadInt32();
        }

        private static EmissionModes ReadEmissionMode(byte EncodedMode)
        {
            switch (EncodedMode)
            {
                case 1:
                    return EmissionModes.Continuous;

                case 2:
                    return EmissionModes.Loop;

                default:
                    return EmissionModes.Burst;
            }
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new WorldParticleEmitterTimeline(BR, Content);
        }

        protected override void DoSave(BinaryWriter BW)
        {
            base.DoSave(BW);
            BW.Write(_ParticleCount);
            BW.Write(_Spread);
            BW.Write(_Speed);
            BW.Write(_LifetimeFrames);
            BW.Write(_Seed);
            BW.Write(Convert.ToByte(_EmissionMode));
            BW.Write(_ParticlesPerSecond);
            BW.Write(_EmissionFrames);
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            WorldParticleEmitterTimeline CopiedEmitter = new WorldParticleEmitterTimeline();
            CopiedEmitter.CopyWorldSprite(this, ActiveLayer);
            CopiedEmitter._ParticleCount = _ParticleCount;
            CopiedEmitter._Spread = _Spread;
            CopiedEmitter._Speed = _Speed;
            CopiedEmitter._LifetimeFrames = _LifetimeFrames;
            CopiedEmitter._Seed = _Seed;
            CopiedEmitter._EmissionMode = _EmissionMode;
            CopiedEmitter._ParticlesPerSecond = _ParticlesPerSecond;
            CopiedEmitter._EmissionFrames = _EmissionFrames;
            return CopiedEmitter;
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            WorldParticleEmitterTimeline NewEmitter = new WorldParticleEmitterTimeline();
            return CreateWorldSprite(NewEmitter, ActiveAnimation, KeyFrame, MousePosition, NewEmitter.LifetimeFrames);
        }
#endif

        private protected override void AddSprites(WorldSpriteBatch SpriteBatch, Vector2 Origin, int Frame)
        {
            if (ParticleDirectionsChanged)
            {
                SetParticleDirections();
            }

            if (_EmissionMode == EmissionModes.Burst)
            {
                AddBurst(SpriteBatch, GetPositionFromOrigin(Origin), Frame - SpawnFrame);
                return;
            }

            AddContinuousParticles(SpriteBatch, Origin, Frame);
        }

        private void AddBurst(WorldSpriteBatch SpriteBatch, Vector3 Position, int ParticleAge)
        {
            if (ParticleAge < 0 || ParticleAge >= _LifetimeFrames)
            {
                return;
            }

            float TravelDistance = _Speed * Convert.ToSingle(ParticleAge / FramesPerSeconds);
            float Opacity = 1 - ParticleAge / Convert.ToSingle(_LifetimeFrames);
            foreach (Vector3 ParticleDirection in ListParticleDirection)
            {
                SpriteBatch.Add(Position + ParticleDirection * TravelDistance, Opacity);
            }
        }

        private void AddContinuousParticles(WorldSpriteBatch SpriteBatch, Vector2 Origin, int Frame)
        {
            int TrackLength = DeathFrame - SpawnFrame;
            int FrameInTrack = Frame - SpawnFrame;
            if (TrackLength <= 0 || FrameInTrack < 0)
            {
                return;
            }

            double FramesBetweenParticles = FramesPerSeconds / _ParticlesPerSecond;
            long ParticlesPerLoop = 0;
            if (_EmissionMode == EmissionModes.Loop)
            {
                ParticlesPerLoop = Math.Max(1, Convert.ToInt64(Math.Round(TrackLength / FramesBetweenParticles)));
                FramesBetweenParticles = TrackLength / Convert.ToDouble(ParticlesPerLoop);
                FrameInTrack %= TrackLength;
                if (FrameInTrack < 0)
                {
                    FrameInTrack += TrackLength;
                }
            }

            long FirstParticle = Convert.ToInt64(Math.Floor((Convert.ToDouble(FrameInTrack) - _LifetimeFrames) / FramesBetweenParticles)) + 1;
            long LastParticle = Convert.ToInt64(Math.Floor(FrameInTrack / FramesBetweenParticles));
            if (ParticlesPerLoop == 0)
            {
                int EmittingFrames = TrackLength;
                if (_EmissionFrames > 0)
                {
                    EmittingFrames = Math.Min(EmittingFrames, _EmissionFrames);
                }

                FirstParticle = Math.Max(0, FirstParticle);
                LastParticle = Math.Min(LastParticle, Convert.ToInt64(Math.Ceiling(EmittingFrames / FramesBetweenParticles)) - 1);
            }

            FirstParticle = Math.Max(FirstParticle, LastParticle - MaximumParticles + 1);
            for (long P = FirstParticle; P <= LastParticle; P++)
            {
                double BirthFrame = P * FramesBetweenParticles;
                float Age = Convert.ToSingle(FrameInTrack - BirthFrame);
                long DirectionIndex = P;
                if (ParticlesPerLoop > 0)
                {
                    DirectionIndex = P % ParticlesPerLoop;
                    if (DirectionIndex < 0)
                    {
                        DirectionIndex += ParticlesPerLoop;
                    }

                    BirthFrame = DirectionIndex * FramesBetweenParticles;
                }

                Vector3 BirthPosition = GetPositionFromOrigin(Origin, SpawnFrame + BirthFrame);
                Vector3 Direction = ListParticleDirection[Convert.ToInt32(DirectionIndex % ListParticleDirection.Count)];
                float Distance = _Speed * Convert.ToSingle(Age / FramesPerSeconds);
                SpriteBatch.Add(BirthPosition + Direction * Distance, 1 - Age / _LifetimeFrames);
            }
        }

        private void SetParticleDirections()
        {
            ListParticleDirection.Clear();
            Random ParticleRandom = new Random(_Seed);
            float ConeLimit = Convert.ToSingle(Math.Cos(MathHelper.ToRadians(_Spread)));
            int DirectionCount = ContinuousDirectionCount;
            if (_EmissionMode == EmissionModes.Burst)
            {
                DirectionCount = _ParticleCount;
            }

            for (int P = 0; P < DirectionCount; P++)
            {
                float Height = MathHelper.Lerp(ConeLimit, 1, Convert.ToSingle(ParticleRandom.NextDouble()));
                float Azimuth = MathHelper.TwoPi * Convert.ToSingle(ParticleRandom.NextDouble());
                float Radius = Convert.ToSingle(Math.Sqrt(1 - Height * Height));
                ListParticleDirection.Add(new Vector3(Radius * Convert.ToSingle(Math.Cos(Azimuth)), Height, Radius * Convert.ToSingle(Math.Sin(Azimuth))));
            }

            ParticleDirectionsChanged = false;
        }

        #region Properties

        [Category("World Particle Emitter")]
        [Description("Burst emits once. Continuous emits for a set number of frames. Loop repeats continuous emission across the track edges.")]
        [DefaultValue(EmissionModes.Burst)]
        public EmissionModes EmissionMode
        {
            get
            {
                return _EmissionMode;
            }

            set
            {
                _EmissionMode = value;
                ParticleDirectionsChanged = true;
            }
        }

        [Category("World Particle Emitter")]
        [Description("Particles born per second. Loop mode distributes a whole number of emissions across the track.")]
        [DefaultValue(24)]
        public int ParticlesPerSecond
        {
            get
            {
                return _ParticlesPerSecond;
            }

            set
            {
                _ParticlesPerSecond = Math.Max(1, Math.Min(MaximumParticles, value));
            }
        }

        [Category("World Particle Emitter")]
        [Description("Frames after spawn when continuous emission stops. Zero emits through the end of the track.")]
        [DefaultValue(0)]
        public int EmissionFrames
        {
            get
            {
                return _EmissionFrames;
            }

            set
            {
                _EmissionFrames = Math.Max(0, value);
            }
        }

        [Category("World Particle Emitter")]
        [Description("Number of sprites emitted together at the start of the track.")]
        [DefaultValue(16)]
        public int ParticleCount
        {
            get
            {
                return _ParticleCount;
            }

            set
            {
                _ParticleCount = Math.Max(0, Math.Min(MaximumParticles, value));
                ParticleDirectionsChanged = true;
            }
        }

        [Category("World Particle Emitter")]
        [Description("Maximum angle in degrees away from the upward axis.")]
        [DefaultValue(70f)]
        public float Spread
        {
            get
            {
                return _Spread;
            }

            set
            {
                _Spread = MathHelper.Clamp(value, 0, 180);
                ParticleDirectionsChanged = true;
            }
        }

        [Category("World Particle Emitter")]
        [Description("Particle speed in animation units per second.")]
        [DefaultValue(160f)]
        public float Speed
        {
            get
            {
                return _Speed;
            }

            set
            {
                _Speed = Math.Max(0, value);
            }
        }

        [Category("World Particle Emitter")]
        [Description("Frames each particle takes to fade out. The track end can cut the effect short.")]
        [DefaultValue(24)]
        public int LifetimeFrames
        {
            get
            {
                return _LifetimeFrames;
            }

            set
            {
                _LifetimeFrames = Math.Max(1, value);
            }
        }

        [Category("World Particle Emitter")]
        [Description("Seed used to choose the particle directions.")]
        [DefaultValue(0)]
        public int Seed
        {
            get
            {
                return _Seed;
            }

            set
            {
                _Seed = value;
                ParticleDirectionsChanged = true;
            }
        }

        #endregion
    }
}
