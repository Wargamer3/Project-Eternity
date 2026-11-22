using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;

namespace ProjectEternity.GameScreens.SorcererStreetScreen.Rendering
{
    public sealed class GoblinAttackPreview : IDisposable
    {
        // The native node offset is known; 60 Hz and the screen-space camera are preview choices.
        public const double FramesPerSecond = 60;
        public const double ImpactSeconds = 58.0 / FramesPerSecond;
        public const string AttackClip = "EB_442 (RSE)";
        public const string ImpactClip = "EB_505 (RSE)";

        private readonly GraphicsDevice Device;
        private readonly AlphaTestEffect Effect;
        private readonly SpriteBatch Cards;
        private EffectPlayer Attack;
        private EffectPlayer Impact;
        private RenderTarget2D Target;
        private readonly GameTime DrawTime;
        private bool Disposed;

        public double Seconds;
        public double Duration;
        public bool IsComplete
        {
            get
            {
                return Seconds >= Duration;
            }
        }
        public bool ImpactStarted
        {
            get
            {
                return Seconds >= ImpactSeconds;
            }
        }
        public bool Mirrored { get; set; }
        public RenderTarget2D Frame
        {
            get
            {
                return Target;
            }
        }

        public GoblinAttackPreview(GraphicsDevice Device, ContentManager Content)
        {
            DrawTime = new GameTime();
            this.Device = Device ?? throw new ArgumentNullException(nameof(Device));
            Effect = new AlphaTestEffect(Device);
            Cards = new SpriteBatch(Device);
            try
            {
                Attack = Load(Content, "Club and Mace Swing.pefx", AttackClip);
                Impact = Load(Content, "Blunt Impact.pefx", ImpactClip);
                Duration = Math.Max(Attack.AnimationDuration(AttackClip), ImpactSeconds + Impact.AnimationDuration(ImpactClip));
                Seek(0);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public static string AssetPath(string Name)
        {
            return Path.Combine("Content", "Sorcerer Street", "Effects", "Attacks", Name);
        }

        private EffectPlayer Load(ContentManager Content, string Name, string Clip)
        {
            EffectPlayer Model = new EffectPlayer(Device, Content, AssetPath(Name), null, SagaSceneLighting.Default);
            try
            {
                if (!Model.IsEffectModel)
                {
                    throw new InvalidDataException("Goblin preview requires an exported RSE scene: " + Name);
                }

                Model.IsLooping = false;
                Model.IsPaused = true;
                Model.Lighting = SceneLighting.Unlit;
                Model.PlayAnimation(Clip);
                if (Model.AnimationDuration(Clip) <= 0)
                {
                    throw new InvalidDataException("Goblin preview requires a nonempty scene timeline: " + Name);
                }

                return Model;
            }
            catch
            {
                Model.Dispose();
                throw;
            }
        }

        public void Advance(double ElapsedSeconds)
        {
            ThrowIfDisposed();
            if (!FloatingPoint.IsFinite(ElapsedSeconds) || ElapsedSeconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ElapsedSeconds));
            }

            Seek(Math.Min(Duration, Seconds + ElapsedSeconds));
        }

        public void Seek(double Time)
        {
            ThrowIfDisposed();
            if (!FloatingPoint.IsFinite(Time) || Time < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Time));
            }

            Seconds = Math.Min(Time, Duration);
            Attack.SetAnimationSeconds(Seconds);
            Impact.SetAnimationSeconds(Math.Max(0, Seconds - ImpactSeconds));
        }

        public void Prepare(int Width, int Height, Texture2D GoblinCard, Texture2D FighterCard)
        {
            ThrowIfDisposed();
            if (Width <= 0 || Height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Width));
            }

            if (GoblinCard == null || FighterCard == null)
            {
                throw new ArgumentNullException(GoblinCard == null ? nameof(GoblinCard) : nameof(FighterCard));
            }

            if (GoblinCard.GraphicsDevice != Device || FighterCard.GraphicsDevice != Device)
            {
                throw new InvalidOperationException("Preview cards must belong to the preview graphics device.");
            }

            if (Target == null || Target.Width != Width || Target.Height != Height)
            {
                RenderTarget2D Replacement = new RenderTarget2D(Device, Width, Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8);
                Target?.Dispose();
                Target = Replacement;
            }

            RenderTargetBinding[] PreviousTargets = Device.GetRenderTargets();
            Viewport Viewport = Device.Viewport;
            Rectangle Scissor = Device.ScissorRectangle;
            BlendState Blend = Device.BlendState;
            DepthStencilState Depth = Device.DepthStencilState;
            RasterizerState Rasterizer = Device.RasterizerState;
            SamplerState Sampler = Device.SamplerStates[0];
            Texture Texture = Device.Textures[0];
            IndexBuffer Indices = Device.Indices;
            try
            {
                Device.SetRenderTarget(Target);
                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, new Color(24, 28, 36), 1, 0);
                float AttackerX = Width * (Mirrored ? 0.73f : 0.27f);
                float DefenderX = Width - AttackerX;
                float CardY = Height * 0.48f;
                Cards.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                DrawCard(GoblinCard, AttackerX, CardY, Height);
                DrawCard(FighterCard, DefenderX, CardY, Height);
                Cards.End();
                float Scale = Height / 180f;
                Matrix World = Matrix.CreateScale(Mirrored ? -Scale : Scale, Scale, Scale) * Matrix.CreateTranslation(DefenderX - Width * 0.5f, Height * 0.5f - CardY, 0);
                Matrix View = Matrix.CreateLookAt(new Vector3(0, 0, 2000), Vector3.Zero, Vector3.Up);
                Matrix Projection = Matrix.CreateOrthographic(Width, Height, 0.1f, 10000);
                if (Seconds < Attack.AnimationDuration(AttackClip))
                {
                    Attack.Draw(Device, DrawTime, Effect, View, Projection, World);
                }

                if (ImpactStarted && Seconds - ImpactSeconds < Impact.AnimationDuration(ImpactClip))
                {
                    Impact.Draw(Device, DrawTime, Effect, View, Projection, World);
                }
            }
            finally
            {
                Device.SetRenderTargets(PreviousTargets);
                Device.Viewport = Viewport;
                Device.ScissorRectangle = Scissor;
                Device.BlendState = Blend;
                Device.DepthStencilState = Depth;
                Device.RasterizerState = Rasterizer;
                Device.SamplerStates[0] = Sampler;
                Device.Textures[0] = Texture;
                Device.Indices = Indices;
            }
        }

        private void DrawCard(Texture2D Card, float X, float Y, int Height)
        {
            float Scale = Height * 0.55f / Card.Height;
            Cards.Draw(Card, new Vector2(X, Y), null, Color.White, 0, new Vector2(Card.Width, Card.Height) * 0.5f, Scale, SpriteEffects.None, 0);
        }

        private void ThrowIfDisposed()
        {
            if (Disposed)
            {
                throw new ObjectDisposedException(nameof(GoblinAttackPreview));
            }
        }

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }

            Disposed = true;
            Target?.Dispose();
            Attack?.Dispose();
            Impact?.Dispose();
            Effect.Dispose();
            Cards.Dispose();
        }
    }
}
