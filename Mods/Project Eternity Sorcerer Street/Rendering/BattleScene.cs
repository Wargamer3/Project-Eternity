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
    public sealed class BattleScene : IDisposable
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
        private RenderTarget2D SceneTarget;
        private double TransitionSeconds;
        private double TransitionDuration = FadeInSeconds;
        private float TransitionStartOpacity;
        private float TransitionTargetOpacity = 1;
        private bool Disposed;

        public float Opacity;
        public IReadOnlyList<EffectPlayer> SceneModels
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

        public BattleScene(GraphicsDevice Device, ContentManager Content, string TerrainType)
        {
            ListArena = new List<EffectPlayer>();
            DrawTime = new GameTime();
            if (Device == null)
            {
                throw new ArgumentNullException(nameof(Device));
            }

            this.Device = Device;
            IReadOnlyList<string> ListPath = GetModelPaths(TerrainType);
            for (int P = 0; P < ListPath.Count; P++)
            {
                if (!File.Exists(ListPath[P]))
                {
                    throw new FileNotFoundException("The battle scene model is missing.", ListPath[P]);
                }
            }

            Effect = new AlphaTestEffect(Device);
            try
            {
                for (int P = 0; P < ListPath.Count; P++)
                {
                    EffectPlayer Arena = new EffectPlayer(Device, Content, ListPath[P], true, null, SagaSceneLighting.Default);
                    ListArena.Add(Arena);
                    Arena.IsLooping = true;
                    if (Arena.AnimationNames.Count > 0)
                    {
                        Arena.PlayAnimation(0);
                    }
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public static IReadOnlyList<string> GetModelPaths(string TerrainType)
        {
            string[] ArenaNames = ArenaFileNames(TerrainType);
            string[] ArenaPaths = new string[ArenaNames.Length];
            for (int A = 0; A < ArenaNames.Length; A++)
            {
                ArenaPaths[A] = ContentPaths.GetReadPath(Path.Combine("Content", "Sorcerer Street", "Models", "Battle", ArenaNames[A] + ".glb"));
            }
            return ArenaPaths;
        }

        public Matrix GetViewMatrix()
        {
            return Matrix.CreateLookAt(CameraPosition, CameraTarget, Vector3.Up);
        }

        public Matrix GetProjectionMatrix(int Width, int Height)
        {
            if (Width <= 0 || Height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Width));
            }
            return Matrix.CreatePerspectiveFieldOfView(FieldOfView, Width / (float)Height, NearPlane, FarPlane);
        }

        public void BeginFadeOut()
        {
            if (Disposed)
            {
                throw new ObjectDisposedException(nameof(BattleScene));
            }
            if (TransitionTargetOpacity == 0)
            {
                return;
            }
            TransitionStartOpacity = Opacity;
            TransitionTargetOpacity = 0;
            TransitionSeconds = 0;
            TransitionDuration = FadeOutSeconds;
        }

        public void Update(GameTime Time)
        {
            if (Disposed)
            {
                throw new ObjectDisposedException(nameof(BattleScene));
            }
            if (Time == null)
            {
                throw new ArgumentNullException(nameof(Time));
            }
            if (Time.ElapsedGameTime < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(Time));
            }

            TransitionSeconds = Math.Min(TransitionDuration, TransitionSeconds + Time.ElapsedGameTime.TotalSeconds);
            Opacity = MathHelper.Lerp(TransitionStartOpacity, TransitionTargetOpacity, (float)(TransitionSeconds / TransitionDuration));
            for (int A = 0; A < ListArena.Count; A++)
            {
                ListArena[A].Update(Time);
            }
        }

        public void Prepare(int Width, int Height)
        {
            if (Disposed)
            {
                throw new ObjectDisposedException(nameof(BattleScene));
            }
            if (Width <= 0 || Height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Width));
            }

            ResizeSceneTarget(Width, Height);
            RenderTargetBinding[] PreviousTargets = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Rectangle PreviousScissor = Device.ScissorRectangle;
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Texture PreviousTexture = Device.Textures[0];
            IndexBuffer PreviousIndices = Device.Indices;
            try
            {
                Device.SetRenderTarget(SceneTarget);
                Draw(DrawTime, Width, Height);
            }
            finally
            {
                Device.SetRenderTargets(PreviousTargets);
                Device.Viewport = PreviousViewport;
                Device.ScissorRectangle = PreviousScissor;
                Device.BlendState = PreviousBlend;
                Device.DepthStencilState = PreviousDepth;
                Device.RasterizerState = PreviousRasterizer;
                Device.Textures[0] = PreviousTexture;
                Device.Indices = PreviousIndices;
            }
        }

        public void Draw(CustomSpriteBatch Batch, int Width, int Height)
        {
            if (Disposed)
            {
                throw new ObjectDisposedException(nameof(BattleScene));
            }
            if (Batch == null)
            {
                throw new ArgumentNullException(nameof(Batch));
            }
            if (Batch.GraphicsDevice != Device)
            {
                throw new InvalidOperationException("The battle scene belongs to another graphics device.");
            }
            if (!HasSceneTargetSize(Width, Height))
            {
                throw new InvalidOperationException("Prepare the battle scene before drawing it at this size.");
            }
            Batch.Draw(SceneTarget, new Rectangle(0, 0, Width, Height), Color.White * Opacity);
        }

        public void Draw(GameTime Time, int Width, int Height)
        {
            if (Disposed)
            {
                throw new ObjectDisposedException(nameof(BattleScene));
            }
            if (Width <= 0 || Height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Width));
            }

            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Black, 1, 0);
            // The exporter reflects native Z; camera points must use the same reflection.
            Matrix View = GetViewMatrix();
            Matrix Projection = GetProjectionMatrix(Width, Height);
            for (int A = 0; A < ListArena.Count; A++)
            {
                ListArena[A].Draw(Device, Time, Effect, View, Projection, Matrix.Identity);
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
            if (SceneTarget != null)
            {
                SceneTarget.Dispose();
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
            throw new ArgumentException("No battle scene is mapped for terrain: " + TerrainType, nameof(TerrainType));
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

        private void ResizeSceneTarget(int Width, int Height)
        {
            if (HasSceneTargetSize(Width, Height))
            {
                return;
            }
            RenderTarget2D Replacement = new RenderTarget2D(Device, Width, Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8);
            if (SceneTarget != null)
            {
                SceneTarget.Dispose();
            }
            SceneTarget = Replacement;
        }

        private bool HasSceneTargetSize(int Width, int Height)
        {
            if (SceneTarget == null || SceneTarget.IsDisposed)
            {
                return false;
            }
            return SceneTarget.Width == Width && SceneTarget.Height == Height;
        }
    }
}
