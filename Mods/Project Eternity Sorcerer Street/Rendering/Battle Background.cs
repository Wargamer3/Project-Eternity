using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen.Rendering
{
    public sealed class BattleBackground : IDisposable
    {
        private const float CameraHeight = 386.125916f;
        private const float FarGroundZ = -984.251953f;
        private const float NearGroundZ = 590.551208f;
        private const float CameraPitch = 0.009090862f;
        private const float CameraDistance = 447.635162f;
        private const float FieldOfView = 0.629452944f;
        private const float NearPlane = 0.393700778f;
        private const float FarPlane = 118110.234f;
        private const double FadeInSeconds = 0.5;
        private const double FadeOutSeconds = 0.75;

        private readonly GraphicsDevice Device;
        private readonly List<EffectPlayer> ListArena;
        private readonly AlphaTestEffect Effect;
        private readonly GameTime DrawTime;
        private RenderTarget2D BackgroundTarget;
        private double TransitionSeconds;
        private double TransitionDuration = FadeInSeconds;
        private float TransitionStartOpacity;
        private float TransitionTargetOpacity = 1;
        private bool Disposed;

        public float Opacity;
        public IReadOnlyList<EffectPlayer> ListBackgroundModel
        {
            get
            {
                return ListArena.AsReadOnly();
            }
        }

        public Vector3 CameraTarget
        {
            get
            {
                float GroundZ = MathHelper.Lerp(FarGroundZ, NearGroundZ, Opacity);
                return new Vector3(0, CameraHeight, -GroundZ);
            }
        }

        public Vector3 CameraPosition
        {
            get
            {
                float PitchOffset = (float)Math.Sin(CameraPitch) * CameraDistance;
                float ForwardOffset = (float)Math.Cos(CameraPitch) * CameraDistance;
                return CameraTarget + new Vector3(0, -PitchOffset, ForwardOffset);
            }
        }

        public BattleBackground(GraphicsDevice Device, ContentManager Content, string TerrainType)
        {
            ListArena = new List<EffectPlayer>();
            DrawTime = new GameTime();
            this.Device = Device;
            IReadOnlyList<string> ListPath = GetModelPaths(TerrainType);

            Effect = new AlphaTestEffect(Device);
            for (int P = 0; P < ListPath.Count; P++)
            {
                EffectPlayer Arena = new EffectPlayer(Device, Content, ListPath[P], true, null, SorcererStreetModelLighting.Default);
                ListArena.Add(Arena);
                Arena.IsLooping = true;
                if (Arena.AnimationNames.Count > 0)
                {
                    Arena.PlayAnimation(0);
                }
            }
        }

        public static IReadOnlyList<string> GetModelPaths(string TerrainType)
        {
            string[] ArrayArenaName = ArenaFileNames(TerrainType);
            string[] ArrayArenaPath = new string[ArrayArenaName.Length];
            for (int A = 0; A < ArrayArenaName.Length; A++)
            {
                ArrayArenaPath[A] = ContentPaths.GetReadPath(Path.Combine("Content", "Sorcerer Street", "Models", "Battle", ArrayArenaName[A] + ".glb"));
            }
            return ArrayArenaPath;
        }

        public Matrix GetViewMatrix()
        {
            return Matrix.CreateLookAt(CameraPosition, CameraTarget, Vector3.Up);
        }

        public Matrix GetProjectionMatrix(int Width, int Height)
        {
            return Matrix.CreatePerspectiveFieldOfView(FieldOfView, Width / (float)Height, NearPlane, FarPlane);
        }

        public void BeginFadeOut()
        {
            if (TransitionTargetOpacity == 0)
            {
                return;
            }
            TransitionStartOpacity = Opacity;
            TransitionTargetOpacity = 0;
            TransitionSeconds = 0;
            TransitionDuration = FadeOutSeconds;
        }

        public void Update(GameTime gameTime)
        {
            TransitionSeconds = Math.Min(TransitionDuration, TransitionSeconds + gameTime.ElapsedGameTime.TotalSeconds);
            Opacity = MathHelper.Lerp(TransitionStartOpacity, TransitionTargetOpacity, (float)(TransitionSeconds / TransitionDuration));
            for (int A = 0; A < ListArena.Count; A++)
            {
                ListArena[A].Update(gameTime);
            }
        }

        public void Prepare(int Width, int Height)
        {
            if (Opacity <= 0)
            {
                return;
            }

            ResizeBackgroundTarget(Width, Height);
            RenderTargetBinding[] ArrayPreviousRenderTarget = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Rectangle PreviousScissor = Device.ScissorRectangle;
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Texture PreviousTexture = Device.Textures[0];
            IndexBuffer PreviousIndices = Device.Indices;
            Device.SetRenderTarget(BackgroundTarget);
            Draw(DrawTime, Width, Height);
            Device.SetRenderTargets(ArrayPreviousRenderTarget);
            Device.Viewport = PreviousViewport;
            Device.ScissorRectangle = PreviousScissor;
            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
            Device.Textures[0] = PreviousTexture;
            Device.Indices = PreviousIndices;
        }

        public void Draw(CustomSpriteBatch g, int Width, int Height)
        {
            if (Opacity <= 0)
            {
                return;
            }

            g.Draw(BackgroundTarget, new Rectangle(0, 0, Width, Height), Color.White * Opacity);
        }

        public void Draw(GameTime gameTime, int Width, int Height)
        {
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Black, 1, 0);
            Matrix View = GetViewMatrix();
            Matrix Projection = GetProjectionMatrix(Width, Height);
            for (int A = 0; A < ListArena.Count; A++)
            {
                ListArena[A].Draw(Device, gameTime, Effect, View, Projection, Matrix.Identity);
            }
        }

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }
            Disposed = true;
            for (int A = 0; A < ListArena.Count; A++)
            {
                ListArena[A].Dispose();
            }
            ListArena.Clear();
            if (BackgroundTarget != null)
            {
                BackgroundTarget.Dispose();
            }
            Effect.Dispose();
        }

        private static string[] ArenaFileNames(string TerrainType)
        {
            if (TerrainType == TerrainSorcererStreet.EarthElement)
            {
                return new string[] { "Earth Arena", "Earth Arena Leaves" };
            }
            if (TerrainType == TerrainSorcererStreet.WaterElement)
            {
                return new string[] { "Water Arena" };
            }
            if (TerrainType == TerrainSorcererStreet.FireElement)
            {
                return new string[] { "Fire Arena" };
            }
            if (TerrainType == TerrainSorcererStreet.AirElement)
            {
                return new string[] { "Air Arena", "Air Arena Grass", "Air Arena Windmill Blades" };
            }
            if (TerrainType == TerrainSorcererStreet.MultiElement || TerrainType == TerrainSorcererStreet.MorphElement)
            {
                return new string[] { "Multi-Element Arena" };
            }
            if (UsesNeutralArena(TerrainType))
            {
                return new string[] { "Neutral Arena" };
            }

            return null;
        }

        private static bool UsesNeutralArena(string TerrainType)
        {
            if (TerrainType == TerrainSorcererStreet.NeutralElement)
            {
                return true;
            }
            if (TerrainType == TerrainSorcererStreet.Castle)
            {
                return true;
            }
            if (TerrainType == TerrainSorcererStreet.EastTower)
            {
                return true;
            }
            if (TerrainType == TerrainSorcererStreet.WestTower)
            {
                return true;
            }
            if (TerrainType == TerrainSorcererStreet.NorthTower)
            {
                return true;
            }
            if (TerrainType == TerrainSorcererStreet.SouthTower)
            {
                return true;
            }
            if (TerrainType == TerrainSorcererStreet.Shrine)
            {
                return true;
            }
            if (TerrainType == TerrainSorcererStreet.FortuneTeller)
            {
                return true;
            }
            if (TerrainType == TerrainSorcererStreet.Fountain)
            {
                return true;
            }
            return false;
        }

        private void ResizeBackgroundTarget(int Width, int Height)
        {
            if (HasBackgroundTargetSize(Width, Height))
            {
                return;
            }
            RenderTarget2D Replacement = new RenderTarget2D(Device, Width, Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8);
            if (BackgroundTarget != null)
            {
                BackgroundTarget.Dispose();
            }
            BackgroundTarget = Replacement;
        }

        private bool HasBackgroundTargetSize(int Width, int Height)
        {
            if (BackgroundTarget == null || BackgroundTarget.IsDisposed)
            {
                return false;
            }
            return BackgroundTarget.Width == Width && BackgroundTarget.Height == Height;
        }
    }
}
