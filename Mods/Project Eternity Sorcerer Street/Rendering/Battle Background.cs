using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
        private readonly Dictionary<string, List<SceneryModel>> DicListArenaModelByArenaName;
        private readonly AlphaTestEffect Effect;
        private readonly GameTime DrawTime;
        private List<SceneryModel> ListArenaModel;
        private RenderTarget2D BackgroundTarget;
        private double TransitionSeconds;
        private double TransitionDuration = FadeInSeconds;
        private float TransitionStartOpacity;
        private float TransitionTargetOpacity = 1;

        public float Opacity;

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

        public BattleBackground(GraphicsDevice Device)
        {
            this.Device = Device;
            DicListArenaModelByArenaName = new Dictionary<string, List<SceneryModel>>();
            ListArenaModel = new List<SceneryModel>();
            DrawTime = new GameTime();
            Effect = new AlphaTestEffect(Device);
        }

        public void LoadArena(string TerrainType)
        {
            string[] ArrayModelName = GetArenaModelNames(TerrainType);
            if (DicListArenaModelByArenaName.ContainsKey(ArrayModelName[0]))
            {
                return;
            }

            List<SceneryModel> ListLoadedModel = new List<SceneryModel>(ArrayModelName.Length);
            foreach (string ModelName in ArrayModelName)
            {
                string ModelPath = ContentPaths.GetReadPath(Path.Combine("Content", "Sorcerer Street", "Models", "Battle", ModelName + ".glb"));
                ListLoadedModel.Add(new SceneryModel(Device, ModelPath, SorcererStreetModelLighting.Default));
            }
            DicListArenaModelByArenaName.Add(ArrayModelName[0], ListLoadedModel);
        }

        public void ShowArena(string TerrainType)
        {
            LoadArena(TerrainType);
            ListArenaModel = DicListArenaModelByArenaName[GetArenaModelNames(TerrainType)[0]];
            Opacity = 0;
            TransitionStartOpacity = 0;
            TransitionTargetOpacity = 1;
            TransitionSeconds = 0;
            TransitionDuration = FadeInSeconds;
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
            foreach (SceneryModel ArenaModel in ListArenaModel)
            {
                ArenaModel.Update(gameTime);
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
            foreach (SceneryModel ArenaModel in ListArenaModel)
            {
                ArenaModel.Draw(Device, Effect, View, Projection, Matrix.Identity);
            }
        }

        public void Dispose()
        {
            foreach (List<SceneryModel> ListLoadedModel in DicListArenaModelByArenaName.Values)
            {
                foreach (SceneryModel LoadedModel in ListLoadedModel)
                {
                    LoadedModel.Dispose();
                }
            }
            if (BackgroundTarget != null)
            {
                BackgroundTarget.Dispose();
            }
            Effect.Dispose();
        }

        private static string[] GetArenaModelNames(string TerrainType)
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
            int SampleCount = Device.PresentationParameters.MultiSampleCount;
            RenderTarget2D Replacement = new RenderTarget2D(Device, Width, Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, SampleCount, RenderTargetUsage.DiscardContents);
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
