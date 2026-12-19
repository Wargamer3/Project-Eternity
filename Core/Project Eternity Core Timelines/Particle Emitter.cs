using System;
using System.IO;
#if !WINDOWS_UAP
using System.Windows.Forms;
#endif
using System.ComponentModel;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public class ParticleEmitterTimeline : CoreTimeline
    {
        public enum ParticleBlendStates { AlphaBlend, Additive };

        private const string TimelineType = "Particle Emitter";

        private readonly ContentManager ParticleContent;
        private readonly Core.ParticleSystem.ParticleSystem2D ParticleSystem;

        private Random ParticleRandom;
        private int LastParticleFrame;

        private int InternalWidth;
        private int InternalHeight;

        private ParticleBlendStates _ParticleBlendState;
        private Vector2 _SpawnOffset;
        private Vector2 _SpawnOffsetRandom;
        private double _ParticlesPerSeconds;
        private double TimeElapsedSinceLastParticle;
        private double TimeBetweenEachParticle;

        public ParticleEmitterTimeline()
            : base(TimelineType, "New Particle Emitter")
        {
            ParticleRandom = new Random(0);
            LastParticleFrame = -1;
            Origin = new Point(Width / 2, Height / 2);
            _ParticleBlendState = ParticleBlendStates.Additive;
        }

        private ParticleEmitterTimeline(Core.ParticleSystem.ParticleSystem2D ParticleSystem, ContentManager Content)
            : this()
        {
            this.ParticleSystem = ParticleSystem;
            ParticleContent = Content;

            ParticlesPerSeconds = 30;
            ParticleBlendState = ParticleBlendStates.AlphaBlend;
            SpawnSpeed = new Vector2(-0.5f, 1.8f);
            SpawnSpeedRandom = new Vector2(1, 0);
            InternalWidth = 32;
            InternalHeight = 32;
            Origin = new Point(Width / 2, Height / 2);
        }

        public ParticleEmitterTimeline(BinaryReader BR, ContentManager Content)
            : base(BR, TimelineType)
        {
            ParticleContent = Content;
            ParticleRandom = new Random(0);
            LastParticleFrame = -1;

            Core.ParticleSystem.ParticleSettings ParticleSettings = new Core.ParticleSystem.ParticleSettings();
            ParticleSettings.TextureName = BR.ReadString();
            ParticleSettings.MaxParticles = 16384;
            ParticleSettings.MinScale = new Vector2(1, 1);
            ParticleSettings.DurationInSeconds = 1d;
            ParticleSettings.Gravity = new Vector2(0, 0);
            ParticleSettings.NumberOfImages = 16;
            ParticleSettings.BlendState = BlendState.AlphaBlend;
            ParticleSettings.StartingAlpha = 0.7f;
            ParticleSettings.EndAlpha = 0.1f;

            _SpawnOffset = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            _SpawnOffsetRandom = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            SpawnSpeed = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            SpawnSpeedRandom = new Vector2(BR.ReadSingle(), BR.ReadSingle());

            ParticlesPerSeconds = BR.ReadDouble();
            ParticleSettings.DurationInSeconds = BR.ReadSingle();
            float SpeedMultiplier = BR.ReadSingle();
            ParticleSettings.NumberOfImages = BR.ReadInt32();
            ParticleSettings.Gravity = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            Vector2 Size = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            ParticleSettings.MinScale = new Vector2(BR.ReadSingle(), BR.ReadSingle());
            ParticleSettings.StartingAlpha = BR.ReadSingle();
            ParticleSettings.EndAlpha = BR.ReadSingle();
            ParticleBlendStates Blend = (ParticleBlendStates)BR.ReadByte();

            TimeBetweenEachParticle = 1 / ParticlesPerSeconds;
            ParticleSystem = new Core.ParticleSystem.ParticleSystem2D(ParticleSettings);
            ParticleSystem.LoadContent(Content, GameScreen.GraphicsDevice, Matrix.Identity);

            ParticleBlendState = Blend;
            this.SpeedMultiplier = SpeedMultiplier;
            this.Size = Size;
            UpdateSize();

            int DicAnimationSpriteKeyFrameCount = BR.ReadInt32();
            for (int E = 0; E < DicAnimationSpriteKeyFrameCount; E++)
            {
                int Key = BR.ReadInt32();

                VisibleAnimationObjectKeyFrame NewAnimatedBitmapKeyFrame = new VisibleAnimationObjectKeyFrame(BR);

                DicAnimationKeyFrame.Add(Key, NewAnimatedBitmapKeyFrame);
            }

            Origin = new Point(Width / 2, Height / 2);
        }

        protected override VisibleTimeline DoLoadCopy(BinaryReader BR, ContentManager Content, AnimationClass.AnimationLayer ActiveLayer)
        {
            return new ParticleEmitterTimeline(BR, Content);
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(ParticleSystem.settings.TextureName);

            BW.Write(SpawnOffset.X);
            BW.Write(SpawnOffset.Y);
            BW.Write(SpawnOffsetRandom.X);
            BW.Write(SpawnOffsetRandom.Y);
            BW.Write(SpawnSpeed.X);
            BW.Write(SpawnSpeed.Y);
            BW.Write(SpawnSpeedRandom.X);
            BW.Write(SpawnSpeedRandom.Y);

            BW.Write(ParticlesPerSeconds);
            BW.Write(DurationInSeconds);
            BW.Write(SpeedMultiplier);
            BW.Write(NumberOfImages);
            BW.Write(Gravity.X);
            BW.Write(Gravity.Y);
            BW.Write(Size.X);
            BW.Write(Size.Y);
            BW.Write(MinScale.X);
            BW.Write(MinScale.Y);
            BW.Write(StartingAlpha);
            BW.Write(EndAlpha);
            BW.Write((byte)_ParticleBlendState);

            BW.Write(DicAnimationKeyFrame.Count);
            foreach (KeyValuePair<int, VisibleAnimationObjectKeyFrame> KeyFrame in DicAnimationKeyFrame)
            {
                BW.Write(KeyFrame.Key);
                KeyFrame.Value.Save(BW);
            }
        }

        public override Timeline Copy(AnimationClass.AnimationLayer ActiveLayer)
        {
            Core.ParticleSystem.ParticleSystem2D CopiedParticleSystem = new Core.ParticleSystem.ParticleSystem2D(ParticleSystem.settings);
            CopiedParticleSystem.LoadContent(ParticleContent, GameScreen.GraphicsDevice, Matrix.Identity);
            ParticleEmitterTimeline CopiedEmitter = new ParticleEmitterTimeline(CopiedParticleSystem, ParticleContent);
            CopiedEmitter.UpdateFrom(this, ActiveLayer);
            CopiedEmitter.SpawnOffsetRandom = SpawnOffsetRandom;
            CopiedEmitter.SpawnOffset = SpawnOffset;
            CopiedEmitter.SpawnSpeed = SpawnSpeed;
            CopiedEmitter.SpawnSpeedRandom = SpawnSpeedRandom;
            CopiedEmitter.ParticlesPerSeconds = ParticlesPerSeconds;
            CopiedEmitter.SpeedMultiplier = SpeedMultiplier;
            CopiedEmitter.Size = Size;
            CopiedEmitter.ParticleBlendState = ParticleBlendState;
            return CopiedEmitter;
        }

        public override void ReleaseResources()
        {
            ParticleSystem.Dispose();
        }

#if !WINDOWS_UAP
        public override List<VisibleTimeline> CreateNewEditorItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame, System.Drawing.Point MousePosition)
        {
            List<VisibleTimeline> ListReturnValue = new List<VisibleTimeline>();

            AnimatedBitmapSpawnerHelper NewSpawner = new AnimatedBitmapSpawnerHelper();
            if (NewSpawner.ShowDialog() == DialogResult.OK)
            {
                string SpriteName = "Animations/Sprites/" + NewSpawner.SpawnViewer.BitmapName;

                Core.ParticleSystem.ParticleSettings ParticleSettings = new Core.ParticleSystem.ParticleSettings();
                ParticleSettings.TextureName = SpriteName;
                ParticleSettings.MaxParticles = 16384;
                ParticleSettings.MinScale = new Vector2(1, 1);
                ParticleSettings.DurationInSeconds = 1d;
                ParticleSettings.Gravity = new Vector2(0, 0);
                ParticleSettings.NumberOfImages = 1;
                ParticleSettings.BlendState = BlendState.AlphaBlend;
                ParticleSettings.StartingAlpha = 0.7f;
                ParticleSettings.EndAlpha = 0.1f;
                int StripIndex = SpriteName.IndexOf("_strip");
                if (StripIndex > 0)
                {
                    StripIndex += 6;
                    string ImageInformation = SpriteName.Substring(StripIndex);
                    ParticleSettings.NumberOfImages = Convert.ToInt32(ImageInformation);
                }
                Core.ParticleSystem.ParticleSystem2D NewParticleSystem = new Core.ParticleSystem.ParticleSystem2D(ParticleSettings);
                NewParticleSystem.LoadContent(ActiveAnimation.Content, GameScreen.GraphicsDevice, Matrix.Identity);

                ParticleEmitterTimeline NewEmitter = new ParticleEmitterTimeline(NewParticleSystem, ActiveAnimation.Content);

                NewEmitter.Position = new Vector2(MousePosition.X, MousePosition.Y);
                NewEmitter.SpawnFrame = KeyFrame;
                NewEmitter.DeathFrame = KeyFrame + 60;
                NewEmitter.IsUsed = true;//Disable the spawner as we spawn the AnimatedBitmap manually.
                NewEmitter.Add(KeyFrame, new VisibleAnimationObjectKeyFrame(new Vector2(NewEmitter.Position.X, NewEmitter.Position.Y), true, -1));

                ListReturnValue.Add(NewEmitter);
            }
            return ListReturnValue;
        }
#endif

        public override void SpawnItem(AnimationClass ActiveAnimation, AnimationClass.AnimationLayer ActiveLayer, int KeyFrame)
        {
            base.SpawnItem(ActiveAnimation, ActiveLayer, KeyFrame);

            ParticleSystem.ClearParticles();
            ParticleRandom = new Random(0);
            TimeElapsedSinceLastParticle = 0;
            LastParticleFrame = KeyFrame - 1;
        }

        public override void UpdateAnimationObject(int KeyFrame)
        {
            //An Event is being executed.
            if (NextEvent != null)
            {
                UpdateAnimationSprite(KeyFrame);
            }
            else
            {
                Position = PositionOld;
                ScaleFactor = ScaleFactorOld;
                Angle = AngleOld;
                Alpha = AlphaOld;
                DrawingDepth = DrawingDepthOld;
            }


            VisibleAnimationObjectKeyFrame ActiveKeyFrame;
            VisibleAnimationObjectKeyFrame ActiveAnimationSpriteKeyFrame;

            if (DicAnimationKeyFrame.TryGetValue(KeyFrame, out ActiveAnimationSpriteKeyFrame))
            {
                ActiveKeyFrame = ActiveAnimationSpriteKeyFrame;
                //If that animation has already been used, skip it.
                if (!ActiveKeyFrame.IsUsed)
                {
                    int NextKeyFrame = ActiveKeyFrame.NextKeyFrame;
                    OnNewKeyFrameAnimationSprite(ActiveKeyFrame);

                    if (DicAnimationKeyFrame.TryGetValue(NextKeyFrame, out ActiveAnimationSpriteKeyFrame))
                    {
                        ActiveKeyFrame = ActiveAnimationSpriteKeyFrame;
                        if (ActiveKeyFrame.IsProgressive)
                        {
                            OnProgressiveNextKeyFrameAnimationSprite(ActiveKeyFrame, KeyFrame, NextKeyFrame);
                        }
                        else
                        {
                            NextEvent = null;
                        }
                    }
                }
            }

            if (KeyFrame > LastParticleFrame)
            {
                UpdateParticles();
                LastParticleFrame = KeyFrame;
            }
        }

        private void UpdateParticles()
        {
            double FrameSeconds = 1 / FramesPerSeconds;
            TimeElapsedSinceLastParticle += FrameSeconds;
            while (TimeElapsedSinceLastParticle >= TimeBetweenEachParticle)
            {
                TimeElapsedSinceLastParticle -= TimeBetweenEachParticle;
                Vector2 ParticlePosition = Position + SpawnOffset + new Vector2(Convert.ToSingle(ParticleRandom.NextDouble()), Convert.ToSingle(ParticleRandom.NextDouble())) * SpawnOffsetRandom;
                Vector2 ParticleSpeed = SpawnSpeed + new Vector2(Convert.ToSingle(ParticleRandom.NextDouble()), Convert.ToSingle(ParticleRandom.NextDouble())) * SpawnSpeedRandom;
                ParticleSystem.AddParticle(ParticlePosition, ParticleSpeed);
            }

            ParticleSystem.Update(FrameSeconds);
        }

        private void UpdateSize()
        {
            InternalWidth = (int)Math.Max(32, Math.Abs(_SpawnOffsetRandom.X));
            InternalHeight = (int)Math.Max(32, Math.Abs(_SpawnOffsetRandom.Y));
            if (InternalWidth <= 32)
            {
                Origin.X = InternalWidth / 2 - (int)_SpawnOffset.X;
            }
            else
            {
                Origin.X = InternalWidth - (int)(_SpawnOffset.X + _SpawnOffsetRandom.X);
            }
            if (InternalHeight <= 32)
            {
                Origin.Y = InternalHeight / 2 - (int)_SpawnOffset.Y;
            }
            else
            {
                Origin.Y = InternalHeight - (int)(_SpawnOffset.Y + _SpawnOffsetRandom.Y);
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
        }

        public override void Draw(CustomSpriteBatch g, bool IsInEditMode)
        {
        }

        public override void Draw3D(CustomSpriteBatch g, bool IsInEditMode, Matrix TransformationMatrix2D, Matrix WorldViewProjection)
        {
            GraphicsDevice Graphics = g.GraphicsDevice;
            Viewport Viewport = Graphics.Viewport;
            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Viewport.Width, Viewport.Height, 0, 0, 1);
            if (Graphics.UseHalfPixelOffset)
            {
                Projection = Matrix.CreateTranslation(-0.5f, -0.5f, 0) * Projection;
            }

            BlendState Blend = Graphics.BlendState;
            DepthStencilState Depth = Graphics.DepthStencilState;
            RasterizerState Rasterizer = Graphics.RasterizerState;
            SamplerState Sampler = Graphics.SamplerStates[0];
            Texture Texture = Graphics.Textures[0];
            IndexBuffer Indices = Graphics.Indices;
            try
            {
                Graphics.RasterizerState = RasterizerState.CullNone;
                ParticleSystem.parameters["ViewProjection"].SetValue(TransformationMatrix2D * Projection);
                ParticleSystem.Draw(Graphics, Vector2.Zero);
            }
            finally
            {
                Graphics.BlendState = Blend;
                Graphics.DepthStencilState = Depth;
                Graphics.RasterizerState = Rasterizer;
                Graphics.SamplerStates[0] = Sampler;
                Graphics.Textures[0] = Texture;
                Graphics.Indices = Indices;
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public override int Width
        {
            get
            {
                return InternalWidth;
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public override int Height
        {
            get
            {
                return InternalHeight;
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public Vector2 SpawnOffset
        {
            get
            {
                return _SpawnOffset;
            }

            set
            {
                _SpawnOffset = value;
                UpdateSize();
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public Vector2 SpawnOffsetRandom
        {
            get
            {
                return _SpawnOffsetRandom;
            }

            set
            {
                _SpawnOffsetRandom = value;
                UpdateSize();
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public Vector2 SpawnSpeed { get; set; }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public Vector2 SpawnSpeedRandom { get; set; }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public double ParticlesPerSeconds
        {
            get
            {
                return _ParticlesPerSeconds;
            }

            set
            {
                _ParticlesPerSeconds = value;
                TimeBetweenEachParticle = 1 / _ParticlesPerSeconds;
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public float DurationInSeconds
        {
            get
            {
                return ParticleSystem.parameters["Duration"].GetValueSingle();
            }

            set
            {
                ParticleSystem.parameters["Duration"].SetValue(value);
                ParticleSystem.settings.DurationInSeconds = value;
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public float SpeedMultiplier
        {
            get
            {
                return ParticleSystem.parameters["SpeedMultiplier"].GetValueSingle();
            }

            set
            {
                ParticleSystem.parameters["SpeedMultiplier"].SetValue(value);
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public int NumberOfImages
        {
            get
            {
                return ParticleSystem.settings.NumberOfImages;
            }

            set
            {
                ParticleSystem.settings.NumberOfImages = value;
                ParticleSystem.parameters["NumberOfImages"].SetValue(value);
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public Vector2 Gravity
        {
            get
            {
                return ParticleSystem.parameters["Gravity"].GetValueVector2();
            }

            set
            {
                ParticleSystem.parameters["Gravity"].SetValue(value);
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public Vector2 Size
        {
            get
            {
                return ParticleSystem.parameters["Size"].GetValueVector2();
            }

            set
            {
                ParticleSystem.parameters["Size"].SetValue(value);
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public Vector2 MinScale
        {
            get
            {
                return ParticleSystem.settings.MinScale;
            }

            set
            {
                ParticleSystem.settings.MinScale = value;
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public float StartingAlpha
        {
            get
            {
                return ParticleSystem.parameters["StartingAlpha"].GetValueSingle();
            }

            set
            {
                ParticleSystem.parameters["StartingAlpha"].SetValue(value);
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public float EndAlpha
        {
            get
            {
                return ParticleSystem.parameters["EndAlpha"].GetValueSingle();
            }

            set
            {
                ParticleSystem.parameters["EndAlpha"].SetValue(value);
            }
        }

        [CategoryAttribute("Particle System Attributes"),
        DescriptionAttribute(".")]
        public ParticleBlendStates ParticleBlendState
        {
            get
            {
                return _ParticleBlendState;
            }

            set
            {
                _ParticleBlendState = value;
                if (_ParticleBlendState == ParticleBlendStates.AlphaBlend)
                {
                    ParticleSystem.settings.BlendState = BlendState.AlphaBlend;
                }
                else if (_ParticleBlendState == ParticleBlendStates.Additive)
                {
                    ParticleSystem.settings.BlendState = BlendState.Additive;
                }
            }
        }
    }
}
