using System;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Changes the colors of the stage. Nothing is made for a scene that doesn't use it.
    /// </summary>
    public sealed class SceneColorFilter : IDisposable
    {
        private const int SettingCount = 12;

        private readonly GraphicsDevice Device;
        private readonly float[] ArraySetting;
        private ComputeBuffer SettingBuffer;
        private SceneComputePass FilterPass;
        private RenderTarget2D OutputTarget;

        public SceneColorFilter(GraphicsDevice Device)
        {
            this.Device = Device;
            ArraySetting = new float[SettingCount];
        }

        /// <summary>
        /// The picture with its colors changed. It stays valid until the next call.
        /// </summary>
        public RenderTarget2D Filter(RenderTarget2D Picture, SceneColors Colors)
        {
            if (SettingBuffer == null)
            {
                SettingBuffer = new ComputeBuffer(Device, ComputeBufferKind.Constant, SettingCount / 4, 16);
                FilterPass = new SceneComputePass(Device, "Scene Colors");
            }

            if (OutputTarget == null || OutputTarget.Width != Picture.Width || OutputTarget.Height != Picture.Height)
            {
                DisposeTarget();
                OutputTarget = RenderTarget2D.CreateUnordered(Device, Picture.Width, Picture.Height, SurfaceFormat.Rgba1010102);
            }

            ArraySetting[0] = Colors.Brightness;
            ArraySetting[1] = Colors.Contrast;
            ArraySetting[2] = Colors.Saturation;
            ArraySetting[4] = Colors.DarkTint.X;
            ArraySetting[5] = Colors.DarkTint.Y;
            ArraySetting[6] = Colors.DarkTint.Z;
            ArraySetting[8] = Colors.LightTint.X;
            ArraySetting[9] = Colors.LightTint.Y;
            ArraySetting[10] = Colors.LightTint.Z;
            SettingBuffer.SetData(ArraySetting);
            Device.SetComputeTexture(0, Picture);
            FilterPass.Run(SettingBuffer, OutputTarget);
            return OutputTarget;
        }

        private void DisposeTarget()
        {
            if (OutputTarget != null)
            {
                OutputTarget.Dispose();
                OutputTarget = null;
            }
        }

        public void Dispose()
        {
            DisposeTarget();
            if (SettingBuffer != null)
            {
                SettingBuffer.Dispose();
                FilterPass.Dispose();
                SettingBuffer = null;
            }
        }
    }
}
