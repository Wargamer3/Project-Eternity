using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Gives the stage the look of a film. Its bright parts are spread over smaller and smaller pictures, then back, so a wide glow costs no more than a small one. Nothing is made for a
    /// scene that doesn't use it.
    /// </summary>
    public sealed class SceneFilmFilter : IDisposable
    {
        private const int SettingCount = 12;
        private const int MostGlowPictures = 7;
        private const int SmallestGlowHeight = 6;
        // How much of the glow comes from the smaller pictures, for the narrowest and the widest one.
        private const float NarrowSpread = 0.4f;
        private const float WideSpread = 0.92f;
        // The grain changes with the pictures of a film, and is as large for the height of the screen it was made for.
        private const double GrainPicturesPerSecond = 24;
        private const int GrainSeedCount = 4096;
        private const float GrainPictureHeight = 1080;

        private readonly GraphicsDevice Device;
        private readonly float[] ArraySetting;
        // The bright parts, each picture half the size of the one before it, and the same ones with the glow of the smaller ones.
        private readonly List<RenderTarget2D> ListBrightTarget;
        private readonly List<RenderTarget2D> ListGlowTarget;
        private ComputeBuffer SettingBuffer;
        private SceneComputePass KeepBrightPass;
        private SceneComputePass ShrinkPass;
        private SceneComputePass GrowPass;
        private SceneComputePass CombinePass;
        private RenderTarget2D OutputTarget;

        public SceneFilmFilter(GraphicsDevice Device)
        {
            this.Device = Device;
            ArraySetting = new float[SettingCount];
            ListBrightTarget = new List<RenderTarget2D>();
            ListGlowTarget = new List<RenderTarget2D>();
        }

        /// <summary>
        /// The picture as a film shows it. It stays valid until the next call. Seconds: the time the grain moves with.
        /// </summary>
        public RenderTarget2D Filter(RenderTarget2D Picture, SceneFilm Film, double Seconds)
        {
            if (SettingBuffer == null)
            {
                SettingBuffer = new ComputeBuffer(Device, ComputeBufferKind.Constant, SettingCount / 4, 16);
                KeepBrightPass = new SceneComputePass(Device, "Scene Film Keep Bright");
                ShrinkPass = new SceneComputePass(Device, "Scene Film Shrink");
                GrowPass = new SceneComputePass(Device, "Scene Film Grow");
                CombinePass = new SceneComputePass(Device, "Scene Film Combine");
            }

            if (OutputTarget == null || OutputTarget.Width != Picture.Width || OutputTarget.Height != Picture.Height)
            {
                DisposeTargets();
                CreateTargets(Picture.Width, Picture.Height);
            }

            GiveSettings(Film, Seconds);
            Texture2D SpreadGlow = ListBrightTarget[0];
            if (Film.Glow > 0)
            {
                SpreadGlow = Spread(Picture);
            }

            Device.SetComputeTexture(0, Picture);
            Device.SetComputeTexture(2, SpreadGlow);
            CombinePass.Run(SettingBuffer, OutputTarget);
            return OutputTarget;
        }

        private Texture2D Spread(RenderTarget2D Picture)
        {
            Device.SetComputeTexture(0, Picture);
            KeepBrightPass.Run(SettingBuffer, ListBrightTarget[0]);
            for (int P = 1; P < ListBrightTarget.Count; P++)
            {
                Device.SetComputeTexture(1, ListBrightTarget[P - 1]);
                ShrinkPass.Run(SettingBuffer, ListBrightTarget[P]);
            }

            Texture2D SmallerGlow = ListBrightTarget[ListBrightTarget.Count - 1];
            for (int P = ListGlowTarget.Count - 1; P >= 0; P--)
            {
                Device.SetComputeTexture(1, ListBrightTarget[P]);
                Device.SetComputeTexture(2, SmallerGlow);
                GrowPass.Run(SettingBuffer, ListGlowTarget[P]);
                SmallerGlow = ListGlowTarget[P];
            }

            return SmallerGlow;
        }

        private void CreateTargets(int Width, int Height)
        {
            int GlowWidth = (Width + 1) / 2;
            int GlowHeight = (Height + 1) / 2;
            ListBrightTarget.Add(RenderTarget2D.CreateUnordered(Device, GlowWidth, GlowHeight, SurfaceFormat.HalfVector4));
            while (ListBrightTarget.Count < MostGlowPictures && GlowHeight > SmallestGlowHeight * 2)
            {
                // Every picture but the smallest one gets the glow of the next.
                ListGlowTarget.Add(RenderTarget2D.CreateUnordered(Device, GlowWidth, GlowHeight, SurfaceFormat.HalfVector4));
                GlowWidth = (GlowWidth + 1) / 2;
                GlowHeight = (GlowHeight + 1) / 2;
                ListBrightTarget.Add(RenderTarget2D.CreateUnordered(Device, GlowWidth, GlowHeight, SurfaceFormat.HalfVector4));
            }

            OutputTarget = RenderTarget2D.CreateUnordered(Device, Width, Height, SurfaceFormat.Rgba1010102);
        }

        private void GiveSettings(SceneFilm Film, double Seconds)
        {
            ArraySetting[0] = Film.Glow;
            ArraySetting[1] = Film.GlowFrom;
            ArraySetting[2] = MathHelper.Lerp(NarrowSpread, WideSpread, Film.GlowSize);
            ArraySetting[3] = Film.Vignette;
            ArraySetting[4] = Film.VignetteSize;
            ArraySetting[5] = Film.Grain;
            ArraySetting[6] = Film.GrainSize * OutputTarget.Height / GrainPictureHeight;
            ArraySetting[7] = Convert.ToSingle(Math.Floor(Seconds * GrainPicturesPerSecond) % GrainSeedCount);
            ArraySetting[8] = Film.GlowTint.X;
            ArraySetting[9] = Film.GlowTint.Y;
            ArraySetting[10] = Film.GlowTint.Z;
            SettingBuffer.SetData(ArraySetting);
        }

        private void DisposeTargets()
        {
            foreach (RenderTarget2D BrightTarget in ListBrightTarget)
            {
                BrightTarget.Dispose();
            }

            foreach (RenderTarget2D GlowTarget in ListGlowTarget)
            {
                GlowTarget.Dispose();
            }

            ListBrightTarget.Clear();
            ListGlowTarget.Clear();
            if (OutputTarget != null)
            {
                OutputTarget.Dispose();
                OutputTarget = null;
            }
        }

        public void Dispose()
        {
            DisposeTargets();
            if (SettingBuffer != null)
            {
                SettingBuffer.Dispose();
                KeepBrightPass.Dispose();
                ShrinkPass.Dispose();
                GrowPass.Dispose();
                CombinePass.Dispose();
                SettingBuffer = null;
            }
        }
    }
}
