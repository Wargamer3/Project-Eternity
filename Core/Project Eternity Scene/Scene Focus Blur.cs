using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Blurs what a camera's focus leaves out, from the depth the stage was drawn with. Nothing is made for a scene that doesn't use it.
    /// </summary>
    public sealed class SceneFocusBlur : IDisposable
    {
        private const int SettingCount = 8;
        // In front of the focus the blur grows without limit as an object comes near the camera; it stops at this many times the blur far behind.
        private const float LargestBlurScale = 2;
        // The largest blur the shaders gather without leaving gaps, in percent of the picture's height.
        private const float MaxBlur = 6;
        private const int MinTileSize = 8;
        private const float MinFocusDistance = 0.01f;

        private readonly GraphicsDevice Device;
        private readonly float[] ArraySetting;
        private ComputeBuffer SettingBuffer;
        private SceneComputePass MeasureBlurPass;
        private SceneComputePass MeasureBlurSamplesPass;
        private SceneComputePass ShrinkStagePass;
        private SceneComputePass MeasureTilesPass;
        private SceneComputePass BlurStagePass;
        private SceneComputePass CombineStagePass;
        private RenderTarget2D BlurTarget;
        private RenderTarget2D SmallStageTarget;
        private RenderTarget2D TilesTarget;
        private RenderTarget2D BackgroundTarget;
        private RenderTarget2D ForegroundTarget;
        private RenderTarget2D OutputTarget;

        public SceneFocusBlur(GraphicsDevice Device)
        {
            this.Device = Device;
            ArraySetting = new float[SettingCount];
        }

        /// <summary>
        /// The stage, blurred. The target must have a depth shaders can read, and the projection is the one the stage was drawn with. It stays valid until the next call.
        /// </summary>
        public RenderTarget2D Blur(RenderTarget2D StageTarget, SceneFocus Focus, Matrix Projection)
        {
            if (SettingBuffer == null)
            {
                LoadPasses();
            }

            if (OutputTarget == null || OutputTarget.Width != StageTarget.Width || OutputTarget.Height != StageTarget.Height)
            {
                DisposeTargets();
                CreateTargets(StageTarget.Width, StageTarget.Height);
            }

            GiveSettings(StageTarget, Focus, Projection);
            MeasureBlur(StageTarget);
            Device.SetComputeTexture(2, StageTarget);
            Device.SetComputeTexture(3, BlurTarget);
            ShrinkStagePass.Run(SettingBuffer, SmallStageTarget);

            Device.SetComputeTexture(4, SmallStageTarget);
            MeasureTilesPass.Run(SettingBuffer, TilesTarget);

            Device.SetComputeTexture(4, SmallStageTarget);
            Device.SetComputeTexture(5, TilesTarget);
            Device.SetComputeUnorderedTexture(1, ForegroundTarget);
            BlurStagePass.Run(SettingBuffer, BackgroundTarget);

            Device.SetComputeTexture(2, StageTarget);
            Device.SetComputeTexture(3, BlurTarget);
            Device.SetComputeTexture(6, BackgroundTarget);
            Device.SetComputeTexture(7, ForegroundTarget);
            CombineStagePass.Run(SettingBuffer, OutputTarget);
            return OutputTarget;
        }

        private void LoadPasses()
        {
            SettingBuffer = new ComputeBuffer(Device, ComputeBufferKind.Constant, SettingCount / 4, 16);
            MeasureBlurPass = new SceneComputePass(Device, "Scene Focus Measure Blur");
            MeasureBlurSamplesPass = new SceneComputePass(Device, "Scene Focus Measure Blur Samples");
            ShrinkStagePass = new SceneComputePass(Device, "Scene Focus Shrink Stage");
            MeasureTilesPass = new SceneComputePass(Device, "Scene Focus Measure Tiles");
            BlurStagePass = new SceneComputePass(Device, "Scene Focus Blur Stage");
            CombineStagePass = new SceneComputePass(Device, "Scene Focus Combine Stage");
        }

        private void CreateTargets(int Width, int Height)
        {
            int SmallWidth = (Width + 1) / 2;
            int SmallHeight = (Height + 1) / 2;
            BlurTarget = RenderTarget2D.CreateUnordered(Device, Width, Height, SurfaceFormat.HalfSingle);
            SmallStageTarget = RenderTarget2D.CreateUnordered(Device, SmallWidth, SmallHeight, SurfaceFormat.HalfVector4);
            TilesTarget = RenderTarget2D.CreateUnordered(Device, SceneComputePass.GetGroupCount(SmallWidth, MinTileSize), SceneComputePass.GetGroupCount(SmallHeight, MinTileSize), SurfaceFormat.HalfVector2);
            BackgroundTarget = RenderTarget2D.CreateUnordered(Device, SmallWidth, SmallHeight, SurfaceFormat.HalfVector4);
            ForegroundTarget = RenderTarget2D.CreateUnordered(Device, SmallWidth, SmallHeight, SurfaceFormat.HalfVector4);
            // Ten bits hold every color of the stage exactly, and shaders can write that format on any device that runs them.
            OutputTarget = RenderTarget2D.CreateUnordered(Device, Width, Height, SurfaceFormat.Rgba1010102);
        }

        private void GiveSettings(RenderTarget2D StageTarget, SceneFocus Focus, Matrix Projection)
        {
            // The blur is given as the width of a point of light; the shaders use its radius in pixels.
            float FarRadius = Math.Min(Focus.Blur, MaxBlur) / 100 * StageTarget.Height / 2;
            float LargestRadius = FarRadius * LargestBlurScale;
            ArraySetting[0] = Projection.M43;
            ArraySetting[1] = Projection.M33;
            ArraySetting[2] = Math.Max(Focus.Distance, MinFocusDistance);
            ArraySetting[3] = Math.Max(Focus.SharpDepth, 0);
            ArraySetting[4] = FarRadius;
            ArraySetting[5] = LargestRadius;
            ArraySetting[6] = Math.Max(MinTileSize, MathF.Ceiling(LargestRadius / 2));
            ArraySetting[7] = StageTarget.MultiSampleCount;
            SettingBuffer.SetData(ArraySetting);
        }

        private void MeasureBlur(RenderTarget2D StageTarget)
        {
            if (StageTarget.MultiSampleCount > 1)
            {
                Device.SetComputeDepthTexture(1, StageTarget);
                MeasureBlurSamplesPass.Run(SettingBuffer, BlurTarget);
            }
            else
            {
                Device.SetComputeDepthTexture(0, StageTarget);
                MeasureBlurPass.Run(SettingBuffer, BlurTarget);
            }
        }

        private void DisposeTargets()
        {
            if (OutputTarget != null)
            {
                BlurTarget.Dispose();
                SmallStageTarget.Dispose();
                TilesTarget.Dispose();
                BackgroundTarget.Dispose();
                ForegroundTarget.Dispose();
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
                MeasureBlurPass.Dispose();
                MeasureBlurSamplesPass.Dispose();
                ShrinkStagePass.Dispose();
                MeasureTilesPass.Dispose();
                BlurStagePass.Dispose();
                CombineStagePass.Dispose();
                SettingBuffer = null;
            }
        }
    }
}
